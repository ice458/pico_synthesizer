"""Composes data/castle.mid: "CLOCKWORK CASTLE", a waltz in D minor for harpsichord, orchestra and organ. The clock is wound up, runs, and runs down again."""
import compose
from compose import *

BPM = 164
compose.meter = 3
A = bars("Dm A7 Dm Gm Dm Bb Gm A7 Dm A7 Dm F Gm Dm A7 Dm")
B = bars("F C Dm Am Bb F Gm C F C Dm A7 Bb Gm A7 A7")
C = bars("Dm Dm C C Bb Bb A7 A7 Dm Dm C C Bb Gm A7 A7")
M_A = ["D5:1 F5:1 A5:1  G5:.5 F5:.5 E5:1 C#5:1", "D5:1 A5:1 D6:1  D6:.5 C6:.5 Bb5:1 G5:1",
       "A5:1.5 G5:.5 F5:1  F5:.5 E5:.5 D5:1 Bb4:1", "G4:.5 Bb4:.5 D5:1 G5:1  E5:1 C#5:1 A4:1",
       "D5:1 F5:1 A5:1  G5:.5 F5:.5 E5:1 C#5:1", "D5:.5 E5:.5 F5:.5 G5:.5 A5:1  C6:2 A5:1",
       "Bb5:.5 A5:.5 G5:1 D6:1  A5:1 F5:1 D5:1", "E5:.5 F5:.5 G5:.5 E5:.5 C#5:1  D5:2 -:1"]
M_B = ["A5:2 C6:1  G5:2 E5:1", "F5:2 A5:1  E5:3", "D5:1 F5:1 Bb5:1  A5:2 F5:1", "G5:1.5 A5:.5 Bb5:1  G5:3",
       "A5:2 C6:1  G5:1 C6:1 E6:1", "D6:2 A5:1  C#6:2 A5:1", "D6:1 Bb5:1 F5:1  G5:1 Bb5:1 D6:1", "C#6:3  E6:1.5 C#6:.5 A5:1"]
HORN = ["A3:3  G3:3", "F3:3  E3:3", "F3:3  A3:3", "G3:3  C4:3", "C4:3  G3:3", "F3:3  A3:3", "F3:3  G3:3", "E3:3  A3:2 G3:1"]
M_C = ["D5:4.5 E5:.5 F5:.5 G5:.5", "E5:4.5 D5:.5 E5:.5 G5:.5", "F5:3 D5:1.5 F5:1.5", "E5:3 C#5:3",
       "A5:4.5 G5:.5 F5:.5 A5:.5", "G5:3 C6:3", "Bb5:3 D6:3", "C#6:3 E6:3"]

HPS, PIZ, STR, BOX, FLU, HRN, ORG, CHO, BELL, CHIP, LOW, CLOCK, BRS = 0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 11, 12, 13
sysex(0, 0x40, 0, 0x7F, 0)
sysex(.3, 0x40, 1, 0x30, 4)   # hall 2
for c, p, bk, v, pan, rev in ((HPS, 6, 0, 104, 54, 50), (PIZ, 45, 0, 92, 80, 55), (STR, 48, 0, 82, 50, 65), (BOX, 10, 0, 104, 72, 80), (FLU, 73, 0, 88, 84, 60),
                              (HRN, 60, 0, 88, 40, 65), (ORG, 19, 0, 76, 64, 70), (CHO, 52, 0, 80, 64, 80), (BELL, 14, 0, 104, 64, 90), (CHIP, 80, 3, 84, 94, 45),
                              (LOW, 43, 0, 100, 70, 45), (CLOCK, 115, 0, 84, 64, 60), (BRS, 61, 0, 86, 76, 50)):
    prog(c, .5, p, bk, v, pan, rev, 0, 30 if c == CHIP else 0)
ev(9, .5, 0xC0, 48); cc(9, .5, 7, 100); cc(9, .5, 91, 55)


def oompah(t, prg, c=PIZ, vel=84):
    for b, d, ch in each(prg, t):
        r = (tones(ch)[0] - 36) % 12 + 36
        note(LOW, b, .8, r, vel + 12)
        for o in (1, 2):
            for x in voicing(ch, 57): note(c, b + o, .4, x, vel)


def tick(t, n, vel=80):
    for i in range(n * 3): note(9, t + i, .1, 76 if i % 2 == 0 else 77, vel if i % 3 == 0 else vel - 18)


def timp(t, pat, vel=100):
    for w in pat.split():
        b, n = w.split(":"); note(9, t + float(b), .6, NAMES[n[0]] + 36 + 12 * (NAMES[n[0]] < 5), vel)


def runs(c, prg, t, low, vel):
    """eighth-note figure through the chord"""
    for b, d, ch in each(prg, t):
        v = voicing(ch, low, 6)
        for i, u in enumerate((0, 2, 1, 3, 2, 4)): note(c, b + i / 2, .45, v[u], vel + (10 if i == 0 else 0))


# the clock: wound up, strikes, the music box starts
t = 1.0
for i in range(12): note(9, t + i * .25, .05, 75, 40 + i * 5)
t += 3
tick(t, 12, 74)
for i in (0, 3, 6): note(BELL, t + i, 6, 50, 96)
melody(BOX, t + 12, M_A[:4], vel=84, gate=1.5, oct=1)
for b, d, ch in each(A[:8], t + 12): note(BOX, b, 2.5, voicing(ch, 62)[0], 66)
t += 36
ramp(STR, t - 3, t, 11, 20, 127)
for n in (61, 64, 69): note(STR, t - 3, 2.8, n, 78)

melody(HPS, t, M_A, vel=100, gate=.85); oompah(t, A); tick(t, 16, 62)
melody(HPS, t, M_A, vel=72, gate=.85, oct=-1); timp(t, "0:D 21:A 24:D 45:D"); t += 48

melody(HPS, t, M_A, vel=100, gate=.85); melody(FLU, t, M_A, vel=92, oct=1); oompah(t, A, vel=88); tick(t, 16, 62)
pad(STR, A, t, 57, 78); runs(CHIP, A, t, 62, 62)
drum(t, 16, {"s": ("-" * 12) * 3 + "----.-x-x-x-"}); timp(t, "0:D 9:G 21:A 23:A 24:D 33:F 42:A 45:D 46:A 47:D"); t += 48

# the ballroom: F major
for c, o in ((STR, 0), (FLU, 0)): sing(c, t, M_B, vel=98 if c == STR else 84, oct=o, depth=30)
melody(STR, t, M_B, vel=80, oct=-1); melody(HRN, t, HORN, vel=88, gate=.98); pad(CHO, B, t, 60, 74)
for b, d, ch in each(B, t):
    v = voicing(ch, 48, 9)
    note(LOW, b, 2.6, (tones(ch)[0] - 36) % 12 + 36, 96)
    for i in range(6): note(HPS, b + i / 2, .5, v[i + 1], 74)
    for x in v[3:6]: note(PIZ, b + 1, .4, x, 74); note(PIZ, b + 2, .4, x, 70)
note(9, t, 1, 59, 92); note(9, t + 24, 1, 59, 88); timp(t, "0:F 21:C 24:F 33:A 42:A 43:A 44:A 45:A 45.5:A 46:A 46.5:A 47:A 47.5:A"); t += 48

# the machine room: organ, a falling bass, everything turns
note(9, t, 1, 59, 110); note(9, t, 1, 36, 110)
pad(ORG, C, t, 50, 88, 5); sing(CHO, t, M_C, vel=96, depth=25); runs(HPS, C, t, 57, 92); tick(t, 16, 88)
runs(CHIP, C, t + .0, 69, 70)
for b, d, ch in each(C, t):
    r = (tones(ch)[0] - 38) % 12 + 26 if ch != "Dm" else 38
    r = {"Dm": 38, "C": 36, "Bb": 34, "A7": 33, "Gm": 31}[ch]
    for i in range(6): note(LOW, b + i / 2, .4, r + (12 if i % 2 else 0), 104 if i == 0 else 88)
drum(t, 16, {"k": "x-----x-----", "s": "----x---x-.."}, 1)
pad(STR, C, t + 0, 57, 80)
for i in range(8): note(BELL, t + i * 6, 5, {0: 62, 1: 60, 2: 58, 3: 57}[i % 4], 92)
for i in range(12): note(9, t + 45 + i / 4, .2, 38, 50 + i * 6)
t += 48

# the whole castle, a tone higher
compose.key = 2
note(9, t, 1, 59, 118); note(9, t + 24, 1, 59, 110)
melody(HPS, t, M_A, vel=104, gate=.85); melody(STR, t, M_A, vel=102); melody(BRS, t, M_A, vel=98, oct=-1, gate=.9); melody(FLU, t, M_A, vel=92, oct=1)
runs(CHIP, A, t, 69, 76); pad(CHO, A, t, 60, 84); pad(ORG, A, t, 50, 70, 4); oompah(t, A, HRN, 84)
drum(t, 16, {"k": "x-----x---x-", "s": "----x---x---"}, 1)
for i in range(12): note(9, t + 45 + i / 4, .2, 38, 50 + i * 6)
t += 48
note(9, t, 1, 59, 118); note(9, t + 24, 1, 59, 114)
sing(STR, t, M_B, vel=106, depth=30); melody(BRS, t, M_B, vel=100, oct=-1); melody(CHIP, t, M_B, vel=92, oct=1 - 1, gate=.8); melody(FLU, t, M_B, vel=90, oct=1)
melody(HRN, t, HORN, vel=94, gate=.98); pad(CHO, B, t, 60, 86); pad(ORG, B, t, 50, 72, 4); runs(HPS, B, t, 60, 88)
for b, d, ch in each(B, t):
    r = (tones(ch)[0] - 36) % 12 + 36
    for o in (0, 1, 2): note(LOW, b + o, .8, r + (12 if o == 1 else 0), 104)
drum(t, 16, {"k": "x-----x-----", "s": "----x---x-.-"}, 2)
for i in range(24): note(9, t + 42 + i / 4, .2, 38, 44 + i * 3.4)
t += 48

# last chord, then the spring runs down
END = bars("Dm Bb Gm A7")
for i, ch in enumerate(("Dm", "Bb", "Gm", "A7")):
    for c, lo, n in ((BRS, 57, 4), (STR, 62, 4), (ORG, 50, 4), (CHO, 62, 3)):
        for x in voicing(ch, lo, n): note(c, t + i * 3, 1.6 if i < 3 else 2.8, x, 104)
    note(LOW, t + i * 3, 2, (tones(ch)[0] - 33) % 12 + 33, 110); note(9, t + i * 3, .5, 36, 116); note(9, t + i * 3, .5, 38, 104)
    for k in range(6): note(HPS, t + i * 3 + k / 2, .4, voicing(ch, 62, 6)[5 - k], 96)
t += 12
for c, lo, n in ((BRS, 57, 4), (STR, 62, 5), (ORG, 50, 5), (CHO, 62, 3)):
    for x in voicing("Dm", lo, n): note(c, t, 5.5, x, 106)
    ramp(c, t + 2, t + 5.5, 11, 127, 20)
note(LOW, t, 5, 38, 112); note(9, t, 1, 59, 120); note(9, t, 1, 36, 120); note(BELL, t, 8, 50, 108)
t += 9
b = t
for i, w in enumerate("D6 F6 A6 G6 F6 E6 C#6 D6".split()):
    d = (1, 1, 1, .5, .5, 1, 1, 3)[i]
    tempo(b, 150 - i * 13)
    line(BOX, b, f"{w}:{d}", 80 - i * 3, gate=1.5)
    if d >= 1: note(9, b, .1, 76 + i % 2, 66 - i * 5)
    b += d
note(BOX, b - 3, 3, 62, 56)
t = b + 1

if __name__ == "__main__":
    save("castle.mid", BPM, t)
