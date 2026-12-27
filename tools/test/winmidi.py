"""Send MIDI to the synth through WinMM (no dependencies, Windows only)."""
import ctypes as C
import time

W = C.WinDLL("winmm")


class CAPS(C.Structure):
    _fields_ = [("mid", C.c_ushort), ("pid", C.c_ushort), ("ver", C.c_uint), ("name", C.c_wchar * 32),
                ("tech", C.c_ushort), ("v", C.c_ushort), ("n", C.c_ushort), ("mask", C.c_ushort), ("sup", C.c_uint)]


class HDR(C.Structure):
    _fields_ = [("data", C.c_char_p), ("len", C.c_uint), ("rec", C.c_uint), ("user", C.c_size_t), ("flags", C.c_uint),
                ("next", C.c_void_p), ("res", C.c_size_t), ("off", C.c_uint), ("r", C.c_size_t * 8)]


def outputs():
    r = []
    for i in range(W.midiOutGetNumDevs()):
        c = CAPS()
        W.midiOutGetDevCapsW(C.c_size_t(i), C.byref(c), C.sizeof(c))
        r.append(c.name)
    return r


class Out:
    def __init__(self, names=("Pico", "TinyUSB")):
        o = outputs()
        for i, n in enumerate(o):
            if any(x in n for x in names):
                break
        else:
            raise SystemExit(f"synth not found in {o}")
        self.h = C.c_void_p()
        e = W.midiOutOpen(C.byref(self.h), i, None, None, 0)
        if e:
            raise SystemExit(f"midiOutOpen({n}) error {e}")

    def send(self, m):
        if not m:
            return
        if m[0] == 0xF0:
            h = HDR(data=bytes(m), len=len(m))
            W.midiOutPrepareHeader(self.h, C.byref(h), C.sizeof(h))
            W.midiOutLongMsg(self.h, C.byref(h), C.sizeof(h))
            t = time.time()
            while not h.flags & 1 and time.time() - t < 2:
                time.sleep(0.0005)
            W.midiOutUnprepareHeader(self.h, C.byref(h), C.sizeof(h))
        else:
            W.midiOutShortMsg(self.h, int.from_bytes(bytes(m), "little"))

    def play(self, evs, limit=1e9, start=0.0):
        W.timeBeginPeriod(1)
        t0 = time.perf_counter() - start
        for t, m in evs:
            if t > limit:
                break
            if t >= start:
                while (d := t - (time.perf_counter() - t0)) > 0:
                    time.sleep(d if d > 0.002 else 0)
            elif m and m[0] & 0xF0 in (0x80, 0x90):
                continue
            self.send(m)
        W.timeEndPeriod(1)

    def panic(self):
        for c in range(16):
            for cc in (123, 120, 121):
                self.send(bytes([0xB0 | c, cc, 0]))

    def close(self):
        W.midiOutClose(self.h)
