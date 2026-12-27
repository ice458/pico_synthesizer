"""Compare a recording of the board (analog) with the host render of the same song: gain, channel mapping, clock ratio, residual.

  python compare_rec.py rec.wav render.wav
"""
import sys
import numpy as np
from scipy.io import wavfile
from scipy.signal import resample_poly, fftconvolve, csd, welch
from fractions import Fraction


def load(f, fs=48000):
    r, x = wavfile.read(f)
    x = x.astype(np.float64) / (32768 if x.dtype == np.int16 else 1)
    q = Fraction(fs, r).limit_denominator(2000)
    return resample_poly(x, q.numerator, q.denominator, axis=0)


a, b = load(sys.argv[1]), load(sys.argv[2])
FS, W = 48000, 1 << 15


def lag(x, y):
    c = fftconvolve(x, y[::-1])
    k = int(np.argmax(abs(c)))
    return k - len(y) + 1, c[k] / np.sqrt((x ** 2).sum() * (y ** 2).sum() + 1e-30)


L, _ = lag(a.sum(1), b.sum(1))
a = a[max(L, 0):]
b = b[max(-L, 0):]
n = min(len(a), len(b))
a, b = a[:n], b[:n]
print(f"offset {L / FS:.3f}s, common {n / FS:.1f}s")
for i in range(2):
    print("rec", "LR"[i], [f"{np.corrcoef(a[:, i], b[:, j])[0, 1]:+.3f}" for j in range(2)], "(vs render L, R; whole-song alignment)")
res = []
for s in range(FS, n - W - 2000, FS):
    x, y = a[s:s + W], b[s - 1000:s + W + 1000]
    if (x ** 2).mean() < 1e-7:
        continue
    k, c = lag(y[:, 0], x[:, 0])
    res.append((s / FS, k - 1000, abs(c)))
r = np.array(res)
print("window lag (samples) min/med/max", r[:, 1].min(), np.median(r[:, 1]), r[:, 1].max(), " corr med/min", np.median(r[:, 2]).round(4), r[:, 2].min().round(4))
f, pa = welch(a[:, 0], FS, nperseg=8192)
f, pb = welch(b[:, 0], FS, nperseg=8192)
for lo in (30, 60, 125, 250, 500, 1000, 2000, 4000, 8000, 12000, 16000):
    m = (f >= lo) & (f < lo * 2 if lo < 8000 else (f >= lo) & (f < lo + 4000))
    print(f"{lo:6d}Hz rec-render {10 * np.log10(pa[m].sum() / pb[m].sum()):+.1f} dB")
