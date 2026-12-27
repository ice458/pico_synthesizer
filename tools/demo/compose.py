"""Small composing toolkit shared by the demo songs: chords, note strings, patterns, controllers, SMF output."""
import os
import random
import re
import sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "../test"))
import mkmidi

random.seed(5)
DIV = 480
NAMES = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}
CH = {"D": (2, "047"), "E": (4, "047"), "C#m": (1, "037"), "F#m": (6, "037"), "Bm": (11, "037"), "A": (9, "047"), "C#7": (1, "047a"), "G#o": (8, "036"),
      "E7": (4, "047a"), "DM7": (2, "047b"), "C#m7": (1, "037a"), "Bm7": (11, "037a"), "G": (7, "047"), "F#m7": (6, "037a"), "B": (11, "047"), "Esus": (4, "057")}
QUAL = {"": "047", "m": "037", "7": "047a", "m7": "037a", "M7": "047b", "9": "047a2", "m9": "037a2", "M9": "047b2", "13": "047a29", "7b9": "047a1", "9sus": "057a2",
        "69": "04792", "m6": "0379", "sus": "057", "o7": "0369", "m7b5": "036a"}
tracks = [[] for _ in range(16)]
key = 0  # transposition of the current section
meter = 4  # beats per bar
swing = False  # play the eighths of the current section as triplets


def tones(ch):
    if ch not in CH:
        m = re.match(r"([A-G])([#b]?)(.*)$", ch)
        CH[ch] = ((NAMES[m[1]] + {"#": 1, "b": -1, "": 0}[m[2]]) % 12, QUAL[m[3]])
    r, iv = CH[ch]
    return r, [int(i, 16) for i in iv]


def ev(c, beat, *m):
    tracks[c].append((round(beat * DIV), bytes([m[0] | c, *m[1:]])))


def swung(b):
    f = b % 1
    return b - f + (f * 4 / 3 if f < .5 else 2 / 3 + (f - .5) * 2 / 3)


def note(c, beat, dur, n, vel=100, fixed=False):
    if swing:
        beat, dur = swung(beat), max(.05, swung(beat + dur) - swung(beat))
    if c != 9 and not fixed:
        n += key
    j = random.uniform(-.004, .004) if c not in (2, 9, 10) else 0
    b = max(0, beat + j)
    tracks[c].append((round(b * DIV), bytes([0x90 | c, n, max(1, min(127, int(vel + random.uniform(-4, 4)))) if c != 10 else vel])))
    tracks[c].append((round((b + dur) * DIV) - 2, bytes([0x80 | c, n, 0])))


def cc(c, beat, n, v): ev(c, beat, 0xB0, n, max(0, min(127, int(v))))
def bend(c, beat, semis, rng=2): v = max(0, min(16383, int(8192 + semis / rng * 8191))); ev(c, beat, 0xE0, v & 127, v >> 7)


def ramp(c, a, b, n, v0, v1, steps=24):
    for i in range(steps + 1):
        cc(c, a + (b - a) * i / steps, n, v0 + (v1 - v0) * i / steps)


def prog(c, beat, p, bank=0, vol=100, pan=64, rev=40, cho=0, dly=0):
    for n, v in ((0, bank), (32, 0), (7, vol), (10, pan), (91, rev), (93, cho), (94, dly), (11, 127), (74, 64), (71, 64), (1, 0)):
        cc(c, beat, n, v)
    ev(c, beat, 0xC0, p)
    bend(c, beat, 0)


def nrpn(c, beat, lsb, v): cc(c, beat, 99, 1); cc(c, beat, 98, lsb); cc(c, beat, 6, v)


def line(c, beat, text, vel=100, oct=0, gate=.92, accent=True):
    """'F#5:.75 -:.5 ...': pitch and length in beats."""
    for w in text.split():
        p, d = w.split(":")
        d = float(d)
        if p != "-":
            m = re.match(r"([A-G])([#b]?)(\d)$", p)
            n = NAMES[m[1]] + {"#": 1, "b": -1, "": 0}[m[2]] + 12 * (int(m[3]) + 1) + 12 * oct
            note(c, beat, d * gate, n, vel + (6 if accent and beat % 1 == 0 else 0))
        beat += d
    return beat


def bars(text): return [w.split(",") for w in text.split()]  # "D E,Esus": chords per bar


def each(prg, start):
    for i, b in enumerate(prg):
        for j, ch in enumerate(b):
            yield start + i * meter + j * meter / len(b), meter / len(b), ch


def voicing(ch, low, n=None):
    r, iv = tones(ch)
    v = sorted((r + i - low) % 12 + low for i in iv)
    return v if n is None else (v + [x + 12 for x in v] + [x + 24 for x in v] + [x + 36 for x in v])[:n]


def pad(c, prg, start, low, vel=80, n=None, gate=.98):
    for b, d, ch in each(prg, start):
        for x in voicing(ch, low, n):
            note(c, b, d * gate, x, vel)


def bass(c, prg, start, pat, vel=105, low=28):
    """pat: 16 steps of '-' rest, 'r' root, 'o' octave, 'f' fifth, 'l' lead-in to the next root"""
    seq = list(each(prg, start))
    for k, (b, d, ch) in enumerate(seq):
        r, iv = tones(ch)
        root = (r - low) % 12 + low
        nxt = (tones(seq[(k + 1) % len(seq)][2])[0] - low) % 12 + low
        off = int((b - start) % meter * 4)
        for i in range(int(d * 4)):
            s = pat[(off + i) % len(pat)]
            if s != "-":
                n = {"r": root, "o": root + 12, "f": root + iv[2], "l": nxt - 1 if nxt > root else nxt + 1}[s]
                note(c, b + i / 4, .22 if pat[(off + i + 1) % len(pat)] != "-" else .4, n, vel + (8 if s == "r" and i % 4 == 0 else 0))


def arp(c, prg, start, low, order, step=.25, vel=80, gate=.8, n=8):
    k = 0
    for b, d, ch in each(prg, start):
        v = voicing(ch, low, n)
        for i in range(round(d / step)):
            note(c, b + i * step, step * gate, v[order[k % len(order)] % len(v)], vel + (10 if k % 4 == 0 else 0))
            k += 1


D = {"k": 36, "s": 38, "S": 40, "c": 42, "o": 46, "C": 49, "D": 57, "r": 51, "R": 53, "p": 39, "x": 37, "t": 54, "h": 44, "w": 56}


def drum(start, nbars, rows, skip_last=0):
    """rows: {'k': 'x---x---..'}; X loud, x normal, . soft, - rest; 16 steps (or a multiple) per pattern"""
    for name, pat in rows.items():
        for i in range((nbars - skip_last) * meter * 4):
            s = pat[i % len(pat)]
            if s in "Xx.": note(9, start + i / 4, .2, D[name], {"X": 120, "x": 98, ".": 58}[s])


def fill(b, kind=0):
    toms = [50, 48, 47, 45, 43, 41]
    if kind == 0:
        for i in range(16): note(9, b + i / 4, .2, toms[min(5, i // 3)] if i % 4 != 0 else 38, 90 + i * 2)
    elif kind == 1:
        for i in range(8): note(9, b + 2 + i / 4, .2, 38 if i % 2 == 0 else toms[i // 2 + 1], 92 + i * 4)
    else:  # snare roll
        for i in range(32): note(9, b + i / 8, .1, 38, 45 + i * 2.4)
    if kind < 2:
        for i in range(0, 8 if kind == 0 else 4): note(9, b + (0 if kind == 0 else 2) + i / 2, .2, 36, 100)


def melody(c, start, mel, **k):
    """mel: one string per two bars"""
    for i, m in enumerate(mel):
        a = start + i * 2 * meter
        assert abs(line(c, a, m, **k) - a - 2 * meter) < 1e-6, m


def sing(c, start, mel, depth=45, **k):
    """melody whose long notes swell into vibrato"""
    melody(c, start, mel, **k)
    b = start
    for w in " ".join(mel).split():
        p, d = w.split(":"); d = float(d)
        if p != "-" and d >= 1: ramp(c, b + d * .35, b + d * .8, 1, 0, depth, 5); cc(c, b + d - .03, 1, 0)
        b += d


def shell(ch, low, n=None):
    """voicing without the root, for chords over a bass"""
    r = tones(ch)[0]
    v = [x for x in voicing(ch, low) if x % 12 != r]
    return v if n is None else (v + [x + 12 for x in v] + [x + 24 for x in v])[:n]


def comp(c, prg, start, low, hits, vel=80, f=shell):
    """hits: (beat in the bar, length) of the chords"""
    for b, d, ch in each(prg, start):
        for h, l in hits:
            if (b - start) % meter <= h < (b - start) % meter + d:
                for x in f(ch, low): note(c, b - (b - start) % meter + h, l, x, vel)


def spad(c, prg, start, low, vel=80):
    """sustained rootless chords"""
    for b, d, ch in each(prg, start):
        for x in shell(ch, low): note(c, b, d * .98, x, vel)


def walk(c, prg, start, vel=100, low=28):
    """quarter-note bass line that steps into the next root"""
    seq = list(each(prg, start))
    for k, (b, d, ch) in enumerate(seq):
        r, iv = tones(ch)
        root, nxt = ((x - low) % 12 + low for x in (r, tones(seq[(k + 1) % len(seq)][2])[0]))
        ns = [root, root + iv[1], root + iv[2]][:int(d) - 1] + [nxt + (1 if nxt < root + 4 else -1)]
        for i, n in enumerate(ns): note(c, b + i, .9, n, vel + (6 if i % 2 == 0 else 0))


def sysex(t, *b):
    """GS data set: address and data, the checksum is added"""
    tracks[0].append((round(t * DIV), bytes([0xF0, 0x41, 0x10, 0x42, 0x12, *b, (128 - sum(b) % 128) % 128, 0xF7])))


def tempo(t, bpm): tracks[0].append((round(t * DIV), b"\xFF\x51\x03" + round(60e6 / bpm).to_bytes(3, "big")))


def seconds(t, bpm):
    """time of a beat, following the tempo changes (bpm: tempo at the start)"""
    s, last, us = 0, 0, 60e6 / bpm
    for tick, m in sorted((e for e in tracks[0] if e[1][0] == 0xFF), key=lambda e: e[0]):
        if tick >= t * DIV: break
        s += (tick - last) * us; last = tick; us = int.from_bytes(m[3:], "big")
    return (s + (t * DIV - last) * us) / DIV / 1e6


def save(name, bpm, end):
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../data", name)
    trs = []
    for tr in tracks:
        if tr:  # controllers before note-offs before note-ons on the same tick
            rank = lambda m: 0 if m[0] == 0xF0 else 1 if m[0] & 0xF0 == 0x80 else 3 if m[0] & 0xF0 == 0x90 else 2
            trs.append(sorted(((max(0, a), m) for a, m in tr), key=lambda e: (e[0], rank(e[1]))))
    mkmidi.write(out, trs, DIV, round(60e6 / bpm))
    print(f"{name}: {os.path.getsize(out)} bytes, {sum(m[0] & 0xF0 == 0x90 for tr in trs for _, m in tr)} notes, {seconds(end, bpm):.0f} s")
