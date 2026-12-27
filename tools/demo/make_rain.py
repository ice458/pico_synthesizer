"""Composes data/rain.mid: "RAIN ON PLATFORM 2", a slow swing for a wet evening. Alto sax, electric piano, upright bass, brushes; vibraphone and piano solos."""
import compose
from compose import *

BPM = 84
A1 = bars("Fm9 Bb13 EbM9 C7b9 Fm9 Bb13 Gm7,C7b9 Fm9,Bb13")
A2 = bars("Fm9 Bb13 EbM9 C7b9 Fm9 Bb13 Eb69 Eb69")
B = bars("AbM9 Db9 Gm7 C7b9 Fm7 F9 Bb9sus Bb13")
M_A = ["-:.5 C5:.5 Eb5:.5 G5:1 F5:.5 Eb5:.5 C5:.5  D5:1.5 C5:.5 G4:1.5 -:.5",
       "Bb4:.5 D5:1 F5:.5 Eb5:.5 D5:.5 Bb4:.5 G4:.5  Db5:1 Bb4:.5 G4:.5 E4:1 G4:1",
       "-:.5 C5:.5 Eb5:.5 G5:1 Ab5:.5 G5:.5 Eb5:.5  F5:1.5 D5:.5 C5:1 G4:1"]
M_A1 = M_A + ["F5:1 D5:.5 Bb4:.5 Db5:1 Bb4:.5 G4:.5  Ab4:.5 C5:.5 Eb5:.5 C5:.5 D5:1 -:1"]
M_A2 = M_A + ["Eb5:1.5 D5:.5 Bb4:1 C5:1  Bb4:3 -:1"]
M_B = ["Eb5:2 C5:1 G5:1  F5:1.5 Eb5:.5 B4:1 Ab4:1", "Bb4:.5 D5:.5 F5:1.5 D5:.5 Bb4:1  Db5:1.5 E5:.5 G5:1 Bb5:1",
       "Ab5:1.5 G5:.5 Eb5:1 C5:1  A4:.5 C5:.5 Eb5:.5 G5:1.5 F5:1", "Eb5:2 C5:1 F5:1  D5:1.5 C5:.5 Ab4:1 G4:1"]
VIBES = ["C6:.5 Ab5:.5 G5:.5 Eb5:.5 C5:.5 Eb5:.5 G5:.5 Bb5:.5  Ab5:.5 F5:.5 D5:.5 C5:.5 D5:1 -:1",
         "G5:.5 Bb5:.5 D6:.5 F6:.5 D6:1 Bb5:.5 G5:.5  E5:.5 G5:.5 Bb5:.5 Db6:.5 C6:.5 Bb5:.5 G5:.5 E5:.5",
         "F5:.5 Ab5:.5 C6:.5 Eb6:1 C6:.5 Ab5:.5 G5:.5  F5:1 D5:.5 F5:.5 Ab5:1 C6:1",
         "Bb5:.5 F5:.5 D5:.5 F5:.5 E5:.5 G5:.5 Bb5:.5 Db6:.5  C6:.5 Ab5:.5 Eb5:.5 C5:.5 D5:.5 F5:.5 Ab5:.5 C6:.5"]
PIANO = ["Eb6:1.5 C6:.5 Ab5:.5 G5:.5 Eb5:1  -:.5 C5:.5 D5:.5 F5:.5 Ab5:.5 C6:.5 D6:1",
         "D6:.5 Bb5:.5 G5:.5 F5:.5 G5:1 D5:1  E5:.5 Bb5:.5 Db6:.5 E6:.5 Db6:.5 Bb5:.5 G5:.5 E5:.5",
         "Ab5:.5 Ab5:.5 C6:.5 Ab5:.5 Eb6:1 C6:1  Ab5:.5 G5:.5 F5:.5 D5:.5 C5:1 D5:1",
         "Bb4:.5 C5:.5 Eb5:.5 F5:.5 G5:.5 Bb5:.5 C6:1  Bb5:3 -:1"]
GUIDE = ["C5:4  D5:4", "D5:4  Db5:4", "C5:4  D5:4"]  # one inner voice through the changes

SAX, EP, BASS, VIB, PNO, STR, RAIN, GTR, CLA = 0, 1, 2, 3, 4, 5, 6, 7, 8
sysex(0, 0x40, 0, 0x7F, 0)
sysex(.3, 0x40, 1, 0x30, 3)   # hall 1
sysex(.3, 0x40, 1, 0x38, 1)
t = 1.0
prog(SAX, .5, 65, 0, 104, 58, 55, 0, 30)
prog(EP, .5, 4, 0, 84, 44, 45, 45)
prog(BASS, .5, 32, 0, 104, 64, 12)
prog(VIB, .5, 11, 0, 96, 90, 60, 0, 30)
prog(PNO, .5, 0, 0, 88, 76, 50)
prog(STR, .5, 49, 0, 62, 64, 75, 20)
prog(RAIN, .5, 122, 1, 86, 64, 40)
prog(GTR, .5, 26, 0, 78, 30, 35)
prog(CLA, .5, 71, 0, 80, 84, 60)
ev(9, .5, 0xC0, 40); cc(9, .5, 7, 112); cc(9, .5, 91, 35)


def brushes(t, n, ride=False):
    for i in range(n * 4):
        b = t + i
        note(9, b, .5, 40, 62 if i % 2 else 50)                          # the brush keeps circling
        if i % 2: note(9, b, .2, 44, 74); note(9, b, .2, 38, 60)
        if ride: note(9, b, .3, 51, 74 if i % 2 else 64); note(9, b + .5, .3, 51, 50) if i % 2 else None
        if i % 8 == 0: note(9, b, .2, 36, 66)
        if i % 8 == 5: note(9, b + .5, .2, 36, 54)
    note(9, t + n * 4 - .5, .2, 38, 78)


# rain alone, a station bell, then the electric piano finds the chords
for i in range(5): note(RAIN, t + i * 46, 47, 60 + i % 2, 96)  # two keys: the overlap must not cut the next one
for i, n in enumerate((79, 75, 77, 70)): note(VIB, t + 2 + i, 2.5, n, 78, True)
t += 8
compose.swing = True
comp(EP, A1[4:], t, 56, ((0, 1.8), (2.5, 1.2)), 72)
line(VIB, t + 8, "-:2 D6:.5 Bb5:.5 G5:1  -:2 C6:.5 Ab5:.5 F5:1", 70)
for b, n in ((8, 43), (10, 36), (12, 41), (14, 34), (15, 33)): note(BASS, t + b, 1.8 if b < 14 else .9, n, 92)
note(9, t + 14, .5, 40, 60); note(9, t + 15, .5, 38, 70); note(9, t + 15.5, .3, 38, 58)
t += 16

EPH = ((.0, 1.3), (1.5, .4), (3.5, .45))
sing(SAX, t, M_A1, vel=92); comp(EP, A1, t, 56, EPH, 74); walk(BASS, A1, t, 96); brushes(t, 8); t += 32
sing(SAX, t, M_A2, vel=98); comp(EP, A2, t, 56, EPH, 76); walk(BASS, A2, t, 98); brushes(t, 8)
melody(STR, t, GUIDE + ["C5:4  Bb4:4"], vel=72, gate=1); t += 32
sing(SAX, t, M_B, vel=104); comp(EP, B, t, 56, ((0, 1.8), (2.5, 1.2)), 78); walk(BASS, B, t, 100); brushes(t, 8, True)
spad(STR, B, t, 56, 62); comp(GTR, B, t, 56, ((1, .3), (3, .3)), 70)
line(CLA, t + 8, "-:2.5 F5:.5 G5:.5 Bb5:.5  -:4  -:2.5 G4:.5 Bb4:.5 C5:.5", 74); t += 32
sing(SAX, t, M_A2, vel=98); comp(EP, A2, t, 56, EPH, 76); walk(BASS, A2, t, 98); brushes(t, 8)
melody(CLA, t, GUIDE + ["C5:4  G4:4"], vel=80, gate=1)
line(VIB, t + 28, "-:1 Bb5:.5 C6:.5 D6:.5 F6:.5 G6:1", 76); t += 32

# solos
melody(VIB, t, VIBES, vel=92, gate=1.4); comp(EP, A1, t, 56, ((.5, .4), (2, .9)), 66); comp(GTR, A1, t, 56, ((1, .3), (3, .3)), 66)
walk(BASS, A1, t, 102); brushes(t, 8, True); t += 32
melody(PNO, t, PIANO, vel=94, gate=1.05); comp(PNO, A2, t, 50, ((.5, .4), (2.5, .9)), 64); comp(GTR, A2, t, 56, ((1, .3), (3, .3)), 68)
walk(BASS, A2, t, 104); brushes(t, 8, True); spad(STR, A2, t, 56, 56)
note(9, t + 31, .5, 49, 60); t += 32

# last time round, and the train leaves
sing(SAX, t, M_A2[:3], vel=106); comp(EP, A2[:6], t, 56, EPH, 78); walk(BASS, A2[:6], t, 102); brushes(t, 6, True)
melody(CLA, t, GUIDE, vel=80, gate=1); melody(STR, t, GUIDE, vel=70, gate=1); t += 24
TAG = bars("Gm7,C7b9 Fm9,Bb13 Gm7,C7b9 Fm9,Bb13")
sing(SAX, t, ["F5:1 D5:.5 Bb4:.5 Db5:1.5 C5:.5  C5:.5 Eb5:.5 G5:1 F5:1 D5:1", "Bb5:1 F5:.5 D5:.5 E5:1.5 G5:.5  Ab5:1 G5:1 F5:1 D5:1"], vel=100)
comp(EP, TAG, t, 56, ((0, 1.3), (2, 1.3)), 74); walk(BASS, TAG, t, 98); brushes(t, 4); spad(STR, TAG, t, 56, 58)
t += 16
compose.swing = False
tempo(t - 4, 76); tempo(t - 2, 66); tempo(t, 72)
note(SAX, t, 7, 70, 88); ramp(SAX, t + 2, t + 6, 1, 0, 55, 8); ramp(SAX, t + 4, t + 7, 11, 127, 30)
note(BASS, t, 6, 39, 96); note(9, t, 1, 49, 58)
for i, n in enumerate((55, 60, 65, 70, 75, 79, 82, 87)): note(EP, t + i * .12, 7, n, 70)
for i, n in enumerate((79, 75, 77, 70)): note(VIB, t + 4 + i, 3, n, 70, True)
spad(STR, bars("Eb69 Eb69"), t, 56, 54); ramp(STR, t + 3, t + 8, 11, 127, 0)
ramp(RAIN, t + 5, t + 14, 11, 127, 0)
tracks[RAIN] = [e for e in tracks[RAIN] if e[0] < (t + 14) * DIV] + [(round((t + 14.2) * DIV), bytes([0x80 | RAIN, k, 0])) for k in (60, 61)]
t += 14.5

if __name__ == "__main__":
    save("rain.mid", BPM, t)
