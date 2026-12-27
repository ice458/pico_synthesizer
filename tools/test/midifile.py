"""Minimal Standard MIDI File reader/writer (no dependencies)."""
import struct


def _vlq(d, p):
    v = 0
    while True:
        b = d[p]
        p += 1
        v = (v << 7) | (b & 0x7F)
        if not b & 0x80:
            return v, p


def load(path):
    """Return [(time_seconds, bytes)] with tempo applied, sorted by time."""
    d = open(path, "rb").read()
    d = d[d.index(b"MThd"):]
    _, fmt, ntrk, div = struct.unpack(">IHHH", d[4:14])
    p, evs, order = 14, [], 0
    for _ in range(ntrk):
        while p + 8 <= len(d) and d[p:p + 4] != b"MTrk":
            p += 8 + struct.unpack(">I", d[p + 4:p + 8])[0]
        if p + 8 > len(d):
            break
        n = struct.unpack(">I", d[p + 4:p + 8])[0]
        p += 8
        end, t, run = min(p + n, len(d)), 0, 0
        while p < end:
            dt, p = _vlq(d, p)
            t += dt
            b = d[p]
            if b == 0xFF:
                ty = d[p + 1]
                ln, p = _vlq(d, p + 2)
                if ty == 0x51:
                    evs.append((t, order, "tempo", int.from_bytes(d[p:p + ln], "big")))
                p += ln
                if ty == 0x2F:
                    evs.append((t, order, "end", None))
                    break
            elif b in (0xF0, 0xF7):
                ln, p = _vlq(d, p + 1)
                body = d[p:p + ln]
                p += ln
                if b == 0xF0:
                    evs.append((t, order, "msg", b"\xF0" + body))
            else:
                if b & 0x80:
                    run = b
                    p += 1
                ln = 1 if run & 0xF0 in (0xC0, 0xD0) else 2
                evs.append((t, order, "msg", bytes([run]) + d[p:p + ln]))
                p += ln
            order += 1
        p = end
    evs.sort(key=lambda e: (e[0], e[1]))
    out, tempo, last, sec = [], 500000, 0, 0.0
    smpte = div & 0x8000
    spt = 1.0 / ((256 - (div >> 8)) * (div & 0xFF)) if smpte else 0
    for t, _, k, v in evs:
        sec += (t - last) * (spt if smpte else tempo / 1e6 / div)
        last = t
        if k == "tempo":
            tempo = v
        elif k == "msg":
            out.append((sec, v))
        else:
            out.append((sec, b""))
    return out
