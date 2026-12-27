"""Tiny SMF writer used by the test and demo scripts."""
import struct


def vlq(n):
    b = [n & 127]
    n >>= 7
    while n:
        b.append(n & 127 | 128)
        n >>= 7
    return bytes(reversed(b))


def write(path, tracks, div=480, tempo=500000):
    """tracks: list of [(tick, bytes)]; a leading tempo track is added. Meta events start with FF."""
    out = []
    for tr in [[(0, b"\xFF\x51\x03" + tempo.to_bytes(3, "big"))] + ([] if isinstance(tempo, int) else [])] + tracks:
        t, d = 0, bytearray()
        for tick, m in sorted(tr, key=lambda e: e[0]):
            d += vlq(tick - t)
            t = tick
            d += b"\xF0" + vlq(len(m) - 1) + m[1:] if m[0] == 0xF0 else m
        d += b"\0\xFF\x2F\0"
        out.append(b"MTrk" + struct.pack(">I", len(d)) + bytes(d))
    open(path, "wb").write(b"MThd" + struct.pack(">IHHH", 6, 1, len(out), div) + b"".join(out))


def write_abs(path, events):
    """events: [(seconds, bytes)], one track."""
    write(path, [[(round(t * 960), m) for t, m in events]])
