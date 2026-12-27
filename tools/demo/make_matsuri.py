"""Composes data/matsuri.mid: "MATSURI 48K", a summer festival: shakuhachi and koto at dusk, then taiko, flute, shamisen and chip voices."""
import compose
from compose import *

BPM = 72
FAST = 138
F1 = bars("Am Am G Am F G Em Am")
F2 = bars("F G Em Am F G Am Am")
M_1 = ["A5:.75 C6:.25 A5:.5 G5:.5 E5:.5 G5:.5 A5:1  A5:.5 C6:.5 D6:.5 C6:.5 A5:1 -:1", "D6:.75 E6:.25 D6:.5 B5:.5 G5:.5 A5:.5 B5:1  A5:.5 G5:.5 E5:.5 G5:.5 A5:1 -:1",
       "C6:.75 D6:.25 C6:.5 A5:.5 F5:.5 A5:.5 C6:1  B5:.5 D6:.5 E6:.5 D6:.5 B5:1 G5:1", "E6:.5 D6:.5 B5:.5 G5:.5 E5:.5 G5:.5 B5:1  A5:1 E5:.5 G5:.5 A5:1 -:1"]
M_2 = ["A5:1 C6:1 F6:1.5 E6:.5  D6:1 B5:.5 D6:.5 G6:1 D6:1", "E6:1.5 D6:.5 B5:1 G5:1  A5:.5 C6:.5 E6:1 C6:1 A5:1",
       "A5:.5 C6:.5 F6:1 E6:.5 C6:.5 A5:1  B5:.5 D6:.5 G6:1 E6:.5 D6:.5 B5:1", "A6:1.5 G6:.5 E6:1 D6:.5 C6:.5  A5:2 -:2"]
RIFF = ["A3:.5 A3:.25 A3:.25 C4:.5 D4:.5 E4:.5 D4:.25 C4:.25 A3:1  A3:.5 A3:.25 A3:.25 C4:.5 D4:.5 E4:.5 G4:.5 E4:1",
        "G3:.5 G3:.25 G3:.25 B3:.5 D4:.5 E4:.5 D4:.25 B3:.25 G3:1  A3:.5 A3:.25 A3:.25 C4:.5 D4:.5 E4:.5 D4:.5 A3:1",
        "F3:.5 F3:.25 F3:.25 A3:.5 C4:.5 D4:.5 C4:.25 A3:.25 F3:1  G3:.5 G3:.25 G3:.25 B3:.5 D4:.5 E4:.5 D4:.5 G3:1",
        "E3:.5 E3:.25 E3:.25 G3:.5 B3:.5 D4:.5 B3:.25 G3:.25 E3:1  A3:.5 A3:.25 A3:.25 C4:.5 D4:.5 E4:1 A3:1"]

SHAKU, KOTO, SHAMI, FUE, TAIKO, CHIP, BASS, KAKE, STR, SAW, CRICK = 0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 11
sysex(0, 0x40, 0, 0x7F, 0)
sysex(.3, 0x40, 1, 0x30, 4)
for c, p, bk, v, pan, rev, dly in ((SHAKU, 77, 0, 104, 60, 80, 40), (KOTO, 107, 0, 104, 84, 60, 20), (SHAMI, 106, 0, 100, 40, 35, 0), (FUE, 72, 0, 106, 70, 50, 20), (TAIKO, 116, 0, 112, 64, 50, 0),
                                   (CHIP, 80, 3, 84, 90, 35, 35), (BASS, 38, 1, 92, 64, 6, 0), (KAKE, 54, 0, 96, 64, 60, 0), (STR, 50, 0, 66, 64, 60, 0), (SAW, 81, 8, 84, 50, 40, 30),
                                   (CRICK, 80, 2, 74, 110, 50, 0)):
    prog(c, .5, p, bk, v, pan, rev, 0, dly)
cc(9, .5, 7, 98); cc(9, .5, 91, 35)


def scoop(c, b, a, l=.25):
    for i in range(9): bend(c, b + i * l / 8, a * (1 - i / 8))


def taiko(t, n, pat, rim="", vel=112):
    """x big drum, o small drum, k rim; 16 steps"""
    for i in range(n * 16):
        s = pat[i % len(pat)]; r = rim[i % len(rim)] if rim else "-"
        if s in "xX": note(TAIKO, t + i / 4, .8, 38, vel if s == "x" else 126); note(9, t + i / 4, .2, 41, 84)
        if s == "o": note(TAIKO, t + i / 4, .4, 50, vel - 22)
        if r == "k": note(9, t + i / 4, .1, 31, 90)


def kane(t, n):
    """the little hand gong: chan chiki, chan chiki"""
    for i in range(n * 8):
        for o, k, v in ((0, 67, 78), (.25, 68, 40), (.375, 68, 52)) if i % 2 == 0 else ((0, 68, 66), (.25, 68, 44)): note(9, t + i / 2 + o, .1, k, v)


def shout(b, ns=(57, 64), vel=108):
    for n in ns: note(KAKE, b, .3, n, vel)


# dusk (miyako-bushi scale on E): insects, shakuhachi, koto
t = 1.0
for i in range(14):
    for k in range(5): note(CRICK, t + i * 2 + .3 * (i % 3) + k / 12, .05, 105, 60, True)
line(SHAKU, t + 1, "E5:2.5 F5:.5 E5:2 -:1  B4:1.5 C5:.5 E5:1 C5:.5 B4:2.5 -:1  A4:1 B4:1 C5:.5 E5:1.5 F5:1 E5:1 C5:.5 B4:3.5", 96, gate=1)
for b in (1, 7, 13, 17.5): scoop(SHAKU, t + b, -1)
for a, b in ((2.0, 3.2), (4.3, 5.6), (11, 12.2), (20.5, 23)): ramp(SHAKU, t + a, t + b, 1, 0, 70, 8); cc(SHAKU, t + b + .1, 1, 0)
for b, ns in ((0, (40, 52, 59, 64)), (5.5, (77, 76, 72, 71, 69, 65, 64)), (8, (45, 57, 64)), (12, (40, 52, 59)), (13.5, (64, 65, 69, 71, 72)), (16, (41, 53, 60)), (19, (76, 72, 71, 69, 65, 64)), (21, (40, 47, 52, 59, 64))):
    for i, n in enumerate(ns): note(KOTO, t + b + i * (.13 if len(ns) > 4 else .06), 2, n, 94 - i * 3)
for i in range(3): note(TAIKO, t + 23 + i * .0, 2, 36, 96) if i == 0 else None
t += 25
b, d = t, 1.0                       # drum strokes that close up into a roll
while d > .08: note(TAIKO, b, .5, 38, min(120, 70 + (1 - d) * 60)); b += d; d *= .82
t = float(int(b) + 1)
tempo(t, FAST)
note(TAIKO, t, 1.5, 33, 126); note(9, t, .5, 49, 100); shout(t + 1); shout(t + 1.5)
for o in (2, 2.5, 3, 3.25, 3.5, 3.75): note(9, t + o, .1, 31, 100)
t += 4

DON = "x---x-o-x-x---o-x---x-o-x-x-x-o-"
taiko(t, 4, DON, "--k---k---k-k-k-"); kane(t, 4); melody(SHAMI, t, RIFF[:2], vel=100, gate=.8); shout(t + 7); shout(t + 7.5); shout(t + 15); shout(t + 15.5); t += 16

melody(FUE, t, M_1, vel=102, gate=.88); melody(SHAMI, t, RIFF, vel=96, gate=.8); taiko(t, 8, DON, "--k---k---k-k-k-"); kane(t, 8)
for b in (0, 8, 16, 24): scoop(FUE, t + b, -2, .12)
shout(t + 7); shout(t + 15); shout(t + 31); t += 32


def band(t, prg, vel=100):
    bass(BASS, prg, t, "r-r-o-r-r-r-o-ro", vel)
    drum(t, len(prg), {"k": "x---x---x---x---", "s": "----x-------x--.", "o": "--x---x---x---x-"}, 1); fill(t + len(prg) * 4 - 4, 1)


melody(FUE, t, M_1, vel=104, gate=.88); melody(CHIP, t, M_1, vel=84, oct=-1, gate=.6); melody(SHAMI, t, RIFF, vel=98, gate=.8)
taiko(t, 8, DON); kane(t, 8); band(t, F1); arp(KOTO, F1, t, 69, [0, 1, 2, 3], .25, 64)
note(9, t, .5, 49, 108); shout(t + 7); shout(t + 15); shout(t + 31); t += 32


def refrain(t, big):
    note(9, t, .5, 49, 114)
    sing(FUE, t, M_2, vel=106, depth=30, oct=0); melody(SAW, t, M_2, vel=96, oct=-1); pad(STR, F2, t, 57, 78)
    arp(CHIP, F2, t, 69, [0, 1, 2, 3], 1 / 6 if not big else 1 / 8, 68, .8); arp(KOTO, F2, t, 57, [0, 2, 1, 3, 2, 4, 3, 5], .25, 78)
    taiko(t, 8, DON); kane(t, 8); band(t, F2, 106); melody(SHAMI, t, [RIFF[2], RIFF[3], RIFF[2], RIFF[0]], vel=90, gate=.8)
    shout(t + 30); shout(t + 31)


refrain(t, False); t += 32

# the drums alone: question and answer
note(9, t, .5, 57, 112)
Q = ["x---x---x-x-x---", "o-o-o-ooo-o-o---", "x-x-x---x-x-x---", "ooo-ooo-o-o-o---", "x--x--x-x--x--x-", "o--o--o-o-ooo---", "x-o-x-o-xoxoxoxo", "xxooxxooxxxxxxxx"]
for i, q in enumerate(Q):
    taiko(t + i * 4, 1, q, "k-k-k-k-k-k-k-k-" if i % 2 else "", 116)
    if i < 6: shout(t + i * 4 + 3.5, (57, 64) if i % 2 == 0 else (60, 67))
ramp(TAIKO, t + 28, t + 32, 11, 70, 127); t += 32

# lanterns on the river: half the band leaves
note(TAIKO, t, 2, 33, 120)
for i, m in enumerate(M_2): line(SHAKU, t + i * 8, m, 92, oct=-1, gate=1)
for b in (2, 16, 24): scoop(SHAKU, t + b, -1, .3)
arp(KOTO, F2, t, 57, [0, 2, 4, 3, 5, 4, 2, 1], .5, 88, 1.8); pad(STR, F2, t, 57, 70)
for b, d, ch in each(F2, t): note(BASS, b, 3.6, (tones(ch)[0] - 28) % 12 + 28, 84)
for i in range(8): note(9, t + i * 4 + 2, .3, 81, 60)
for i in range(16): note(TAIKO, t + 28 + i / 4, .3, 38, 50 + i * 5)
t += 32

compose.key = 2
refrain(t, True); melody(CHIP, t, M_2, vel=84, oct=-1, gate=.5); t += 32
note(9, t, .5, 57, 116)
melody(FUE, t, M_1, vel=110, gate=.88); melody(SAW, t, M_1, vel=98, oct=-1, gate=.85); melody(SHAMI, t, RIFF, vel=100, gate=.8); taiko(t, 8, DON); kane(t, 8); band(t, F1, 106)
arp(CHIP, F1, t, 69, [0, 1, 2, 3], 1 / 8, 70, .8); pad(STR, F1, t, 57, 78); arp(KOTO, F1, t, 57, [0, 2, 1, 3], .25, 78)
shout(t + 7); shout(t + 15); shout(t + 23); t += 32

# iyo--- pon!
for c, n in ((FUE, 81), (SAW, 69), (SHAMI, 57), (KOTO, 57), (KOTO, 64), (BASS, 33)): note(c, t, .4, n, 112)
note(TAIKO, t, 1.5, 31, 127); note(9, t, .5, 49, 116)
prog(KAKE, t + 1.5, 53, 0, 112, 64, 60)
note(KAKE, t + 2.5, 3.2, 57, 104)
for i in range(25): bend(KAKE, t + 3 + i * .1, 2 * (i / 24) ** 2)
note(TAIKO, t + 6.5, .5, 57, 122); note(9, t + 6.5, .2, 76, 112); note(9, t + 6.5, .2, 31, 110)
t += 9

if __name__ == "__main__":
    save("matsuri.mid", BPM, t)
