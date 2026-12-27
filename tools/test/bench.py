"""Hold many sustained notes on the board and report the cost per voice (cycles per output sample, both cores together)."""
import time
import stats
import winmidi
SETS = {"strings (filter)": [48] * 15, "organ/pads mix": [16, 19, 48, 50, 52, 61, 65, 73, 80, 81, 88, 89, 90, 21, 40]}
o = winmidi.Out()
for name, progs in SETS.items():
    for want in (8, 12, 16):
        o.send(bytes([0xF0, 0x7E, 0x7F, 9, 1, 0xF7]))
        time.sleep(0.2)
        base = stats.read(True)
        for i, p in enumerate(progs):
            ch = i if i < 9 else i + 1
            o.send(bytes([0xC0 | ch, p]))
            o.send(bytes([0xB0 | ch, 7, 40]))
            for k in range(want):
                o.send(bytes([0x90 | ch, 40 + (i * 3 + k * 5) % 44, 80]))
            time.sleep(0.01)
        time.sleep(1.2)
        s = stats.read()
        l, b = (float(x["load"][:-1]) for x in (s, base))
        v = s["voices"]
        print(f"{name:18s} voices {v:3d} load {l:.0f}% steals {s["steals"]} peak {s["peak_load"]} underruns {s["underruns"]} -> {(l - b) / 100 * 2 * 380e6 / 47883 / max(v, 1):.1f} cycles/sample/voice, base {b:.0f}%")
o.panic()
o.close()
