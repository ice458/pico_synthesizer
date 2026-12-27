"""Composes data/seaside.mid: "SEASIDE EXPRESS", a city-pop / fusion ride: slap bass, cutting guitar, brass, soprano sax and a chip lead."""
import compose
from compose import *

BPM = 116
V = bars("CM9 B7 Em7 Dm7,G13 CM9 B7 Em7 Em9")
P = bars("Am9 Bm7 CM9 D9sus")
K = bars("CM9 D9 Bm7 Em7 Am9 D9 GM9 G9 CM9 D9 Bm7 E7b9 Am9 D9sus GM9 GM9")
M_V = ["-:.5 E5:.5 G5:.5 B5:.75 A5:.25 G5:.5 E5:1  F#5:.75 D#5:.75 B4:.5 -:.5 D#5:.5 F#5:.5 A5:.5",
       "G5:1.5 F#5:.5 E5:.5 D5:.5 B4:1  -:.5 A4:.5 C5:.5 E5:.5 F5:.75 E5:.25 D5:.5 B4:.5",
       "-:.5 E5:.5 G5:.5 B5:.75 C6:.25 B5:.5 G5:1  A5:.75 F#5:.75 D#5:.5 -:.5 B4:.5 D#5:.5 F#5:.5",
       "G5:.5 F#5:.5 E5:1.5 B4:.5 D5:.5 E5:.5  E5:2.5 -:1.5"]
M_P = ["C5:.5 E5:.5 G5:.5 B5:1 A5:.5 G5:.5 E5:.5  D5:.5 F#5:.5 A5:.5 D6:1 B5:.5 A5:.5 F#5:.5",
       "E5:.5 G5:.5 B5:.5 E6:1 D6:.5 B5:.5 G5:.5  A5:1 C6:1 E6:1 D6:1"]
M_K = ["B5:1.5 G5:.5 E5:.5 G5:.5 B5:1  A5:.75 B5:.75 A5:.5 F#5:1 E5:.5 F#5:.5",
       "D5:.5 F#5:.5 A5:1 F#5:.5 D5:.5 F#5:1  G5:1.5 F#5:.5 E5:.5 B4:.5 D5:.5 E5:.5",
       "C5:.5 E5:.5 G5:1 E5:.5 G5:.5 B5:1  A5:.75 F#5:.75 E5:.5 C6:1 A5:1",
       "B5:2.5 A5:.5 F#5:.5 D5:.5  F5:1 G5:.5 A5:.5 B5:1 D6:1",
       "B5:1.5 G5:.5 E5:.5 G5:.5 B5:1  A5:.75 B5:.75 A5:.5 F#5:1 E5:.5 F#5:.5",
       "D5:.5 F#5:.5 A5:1 B5:.5 A5:.5 F#5:1  G#5:1 B5:.5 D6:.5 F6:1 D6:1",
       "E6:1.5 C6:.5 B5:.5 G5:.5 E5:1  G5:.5 A5:.5 C6:.5 E6:.5 D6:1 C6:1",
       "B5:3 A5:.5 F#5:.5  D5:2 -:2"]
SOLO = ["E5:.5 G5:.5 B5:1 D6:.25 B5:.25 A5:.25 G5:.25 E5:1  D#5:.25 F#5:.25 A5:.25 C6:.25 B5:1 A5:.5 F#5:.5 D#5:1",
        "G5:.5 B5:.5 D6:.5 F#6:1 E6:.5 D6:.5 B5:.5  A5:.25 C6:.25 E6:.25 F6:.25 E6:1 B5:.25 D6:.25 F6:.25 D6:.25 B5:1",
        "G6:1.5 E6:.5 D6:.25 B5:.25 G5:.25 E5:.25 G5:1  F#5:.25 A5:.25 B5:.25 D#6:.25 F#6:1.5 D#6:.5 B5:1",
        "E6:.25 D6:.25 B5:.25 A5:.25 G5:.25 A5:.25 B5:.25 D6:.25 E6:1 B5:1  E6:3 -:1"]
STRL = ["E5:4  F#5:4", "D5:4  B4:4", "E5:4  F#5:4", "D5:4  F5:4", "E5:4  F#5:4", "D5:4  D5:4", "E5:4  F#5:4", "D5:4  D5:4"]

CHIP, SAX, BASS, EP, CUT, BRS, STR, GTR, BELL, PNO = 0, 1, 2, 3, 4, 5, 6, 7, 8, 10
sysex(0, 0x40, 0, 0x7F, 0)
sysex(.3, 0x40, 1, 0x30, 2)      # room 3
sysex(.3, 0x40, 1, 0x38, 2)
sysex(.3, 0x40, 1, 0x50, 5); sysex(.3, 0x40, 1, 0x52, 0x6E)
for c, p, bk, v, pan, rev, cho, dly in ((CHIP, 80, 1, 108, 60, 35, 0, 40), (SAX, 64, 0, 108, 64, 45, 0, 35), (BASS, 36, 0, 106, 64, 4, 0, 0), (EP, 5, 0, 82, 44, 35, 50, 0),
                                        (CUT, 27, 0, 78, 100, 20, 30, 0), (BRS, 61, 0, 92, 76, 35, 0, 0), (STR, 48, 0, 74, 50, 55, 0, 0), (GTR, 29, 0, 92, 60, 40, 0, 40),
                                        (BELL, 98, 0, 78, 92, 60, 0, 40), (PNO, 1, 0, 78, 34, 35, 0, 0)):
    prog(c, .5, p, bk, v, pan, rev, cho, dly)
ev(9, .5, 0xC0, 8); cc(9, .5, 7, 100); cc(9, .5, 91, 28)
GROOVE = {"k": "x--x--x---x--x--x--x--x-x-x-----", "s": "----X--.-.--X--.----X--.-.--X-.x", "c": "x.x.x.x.x.x.x...", "o": "--------------x-"}
SLAP = "r--o-ro-r-fo-ro-r--o-ro-f-ro-rol"


def cut(prg, t, vel=74):
    """sixteenth-note guitar: short chords, ghost strokes between them"""
    for b, d, ch in each(prg, t):
        for i in range(int(d * 4)):
            s = "x..x.xx..x.x..x."[int((b - t) % 4 * 4) + i]
            for x in shell(ch, 62)[:3]: note(CUT, b + i / 4, .16 if s == "x" else .06, x, vel if s == "x" else 34)


def stab(prg, t, hits, vel=104):
    comp(BRS, prg, t, 60, hits, vel); comp(BRS, prg, t, 72, hits, vel - 14, lambda ch, low: shell(ch, low)[-1:])


def groove(prg, t, vel=100):
    n = len(prg)
    bass(BASS, prg, t, SLAP, vel); drum(t, n, GROOVE, 1)
    comp(EP, prg, t, 55, ((0, .7), (1.75, .4), (2.5, 1.2)), 82); cut(prg, t)


# doors closing, off we go
t = 1.0
for i, n in enumerate((79, 83, 86, 91, 86, 83)): note(BELL, t + i / 2, 1, n, 92)
for i in range(16): note(9, t + i / 4, .1, 42, 40 + i * 4)
fill(t, 1); t += 4
note(9, t, .5, 49, 114)
INT = bars("CM9 B7 Em9 Dm9,G13")
groove(INT, t); stab(INT, t, ((0, .3), (.75, .3), (3.5, .4))); fill(t + 12, 1)
arp(BELL, INT, t, 67, [0, 1, 2, 3, 4, 3, 2, 1], .5, 70); t += 16

melody(CHIP, t, M_V, vel=100, gate=.85); groove(V, t, 96); fill(t + 28, 1); note(9, t, .5, 49, 100); t += 32
melody(CHIP, t, M_V, vel=104, gate=.85); melody(PNO, t, M_V, vel=78, oct=-1); groove(V, t); stab(V, t, ((3.5, .4),), 96)
spad(STR, V, t, 55, 66); fill(t + 28, 0); t += 32


def rise(t):
    sing(SAX, t, M_P, vel=102, depth=35); melody(CHIP, t, M_P, vel=72, oct=0, gate=.5)
    spad(STR, P, t, 55, 80); comp(EP, P, t, 55, ((0, 1.8), (2, 1.8)), 84); bass(BASS, P, t, "r---r---r---r-l-", 104)
    drum(t, 3, {"k": "x---x---x---x---", "c": "x.x.x.x.x.x.x.x.", "s": "------------x---"}); fill(t + 12, 2)
    stab(P[3:], t + 12, ((0, .3), (1, .3), (2, .3), (3, .3), (3.5, .3)))


def refrain(t, big):
    note(9, t, .5, 49, 118); note(9, t + 32, .5, 57, 112)
    sing(SAX, t, M_K, vel=110, depth=45); melody(STR, t, STRL, vel=88, oct=1, gate=.98); spad(STR, K, t, 55, 62)
    groove(K, t, 106); stab(K, t, ((1.75, .3), (2.5, .5)), 100); fill(t + 28, 1)
    comp(PNO, K, t, 62, ((0, .4), (1.5, .4), (3, .4)), 80)
    arp(BELL, K, t, 74, [0, 2, 1, 3], .5, 62)
    if big: melody(CHIP, t, M_K, vel=88, oct=0, gate=.7); arp(GTR, K, t, 52, [0, 2, 1, 2], .25, 62, .5); drum(t, 16, {"t": "x.x.x.x.x.x.x.x."}, 1)


rise(t); t += 16
refrain(t, False); fill(t + 60, 0); t += 64

# guitar solo, then only bass and drums
note(9, t, .5, 57, 112)
prog(GTR, t - .1, 29, 0, 104, 64, 45, 0, 45)
melody(GTR, t, SOLO, vel=108, gate=1.0); groove(V, t); stab(V, t, ((.0, .3), (3.5, .4)), 92); spad(STR, V, t, 55, 70)
for b in (2, 11, 18, 29): ramp(GTR, t + b, t + b + .8, 1, 0, 70, 6); cc(GTR, t + b + 1.2, 1, 0)
for b, a in ((11, -1), (16, -2), (28, -2)):
    for i in range(7): bend(GTR, t + b + i * .05, a * (1 - i / 6))
fill(t + 28, 1); t += 32
cc(GTR, t, 7, 62); cc(GTR, t, 10, 24)
line(BASS, t, "E2:.25 E2:.25 E3:.25 D3:.25 -:.25 E3:.25 G3:.25 E3:.25 A2:.25 A#2:.25 B2:.25 D3:.25 E3:.5 -:.5"
     "  E2:.25 E2:.25 E3:.25 -:.25 D3:.25 E3:.25 -:.25 G3:.25 A3:.25 G3:.25 E3:.25 D3:.25 B2:.5 D3:.5"
     "  E2:.25 E2:.25 E3:.25 D3:.25 -:.25 E3:.25 G3:.25 E3:.25 B3:.25 A3:.25 G3:.25 E3:.25 D3:.25 B2:.25 A2:.25 G2:.25", 112, gate=.8)
line(BASS, t + 12, "E2:.5 -:.5 G2:.5 -:.5 B2:.5 -:.5 D3:.25 E3:.25 G3:.25 G#3:.25", 116, gate=.8)
drum(t, 3, {"k": "x--x--x---x--x--", "s": "----X--.-.--X--.", "p": "----x-------x---", "c": "x.x.x.x.x.x.x.x.", "w": "--x---x---x-x---"})
for i in range(4): note(9, t + 12 + i, .3, 36, 112); [note(BRS, t + 12 + i, .3, x, 104) for x in shell("Em9", 60)]
fill(t + 12, 1); t += 16

rise(t); t += 16
compose.key = 1
refrain(t, True); fill(t + 60, 0); t += 64

# coda
note(9, t, .5, 49, 116)
CODA = bars("CM9 D9 CM9 D9sus")
groove(CODA, t, 106); stab(CODA, t, ((0, .3), (.75, .3), (3.5, .4))); spad(STR, CODA, t, 55, 80)
sing(SAX, t, ["B5:1.5 G5:.5 E5:.5 G5:.5 B5:1  A5:.75 B5:.75 A5:.5 F#5:1 A5:1", "B5:1.5 G5:.5 E5:.5 G5:.5 E6:1  E6:1 D6:.5 C6:.5 A5:1 D6:1"], vel=112)
melody(CHIP, t, ["B5:1.5 G5:.5 E5:.5 G5:.5 B5:1  A5:.75 B5:.75 A5:.5 F#5:1 A5:1", "B5:1.5 G5:.5 E5:.5 G5:.5 E6:1  E6:1 D6:.5 C6:.5 A5:1 D6:1"], vel=90, gate=.7)
fill(t + 12, 0); t += 16
note(9, t, .5, 49, 120); note(9, t, .5, 57, 116); note(9, t, .5, 36, 120)
note(BASS, t, 6, 31, 110); note(SAX, t, 6, 83, 104); ramp(SAX, t + 1, t + 5, 1, 0, 55, 8)
for x in shell("GM9", 60): note(BRS, t, .4, x, 112); note(STR, t, 7, x, 84); note(EP, t, 7, x, 88)
for c in (SAX, STR): ramp(c, t + 2.5, t + 7, 11, 127, 0)
for i, n in enumerate((79, 83, 86, 90, 91, 95)): note(BELL, t + 1 + i / 2, 3, n, 80)
t += 9

if __name__ == "__main__":
    save("seaside.mid", BPM, t)
