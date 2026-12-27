"""Render every tone and drum sound with the host build, check pitch and silence, and write src/trims.c so that all sounds sit at their target loudness.

  python level.py          report only
  python level.py -w       also rewrite src/trims.c (rebuild and run again to confirm)
"""
import os
import re
import subprocess
import sys
import tempfile
import numpy as np
from scipy.io import wavfile
from scipy.signal import lfilter
import mkmidi

R = os.path.abspath(os.path.join(os.path.dirname(__file__), "../.."))
KEYS = (48, 60, 72)
LOW = set(range(32, 40)) | {43, 47, 58}
STEP, ON = 1.6, 1.0
# loudness targets relative to a lead sound
FAM = [0, -2, -1, -1, 0, -2, -3, 0, -1, -1, 0, -4, -4, -1, -1, -4]
DRUM = {35: 3, 36: 3, 37: -5, 38: 2, 39: -2, 40: 2, 42: -9, 44: -10, 46: -6, 49: -1, 51: -7, 52: -3, 53: -7, 54: -7, 55: -4, 56: -6, 57: -1, 59: -6,
        69: -11, 70: -12, 71: -8, 72: -8, 73: -8, 74: -8, 75: -6, 76: -6, 77: -6, 80: -12, 81: -10, 82: -11, 83: -10, 84: -9, 85: -7}


def table(path, what):
    t = open(os.path.join(R, "src", path), encoding="utf8").read()
    t = re.sub(r"#define.*?(?<!\\)\n", "", t, flags=re.S)
    if what == "tones":
        r = []
        for m in re.finditer(r"\b(T|TD|V|VD)\((\d+), (\d+)?", t):
            k, a, b = m.groups()
            r.append((int(a), int(b)) if k in ("V", "VD") else (0, int(a)))
        return r
    kits = {"STD": 0, "ROOM": 8, "POWER": 16, "ELEC": 24, "JAZZ": 32, "BRUSH": 40, "ORCH": 48, "SFX": 56, "TR808": 25}
    return [(kits[m[1]] if m[1] else 48, int(m[2] or m[3])) for m in re.finditer(r"\bD\((\w+), (\d+)|\bTIMP\((\d+)\)", t)]


def render(events, name):
    d = tempfile.gettempdir()
    mid, wav = os.path.join(d, name + ".mid"), os.path.join(d, name + ".wav")
    mkmidi.write_abs(mid, events)
    w = lambda p: "/mnt/" + p[0].lower() + p[2:].replace("\\", "/")
    subprocess.run(["wsl", "-d", "Ubuntu", "--", w(R) + "/host/render", w(mid), w(wav)], check=True, env={**os.environ, "MSYS_NO_PATHCONV": "1"}, stdout=subprocess.DEVNULL)
    return wavfile.read(wav)


def kweight(x, fs):
    # BS.1770 pre-filter, bilinear coefficients recomputed for fs
    def shelf(f0, g, q):
        k, vh = np.tan(np.pi * f0 / fs), 10 ** (g / 20)
        vb = vh ** 0.4996667741545416
        a0 = 1 + k / q + k * k
        return [(vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0], [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0]
    x = lfilter(*shelf(1681.974450955533, 3.999843853973347, 0.7071752369554196), x, axis=0)
    k, q = np.tan(np.pi * 38.13547087602444 / fs), 0.5003270373238773
    a0 = 1 + k / q + k * k
    return lfilter([1, -2, 1], [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0], x, axis=0)


def loud(seg, fs, win):
    c, n = np.cumsum(np.r_[0, (seg ** 2).sum(1)]), int(win * fs)
    return 10 * np.log10((c[n:] - c[:-n]).max() / n + 1e-12)


def pitch_err(seg, fs, key):
    """Cents off, tried against octave errors: autocorrelation at the expected period versus half and double pitch."""
    x = seg.sum(1)[int(.15 * fs):int(.65 * fs)]
    x = x - x.mean()
    if (x ** 2).mean() < 1e-10:
        return None
    n = len(x)
    ac = np.fft.irfft(abs(np.fft.rfft(x, 2 * n)) ** 2)[:n] / (n - np.arange(n))
    p = fs / (440 * 2 ** ((key - 69) / 12))
    at = lambda q: ac[int(q * .985):int(q * 1.015) + 2].max() / ac[0]
    lo = int(p * .985)
    c = 1200 * np.log2(p / (lo + ac[lo:int(p * 1.015) + 2].argmax()))
    return at(p), at(p / 2), c


def job(a):
    """Measure a run of tones (list of (bank, prog)) or drums (list of (kit, key))."""
    kind, idx, items = a
    pre = [(0.0, bytes([0xB0 | c, k, v])) for c in (0, 9) for k, v in ((7, 70), (91, 0), (93, 0))]
    ev, t, last = list(pre), .2, None
    seg = lambda a, i: a[int((.2 + i * STEP) * fs):int((.2 + (i + 1) * STEP - .02) * fs)]
    if kind == "d":
        for kit, k in items:
            if kit != last: ev.append((t - .1, bytes([0xC9, kit]))); last = kit
            ev += [(t, bytes([0x99, k, 100])), (t + .8, bytes([0x89, k, 0]))]
            t += STEP
        fs, x = render(ev, f"lev_d{idx}")
        y = kweight(x, fs)
        return [(loud(seg(y, i), fs, .1), []) for i in range(len(items))]
    for b, p in items:
        ev += [(t - .1, bytes([0xB0, 0, b])), (t - .1, bytes([0xC0, p]))]
        for k in KEYS:
            k -= 12 if p in LOW else 0
            ev += [(t, bytes([0x90, k, 100])), (t + ON, bytes([0x80, k, 0]))]
            t += STEP
    fs, x = render(ev, f"lev_t{idx}")
    y = kweight(x, fs)
    r = []
    for i, (b, p) in enumerate(items):
        L = [loud(seg(y, i * 3 + j), fs, .3) for j in range(3)]
        msg = []
        if b != 96 and p < 112 and p not in (55, 47) and not (b == 5 and p == 80):
            for j, k in enumerate(KEYS):
                q = pitch_err(seg(x, i * 3 + j), fs, k - (12 if p in LOW else 0))
                if q and (q[0] < .5 or q[1] > q[0] * .97 or abs(q[2]) > 14):
                    msg.append(f"key{k}: corr {q[0]:.2f} octave-up {q[1]:.2f} {q[2]:+.0f}c")
        r.append((10 * np.log10(np.mean([10 ** (v / 10) for v in L])), msg))
    return r


def main():
    from multiprocessing import Pool
    tones, drums = table("tones.c", "tones"), table("drums.c", "drums")
    chunks = [("t", i, tones[i:i + 32]) for i in range(0, len(tones), 32)] + [("d", i, drums[i:i + 80]) for i in range(0, len(drums), 80)]
    with Pool(6) as pool:
        res = sum(pool.map(job, chunks, 1), [])
    old = [[float(v.strip(" f")) for v in m.split(",") if v.strip()] for m in re.findall(r"\{([^{}]*)\}", open(R + "/src/trims.c").read())]
    old = [o + [0] * 999 for o in old]
    trim, dt, dev, bad = [], [], [], 0
    for i, ((a, b), (lv, msg)) in enumerate(zip(tones + drums, res)):
        tone = i < len(tones)
        e = lv - (-26 + FAM[b // 8] if tone else -21.5 + DRUM.get(b if a != 56 else 41, 0))
        if lv < -70: msg = ["SILENT"]; e = 0
        else: dev.append(e)
        if msg: bad += 1; print("tone" if tone else "drum", a, b, f"{lv:.1f}", "; ".join(msg))
        (trim if tone else dt).append(np.clip((old[0][i] if tone else old[1][i - len(tones)]) + e, -30, 40))
    dev = np.array(dev)
    print(f"{len(tones)} tones, {len(drums)} drums, {bad} remarks, level error rms {np.sqrt((dev ** 2).mean()):.2f} max {abs(dev).max():.1f} dB")
    if "-w" in sys.argv:
        f = lambda a: ",\n    ".join(", ".join(f"{v:.1f}f" for v in a[i:i + 16]) for i in range(0, len(a), 16))
        open(R + "/src/trims.c", "w", newline="\n").write(
            '// Written by tools/test/level.py -w: attenuation in dB, in the order of tones.c and drums.c.\n#include "tone.h"\n'
            f"const float tone_trim[] = {{\n    {f(trim)}}};\nconst float drum_trim[] = {{\n    {f(dt)}}};\n")


if __name__ == "__main__":
    main()
