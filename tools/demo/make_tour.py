"""Composes the second song (data/tour.mid): "PICO WORLD TOUR", which uses everything the synth can do.

Sixteen stops, one per GM family, eight bars each. In every bar the lead is the next of the 128 GM tones and the answer is played by the
ring modulated tone with the same number (bank 96); the GS variations of the family accompany. Each stop has its own drum kit and shows its own
controllers. A tutti with 256 voices closes the trip.   check_tour.py proves that nothing was left out.
"""
import compose
from compose import *

BPM = 138
ROOTS = {"C": 0, "C#": 1, "Db": 1, "D": 2, "Eb": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "Ab": 8, "A": 9, "Bb": 10, "B": 11}
for r, n in ROOTS.items():
    for q, iv in {"": "047", "m": "037", "7": "047a", "M7": "047b", "m7": "037a", "o": "036", "sus": "057"}.items():
        CH.setdefault(r + q, (n, iv))
VARIATIONS = {0: [(8, 0), (8, 4), (16, 4), (8, 5), (8, 6), (24, 6)], 1: [(8, 14), (9, 14)], 2: [(8, 16), (16, 16), (8, 17), (8, 19), (16, 19), (8, 21)],
              3: [(8, 24), (16, 24), (8, 25), (16, 25), (8, 26), (8, 27), (8, 28), (16, 28), (8, 30), (8, 31)], 4: [(1, 38), (8, 38), (9, 38), (8, 39), (16, 39)],
              5: [(8, 40)], 6: [(8, 48), (8, 50)], 7: [(8, 61), (8, 62), (8, 63)], 10: [(b, 80) for b in (1, 2, 3, 4, 5, 6, 8)] + [(1, 81), (8, 81)],
              12: [(8, 98), (8, 102)], 13: [(8, 107)], 14: [(8, 115), (8, 116), (8, 118)],
              15: [(1, 122), (2, 122), (3, 122), (5, 122), (1, 124), (1, 125), (5, 125), (1, 127), (2, 127), (3, 127)]}
KITS = {8: [36, 38, 41, 43, 45, 47, 48, 50], 16: [36, 38, 40], 24: [35, 36, 38, *range(40, 51)], 25: [35, 36, 37, 38, *range(40, 51), 56, 62, 63, 64, 75],
        32: [36, 38], 40: [36, 38, 39, 40], 48: [36, 38, 59], 56: [39, 40, 47, 58, 68, 69, 70, 71, 79, 80, 81]}


def part(c): return 0x10 | (0 if c == 9 else c + 1 if c < 9 else c)          # GS block number of a part
def gs(t, c, lo, *v): sysex(t, 0x40, part(c), lo, *v)
def fx(t, lo, v): sysex(t, 0x40, 1, lo, v)
def raw(t, *b): tracks[0].append((round(t * DIV), bytes([0xF0, *b, 0xF7])))
def nrp(c, t, msb, lsb, v): cc(c, t, 99, msb); cc(c, t, 98, lsb); cc(c, t, 6, v)


def rpn(c, t, lsb, v, fine=None):
    cc(c, t, 101, 0); cc(c, t, 100, lsb); cc(c, t, 6, v)
    if fine is not None: cc(c, t, 38, fine)
    cc(c, t, 101, 127); cc(c, t, 100, 127)


def dr(t, nbars, rows, c=9, skip=0):
    """rows: {key: 16-step pattern}"""
    for k, pat in rows.items():
        for i in range((nbars - skip) * 16):
            s = pat[i % len(pat)]
            if s != "-": note(c, t + i / 4, .2, k, {"X": 120, "x": 98, ".": 58}[s], True)


def keys(t, ks, step=.25, vel=96, c=9):
    """a run through a list of drum sounds"""
    for i, k in enumerate(ks): note(c, t + i * step, .2, k, vel + (12 if i % 4 == 0 else 0), True)


def kit(t, n, vol=96, rev=30): ev(9, t - .06, 0xC0, n); cc(9, t - .06, 7, vol); cc(9, t - .06, 91, rev)


def leads(fam, t, mel, vol=100, vel=104, rev=45, cho=0, dly=20, gate=.92, harmony=None):
    """one bar per tone; two parts take turns so that the tails ring out"""
    for i, m in enumerate(mel):
        c = i % 2
        prog(c, t + i * 4 - .06, fam * 8 + i, 0, vol, 52 if c == 0 else 76, rev, cho, dly)
        line(c, t + i * 4, m, vel, gate=gate)
        if harmony: pad(c, harmony[i:i + 1], t + i * 4, 52, 78)


def answers(fam, prg, t, low=66, order=(0, 1, 2, 3, 2, 1), step=.25, vol=100, vel=98, gate=.7):
    """the ring modulated tones"""
    for i in range(8):
        c = 2 + i % 2
        prog(c, t + i * 4 - .06, fam * 8 + i, 96, vol, 24 if c == 2 else 104, 30, 0, 25)
        arp(c, prg[i:i + 1], t + i * 4, low, order, step, vel, gate)


def comp(fam, prg, t, rhythm, low=55, vol=80, vel=88, default=(0, 0)):
    """chords by the family's GS variations; rhythm: 16 steps, x short, X long"""
    vs = VARIATIONS.get(fam) or [default]
    for k in range(16):
        v = vs[k * len(vs) // 16]
        c = 4 + vs.index(v) % 2
        if k == 0 or vs[(k - 1) * len(vs) // 16] != v: prog(c, t + k * 2 - .06, v[1], v[0], vol, 40 if c == 4 else 88, 35, 10)
        ch = prg[k // 2][(k % 2) * len(prg[k // 2]) // 2]
        for i in range(8):
            s = rhythm[(k * 8 + i) % len(rhythm)]
            if s != "-":
                for x in voicing(ch, low): note(c, t + k * 2 + i / 4, .22 if s == "x" else .7, x, vel)


def bed(prg, t, p, bank=0, vol=68, low=55, vel=80):
    prog(6, t - .06, p, bank, vol, 64, 60, 30)
    pad(6, prg, t, low, vel)


def low(prg, t, p, pat, bank=0, vol=98):
    prog(8, t - .06, p, bank, vol, 64, 8)
    bass(8, prg, t, pat)


def quiet(t):
    """clear all parts between two stops"""
    for c in range(16):
        if c != 9: cc(c, t - .12, 123, 0)


marks = []
def stop(name, t, bpm, swing=False):
    marks.append((name, t))
    tempo(t - .1 if t > 1 else 0, bpm)
    compose.swing = swing


# ------------------------------------------------------------------ departure: every kind of reset, then the GS set-up
raw(0, 0x7E, 0x7F, 0x09, 0x01)                                      # GM on
raw(.05, 0x7E, 0x7F, 0x09, 0x02)                                    # GM off
raw(.1, 0x7E, 0x7F, 0x09, 0x03)                                     # GM2 on
cc(10, .12, 0, 120); ev(10, .12, 0xC0, 0); cc(10, .13, 0, 121); ev(10, .13, 0xC0, 0)     # GM2 rhythm / melody bank
raw(.15, 0x43, 0x10, 0x4C, 0, 0, 0x7E, 0)                           # XG on
cc(10, .17, 0, 127); ev(10, .17, 0xC0, 0); cc(10, .18, 0, 0); ev(10, .18, 0xC0, 0)       # XG rhythm / melody bank
sysex(.25, 0x40, 0, 0x7F, 0)                                        # GS on
sysex(.4, 0x40, 0, 0, 0, 4, 0, 0)                                   # master tune, volume, key shift
sysex(.4, 0x40, 0, 4, 127); sysex(.4, 0x40, 0, 5, 64)
raw(.45, 0x7F, 0x7F, 4, 3, 0, 0x40); raw(.45, 0x7F, 0x7F, 4, 4, 0, 0x40); raw(.45, 0x7F, 0x7F, 4, 1, 0x7F, 0x7F)
raw(.45, 0x43, 0x10, 0x4C, 0, 0, 4, 127); raw(.45, 0x43, 0x10, 0x4C, 0, 0, 6, 64)
raw(.46, 0x43, 0x10, 0x4C, 2, 1, 0, 1, 1)                           # XG hall 2

t = 1.0
stop("intro", t, 126)
THEME_PRG = bars("C G Am F C G F,G C")
THEME = ["G4:.5 C5:.5 E5:.5 G5:1 E5:.5 D5:.5 C5:.5", "D5:1 B4:.5 G4:.5 B4:.5 D5:1 -:.5", "C5:.5 E5:.5 A5:.5 B5:1 A5:.5 G5:.5 E5:.5", "F5:1 C5:.5 A4:.5 C5:1.5 -:.5",
         "G4:.5 C5:.5 E5:.5 G5:1 C6:.5 B5:.5 G5:.5", "A5:.5 B5:.5 G5:.5 D5:1 B4:.5 C5:.5 D5:.5", "C5:.5 F5:.5 A5:1 B5:.5 A5:.5 G5:.5 D5:.5", "C5:2.5 -:.5 E5:.5 F5:.5"]
# part set-up over XG messages: a filter sweep on the lonely chip lead
for lo, v in ((1, 96), (2, 0), (3, 80), (5, 1), (7, 0), (8, 64), (0x0B, 100), (0x0E, 64), (0x12, 0), (0x13, 60)): raw(t - .4, 0x43, 0x10, 0x4C, 8, 0, lo, v)
cc(0, t - .3, 94, 60)
for i in range(4): line(0, t + i * 4, THEME[i], 100)
ramp(0, t, t + 15, 74, 30, 90, 60)
kit(t, 0, 90)
bed(bars("C G Am F"), t, 89, vol=60)
keys(t + 14, [31, 31, 31, 31, 37, 38, 40, 38], .25, 80)
t += 16

# ------------------------------------------------------------------ 1 piano: pedals
stop("piano", t, 132)
fx(t - .1, 0x30, 0)                                                 # room 1
kit(t, 0)
leads(0, t, THEME)
answers(0, THEME_PRG, t, 60)
comp(0, THEME_PRG, t, "--x---x---x--xx-")
low(THEME_PRG, t, 32, "r---r-f---r-o--l")
dr(t, 8, {36: "x-----x-x-------", 38: "----x-------x---", 42: "x.x.x.x.x.x.x.x.", 51: "----------------"}, skip=0)
prog(11, t - .06, 0, 0, 80, 64, 50)
for i, (b, d, ch) in enumerate(each(THEME_PRG, t)):                 # left hand: hold, sostenuto and soft pedal in turn
    v = voicing(ch, 48)
    ped = (64, 66, 67)[i % 3]
    if ped != 66: cc(11, b, ped, 127)
    for j in range(int(d * 2)): note(11, b + j / 2, .3, v[j % 3] - (12 if j == 0 else 0), 84)
    if ped == 66: cc(11, b + .2, 66, 127); cc(11, b + 1.2, 64, 127); cc(11, b + 1.4, 66, 0)
    cc(11, b + d - .1, ped, 0); cc(11, b + d - .05, 64, 0)
t += 32

# ------------------------------------------------------------------ 2 chromatic percussion
stop("bells", t, 144); quiet(t)
P = bars("F C Dm Bb F C Bb,C F")
fx(t - .1, 0x30, 6)                                                 # delay as "reverb"
fx(t - .08, 0x34, 50)
kit(t, 48, 92)
leads(1, t, ["C6:.5 A5:.5 F5:.5 A5:.5 C6:.5 D6:.5 C6:1", "G5:.5 E5:.5 C5:.5 E5:.5 G5:.5 Bb5:.5 G5:1", "F5:.5 A5:.5 D6:.5 A5:.5 F5:.5 E5:.5 D5:1", "D5:.5 F5:.5 Bb5:.5 F5:.5 D6:1 C6:.5 Bb5:.5",
             "A5:.5 C6:.5 F6:.5 C6:.5 A5:.5 G5:.5 F5:1", "E5:.5 G5:.5 C6:.5 G5:.5 E6:1 D6:.5 C6:.5", "Bb5:.5 D6:.5 F6:.5 D6:.5 E6:.5 C6:.5 Bb5:.5 G5:.5", "F5:1 A5:.5 C6:.5 F6:1.5 -:.5"], rev=60)
answers(1, P, t, 65, (0, 2, 1, 2), .5)
comp(1, P, t, "X-------", 60, 74)
bed(P, t, 48)
low(P, t, 43, "r-------f-------")
dr(t, 8, {36: "x---------x-----", 81: "x---x---x---x---", 75: "--x---x---x---x-", 59: "x---------------" + "-" * 48}, skip=1)
dr(t + 28, 1, {38: "x..x..x.x.x.xxxx", 41: "x-----------x---", 43: "----x-----------", 48: "--------x-------"})
for c in (0, 1): nrp(c, t + 8, 1, 0x66, 84); nrp(c, t + 31, 1, 0x66, 64)     # longer release
t += 32

# ------------------------------------------------------------------ 3 organ: rotary speed by wheel and pressure
stop("organ", t, 128); quiet(t)
P = bars("G C G D G C Am7,D G")
fx(t - .1, 0x30, 1); fx(t - .1, 0x38, 0)
kit(t, 8, 100)
leads(2, t, ["D5:.75 E5:.75 G5:.5 B5:1 A5:.5 G5:.5", "E5:.75 G5:.75 C6:.5 B5:.5 A5:.5 G5:1", "B4:.5 D5:.5 G5:1 B5:.5 A5:.5 G5:.5 E5:.5", "F#5:1.5 E5:.5 D5:1 A4:.5 C5:.5",
             "B4:.75 D5:.75 G5:.5 B5:.75 A5:.75 G5:.5", "C6:.75 B5:.75 A5:.5 G5:.5 E5:.5 G5:1", "A5:.5 G5:.5 E5:.5 C5:.5 F#5:.5 G5:.5 A5:.5 C6:.5", "B5:1 G5:.5 D5:.5 G5:1 -:1"], cho=40)
answers(2, P, t, 59)
comp(2, P, t, "X--X--x-", 55, 76)
low(P, t, 33, "r--r--o-r-f-r-l-")
dr(t, 8, {36: "x-----x-x-x-----", 38: "----X-------X---", 42: "x-x-x-x-x-x-x-x-", 54: "----x-------x---"}, skip=1)
keys(t + 28, KITS[8] * 2)
rpn(0, t, 5, 1, 0); sysex(t, 0x40, 0x20 | part(1) & 15, 0x04, 20)      # wheel depth: by RPN 5 and by SysEx
sysex(t, 0x40, 0x20 | part(4) & 15, 0x24, 30)                      # channel pressure -> vibrato
for b in range(0, 32, 4):
    ramp((b // 4) % 2, t + b + 2, t + b + 3.5, 1, 0, 100, 8)
    for i in range(8):
        if b % 8: ev(4, t + b + i / 2, 0xD0, i * 16)                # channel pressure: the whole chord
        else: ev(4, t + b + i / 2, 0xA0, voicing(P[b // 4][0], 55)[-1], i * 16)     # key pressure: its top note only
for k in range(55, 68): ev(4, t + 31.8, 0xA0, k, 0)
ev(4, t + 32 - .2, 0xD0, 0); sysex(t + 31.8, 0x40, 0x20 | part(4) & 15, 0x24, 0); rpn(0, t + 31.8, 5, 0, 64)
t += 32

# ------------------------------------------------------------------ 4 guitar: overdrive, wide bends
stop("guitar", t, 150); quiet(t)
P = bars("Em C G D Em C D B7")
fx(t - .1, 0x30, 2); fx(t - .1, 0x50, 0)
kit(t, 16, 95)
leads(3, t, ["E5:.5 G5:.5 A5:.5 B5:1 A5:.5 G5:.5 E5:.5", "G5:1 E5:.5 C5:.5 D5:.5 E5:1 -:.5", "D5:.5 G5:.5 B5:.5 D6:1 B5:.5 A5:.5 G5:.5", "A5:1.5 F#5:.5 D5:1 F#5:.5 A5:.5",
             "B5:.75 A5:.75 G5:.5 E5:.5 G5:.5 A5:.5 B5:.5", "C6:1 B5:.5 G5:.5 E5:1 G5:1", "A5:.25 B5:.25 A5:.25 F#5:.25 D5:.5 F#5:.5 A5:.5 D6:.5 C6:.5 A5:.5", "B5:1.5 A5:.5 F#5:.5 D#5:.5 B4:1"], dly=45)
answers(3, P, t, 64)
comp(3, P, t, "x-xx-xx-", 52, 78)
low(P, t, 34, "r-r-r-r-r-r-r-ol")
dr(t, 8, {36: "x--x--x-x-x-----", 40: "----X-------X---", 46: "x---x---x---x---", 42: "--x---x---x---x-"}, skip=1)
keys(t + 28, [36, 38, 40, 40] * 4)
note(9, t, .5, 49, 116, True); note(9, t + 16, .5, 57, 112, True)
cc(1, t + 11, 101, 0); cc(1, t + 11, 100, 0); cc(1, t + 11, 6, 11); cc(1, t + 11.1, 96, 0)      # range 11, then one step up
cc(1, t + 27, 101, 0); cc(1, t + 27, 100, 0); cc(1, t + 27, 6, 13); cc(1, t + 27.1, 97, 0)      # range 13, then one step down
for i in range(13): bend(1, t + 12 + 0.02 + i * .04, -12 + i, 12); bend(1, t + 31 + i * .06, -i, 12)
rpn(1, t + 19, 0, 2); rpn(1, t + 32.2, 0, 2); bend(1, t + 32.2, 0)
t += 32

# ------------------------------------------------------------------ 5 bass: mono, portamento
stop("bass", t, 112); quiet(t)
P = bars("Am7 Am7 D7 D7 F E7 Am7 E7")
fx(t - .1, 0x30, 3); fx(t - .1, 0x38, 5)                            # hall 1, flanger
kit(t, 8, 104)
A = "A1:.5 A2:.25 A1:.25 -:.25 G1:.25 A1:.5 C2:.5 D2:.25 E2:.25 G2:.5 E2:.5"
leads(4, t, [A, "A1:.75 E2:.25 G2:.5 A2:.5 -:.25 C2:.25 C#2:.25 D2:.25 E2:.5 G1:.5", "D2:.5 D3:.25 D2:.25 -:.25 C2:.25 D2:.5 F#2:.5 A2:.25 C3:.25 A2:.5 F#2:.5",
             "D2:.75 A2:.25 C3:.5 D3:.5 -:.25 F2:.25 F#2:.25 G2:.25 A2:.5 C2:.5", "F1:.5 F2:.25 F1:.25 A1:.5 C2:.5 F2:.25 E2:.25 C2:.5 A1:.5 G1:.5",
             "E1:.5 E2:.25 E1:.25 G#1:.5 B1:.5 D2:.25 E2:.25 D2:.5 B1:.5 G#1:.5", A, "E2:.5 D2:.5 B1:.5 G#1:.5 E1:1.5 -:.5"], vol=110, rev=12, dly=0, vel=110)
answers(4, P, t, 60, (0, 2, 3, 1))
for k, v in enumerate(VARIATIONS[4]):                               # the synth basses answer an octave up, gliding, mono
    c = 4 + k % 2; b = t + (0, 8, 12, 20, 24)[k]
    prog(c, b - .06, v[1], v[0], 88, 44 + 40 * (k % 2), 20, 0, 30)
    cc(c, b, 5, 50); cc(c, b, 65, 127); cc(c, b, 126, 1)
    line(c, b + 2, "A3:.5 C4:.5 E4:.5 G3:.5" if k in (0, 4) else "D4:.5 A3:.5 C4:.5 F#3:.5" if k < 3 else "E4:.5 B3:.5 D4:.5 G#3:.5", 96, gate=1.05)
    cc(c, b + 4.5, 65, 0); cc(c, b + 4.5, 127, 0)
cc(1, t + 28, 84, 52)                                               # one single glide by portamento control
prog(7, t - .06, 7, 0, 76, 90, 25, 25)
for b, d, ch in each(P, t):
    for o in (.5, 1.25, 1.75, 2.5, 3.25): 
        for x in voicing(ch, 57): note(7, b + o, .18, x, 92)
dr(t, 8, {36: "x--x--x---x--x--", 38: "----X--.-.--X--.", 42: "x.xxx.x.x.xxx.x.", 46: "--------------x-"}, skip=1)
fill(t + 28, 1)
t += 32

# ------------------------------------------------------------------ 6 strings: expression, slow attack
stop("strings", t, 104); quiet(t)
P = bars("Dm Bb F C Dm Gm A A")
fx(t - .1, 0x30, 4); fx(t - .1, 0x38, 2)                            # hall 2
kit(t, 48, 88, 60)
leads(5, t, ["A5:1.5 G5:.5 F5:1 D5:1", "D5:1 F5:1 Bb4:1.5 C5:.5", "A3:1.5 G3:.5 F3:1 C4:1", "C3:1 E3:1 G2:1 C3:1", "D5:1 F5:1 A5:2", "G4:.5 Bb4:.5 D5:.5 G5:.5 Bb5:.5 G5:.5 D5:.5 Bb4:.5",
             " ".join(f"{n}:.25" for n in "A3 C#4 E4 A4 C#5 E5 A5 C#6 E6 C#6 A5 E5 C#5 A4 E4 C#4".split()), "A2:.5 A2:.25 A2:.25 A2:.5 E2:.5 " + " ".join(["A2:.25"] * 8)], rev=70, gate=1)
answers(5, P, t, 62, (0, 1, 2, 1), .5, 100)
bed(P, t, 48, vol=70)
prog(4, t - .06, 40, 8, 84, 40, 60)
line(4, t, "F4:2 D4:2 F4:2 D4:2 C4:2 F4:2 E4:2 G4:2 F4:2 D4:2 D4:2 G4:2 E4:2 C#4:2 E4:4", 84, gate=1)
cc(4, t, 73, 84); cc(4, t, 72, 80); cc(4, t, 75, 70)
low(P, t, 43, "r-------f-------")
for b in range(0, 32, 8): ramp(6, t + b, t + b + 4, 11, 60, 127, 12); ramp(6, t + b + 4, t + b + 8, 11, 127, 70, 12)
dr(t, 8, {36: "x---------------", 59: "-" * 48 + "x---------------", 57: "x" + "-" * 127}, skip=1)
dr(t + 28, 1, {38: "........xxxxxxxx"})
keys(t + 28.5, range(41, 54), .25, 90)                              # the kit's timpani, chromatically
cc(4, t + 32, 73, 64); cc(4, t + 32, 72, 64); cc(4, t + 32, 75, 64)
t += 32

# ------------------------------------------------------------------ 7 ensemble: pure thirds by scale tuning, equalizer
stop("choir", t, 104); quiet(t)
P = bars("D A Bm G D A G,A D")
fx(t - .1, 0x30, 4)
for c in (0, 1): gs(t - .1, c, 0x40, 64, 66, 64, 64, 64, 64, 58, 64, 64, 64, 64, 60)      # C# F# B of D major nearly just
raw(t - .1, 0x7F, 0x7F, 8, 8, 0, 0, 0x70, 64, 66, 64, 64, 64, 64, 58, 64, 64, 64, 64, 60)              # the accompaniment by the universal message
sysex(t - .1, 0x40, 2, 0, 1); sysex(t - .1, 0x40, 2, 1, 67); sysex(t - .1, 0x40, 2, 2, 1); sysex(t - .1, 0x40, 2, 3, 68)      # EQ: +3 / +4 dB
leads(6, t, ["F#5:2 A5:2", "E5:2 C#5:2", "D5:2 F#5:2", "B5:2 G5:2", "A5:1.5 B5:.5 A5:1 F#5:1", "E5:1.5 F#5:.5 E5:1 A5:1", "G5:1 B5:1 A5:1 C#6:1", "D5:.5 -:.5 D5:.5 D5:.5 -:1 D5:1"], rev=80, gate=1,
      vol=92, harmony=P[:7])
answers(6, P, t, 66, (0, 1, 2, 3, 4, 3, 2, 1), .25, 100)
prog(4, t - .06, 48, 8, 70, 30, 70); prog(5, t + 16 - .06, 50, 8, 70, 98, 70)
pad(4, P[:4], t, 57, 84); pad(5, P[4:7], t + 16, 57, 84)
low(P, t, 43, "r-------r---f---")
kit(t, 48, 92, 60)
dr(t, 8, {36: "x-------x-------", 59: "x" + "-" * 63, 38: "--------------..", 41: "-" * 48 + "x-x-x-x-xxxxxxxx"})
for c in (0, 1): gs(t + 32.2, c, 0x40, *[64] * 12)
raw(t + 32.2, 0x7F, 0x7F, 8, 8, 3, 0x7F, 0x7F, *[64] * 12)
sysex(t + 32, 0x40, 2, 0, 0); sysex(t + 32, 0x40, 2, 1, 64); sysex(t + 32, 0x40, 2, 3, 64)
t += 32

# ------------------------------------------------------------------ 8 brass: swing, velocity curve, key shift
stop("brass", t, 168, True); quiet(t)
P = bars("Bb Gm7 Cm7 F7 Bb Gm7 Cm7,F7 Bb")
fx(t - .1, 0x30, 1); fx(t - .1, 0x33, 50)
kit(t, 32, 104)
leads(7, t, ["F5:.5 Bb5:1 G5:.5 F5:.5 D5:.5 F5:1", "D4:.5 F4:.5 G4:1 Bb4:.5 G4:.5 F4:.5 D4:.5", "C3:1 Eb3:.5 G3:.5 Bb3:.5 G3:.5 Eb3:1", "A5:.5 C6:.5 Eb6:1 C6:.5 A5:.5 F5:1",
             "D5:1 F5:1 Bb4:2", "G5:.5 F5:.5 D5:.5 F5:1 D5:.5 Bb4:1", "Eb5:.5 G5:.5 Bb5:.5 G5:.5 A5:.5 C6:.5 Eb6:.5 C6:.5", "Bb5:1.5 F5:.5 Bb5:.5 -:1.5"], vol=106, vel=112)
answers(7, P, t, 65, (0, 1, 2, 3), .5, 100)
comp(7, P, t, "--X-----x---x---", 58, 82, 100)
gs(t - .05, 5, 0x1A, 72); gs(t - .05, 5, 0x1B, 60); gs(t + 31.9, 5, 0x1A, 64); gs(t + 31.9, 5, 0x1B, 64)       # velocity depth / offset
low(P, t, 32, "r---f---o---f---")
prog(7, t - .06, 0, 0, 70, 90, 30)
gs(t - .05, 7, 0x16, 76); gs(t + 31.9, 7, 0x16, 64)                 # written an octave lower, shifted up
for b, d, ch in each(P, t):
    for o in (1, 2.5):
        if o < d:
            for x in voicing(ch, 48): note(7, b + o, .3, x, 88)
dr(t, 8, {51: "x---x-x-x---x-x-", 44: "----x-------x---", 36: "x.......x.......".replace(".", "-"), 38: "------.-------.-"}, skip=1)
keys(t + 28, [38, 36, 38, 38, 36, 38, 36, 38], .5, 92)
t += 32

# ------------------------------------------------------------------ 9 reeds: vibrato controls, brushes, soft filter
stop("reeds", t, 116, True); quiet(t)
P = bars("Cm7 F7 BbM7 EbM7 Ao D7 Gm Gm7")
fx(t - .1, 0x30, 5); fx(t - .1, 0x38, 1)                            # plate
kit(t, 40, 104)
leads(8, t, ["Eb5:.5 D5:.5 Eb5:.5 G5:1 Bb5:.5 G5:1", "A5:1.5 G5:.5 F5:.5 Eb5:.5 C5:1", "D4:.5 F4:.5 A4:.5 D5:1 C5:.5 Bb4:1", "G3:1 Bb3:.5 D4:.5 Eb4:1 D4:1", "C5:.5 Eb5:.5 A5:1.5 G5:.5 Eb5:1",
             "D5:.5 F#5:.5 A5:.5 C5:1 Bb4:.5 A4:1", "Bb3:.5 A3:.5 G3:.5 D3:1 G3:.5 Bb3:1", "D5:.5 G5:.5 Bb5:.5 D6:1.5 -:1"], rev=60)
for c in (0, 1): cc(c, t, 76, 70); cc(c, t, 77, 76); cc(c, t, 78, 70)
for c in (0, 1): cc(c, t + 32, 76, 64); cc(c, t + 32, 77, 64); cc(c, t + 32, 78, 64)
answers(8, P, t, 60, (0, 1, 2, 3), .5, 100)
prog(7, t - .06, 4, 0, 76, 84, 45, 30)
for b, d, ch in each(P, t):
    for o, l in ((0, 1.2), (1.5, .4), (2.5, 1)):
        for x in voicing(ch, 55): note(7, b + o, l, x, 76)
low(P, t, 32, "r-------f-----l-")
dr(t, 8, {40: "x---x---x---x---", 39: "----x-------x---", 38: "--.-----.-------", 36: "x-------x-------", 51: "x---x-x-x---x-x-"})
t += 32

# ------------------------------------------------------------------ 10 pipes: polyphonic lines, key ranges, both hands on one channel
stop("pipes", t, 132); quiet(t)
P = bars("Am F G Em Am F G A")
fx(t - .1, 0x30, 3); fx(t - .1, 0x37, 40)
kit(t, 8, 92)
leads(9, t, ["A5:.25 B5:.25 C6:.5 E6:.5 D6:.5 C6:.5 B5:.5 A5:1", "C6:.5 A5:.5 F5:.5 A5:.5 C6:1 A5:1", "B5:.5 D6:.5 G5:1 A5:.5 B5:.5 D5:1", "E5:.5 G5:.5 B5:1.5 A5:.5 G5:1", "E5:1 A5:1 C6:1 B5:.5 A5:.5",
             "C6:1.5 A5:.5 F5:2", "G5:.5 A5:.5 B5:.5 D6:1 B5:.5 G5:1", "A5:3 -:1"], rev=60, dly=40)
answers(9, P, t, 64)
prog(7, t - .06, 24, 0, 78, 40, 35); prog(13, t - .06, 46, 0, 74, 96, 50)
gs(t - .05, 13, 0x02, 7)                                            # part 14 listens to part 8's channel and takes the upper half
gs(t - .05, 7, 0x1E, 66); gs(t - .05, 13, 0x1D, 67)
arp(7, P, t, 52, (0, 2, 4, 6, 5, 6, 4, 2), .25, 86)
gs(t + 32, 13, 0x02, 13); gs(t + 32, 7, 0x1E, 127); gs(t + 32, 13, 0x1D, 0)
bed(P, t, 52, 7, vol=56)                                           # no such variation: falls back to the capital tone
low(P, t, 32, "r---f---o---f---")
dr(t, 8, {36: "x-----x---x-----", 41: "----x-----------", 60: "--x---x---x---x-", 61: "x--x--x-x--x--x-", 70: "x.x.x.x.x.x.x.x.", 54: "----x-------x---"}, skip=1)
fill(t + 28, 1)
t += 32

# ------------------------------------------------------------------ 11 synth lead: chip battle, resonance, tuning RPN, NES drums
stop("chip", t, 168); quiet(t)
P = bars("F#m D A E F#m D E E")
fx(t - .1, 0x30, 1); fx(t - .1, 0x50, 5); fx(t - .1, 0x38, 2)
kit(t, 24, 97)
leads(10, t, ["C#5:.5 F#5:.5 A5:.5 C#6:1 B5:.5 A5:.5 G#5:.5", "A5:.75 F#5:.75 D5:.5 F#5:1 A5:1", "E5:.5 A5:.5 C#6:.5 E6:1 C#6:.5 B5:.5 A5:.5", "B5:.75 G#5:.75 E5:.5 G#5:1 B5:1",
              "C#6:.25 B5:.25 A5:.25 F#5:.25 C#6:.25 B5:.25 A5:.25 F#5:.25 C#6:.5 A5:.5 F#5:1", "D6:.25 A5:.25 F#5:.25 D5:.25 D6:.25 A5:.25 F#5:.25 D5:.25 F#5:.5 A5:.5 D6:1", "E6:.75 D6:.75 B5:.5 G#5:1 B5:1",
              "E3:.5 E4:.5 G#3:.5 G#4:.5 B3:.5 B4:.5 D4:.5 E4:.5"], dly=50)
answers(10, P, t, 66, (0, 1, 2), 1 / 6)
comp(10, P, t, "x-x-x-xx", 57, 74)
rpn(4, t, 1, 0x40, 0x7F); rpn(5, t, 1, 0x3F, 0x20); rpn(4, t + 32, 1, 0x40, 0); rpn(5, t + 32, 1, 0x40, 0)     # fine tuning
rpn(7, t, 2, 76); rpn(7, t + 32, 2, 64)                             # coarse tuning
for lo, v in ((0x13, 0), (0x19, 84), (0x1C, 64), (0x21, 30), (0x22, 50), (0x2C, 50), (0x30, 70), (0x31, 74), (0x32, 54), (0x33, 88), (0x34, 68), (0x35, 60), (0x36, 72), (0x37, 72)): gs(t - .06, 7, lo, v)
gs(t - .05, 7, 0x00, 5, 80)                                         # bank and program in one message
sysex(t - .05, 0x40, 0x20 | part(7) & 15, 0x10, 64 + 7)             # bend range: a fifth
for i in range(9): bend(7, t + 24 + i * .1, -7 + i * 7 / 8, 7)
for lo, v in ((0x13, 1), (0x30, 64), (0x31, 64), (0x32, 64), (0x33, 64), (0x34, 64), (0x35, 64), (0x36, 64), (0x37, 64)): gs(t + 32, 7, lo, v)
sysex(t + 32, 0x40, 0x20 | part(7) & 15, 0x10, 66)
line(7, t, "F#4:4 D4:4 A4:4 E4:4 F#4:4 D4:4 E4:4 E4:4", 84)
low(P, t, 39, "r-rrr-orr-rro-rl")
for b in range(0, 32, 8): ramp(8, t + b, t + b + 7.5, 74, 40, 90, 30)
cc(8, t, 71, 100); cc(8, t + 32, 71, 64); cc(8, t + 32, 74, 64)
dr(t, 8, {36: "x---x---x---x---", 38: "----X-------X---", 42: "x.x.x.x.x.x.x.x.", 46: "--x---x---x---x-", 35: "--------------x-"}, skip=1)
keys(t + 28, KITS[24] + [40, 40])
t += 32

# ------------------------------------------------------------------ 12 pads: filter sweeps by NRPN, 808
stop("pads", t, 100); quiet(t)
P = bars("DM7 C#m7 Bm7 E7 DM7 C#m7 F#m7 E7")
fx(t - .1, 0x30, 4); fx(t - .1, 0x38, 3); fx(t - .1, 0x3F, 50)
for slot, p, v in ((1, 0, 4), (1, 1, 72), (2, 0, 2), (2, 1, 5), (2, 2, 24), (2, 3, 16), (2, 4, 40)): raw(t - .08, 0x7F, 0x7F, 4, 5, 1, 1, 1, 1, slot, p, v)      # GM2 global reverb / chorus
kit(t, 25, 104)
for i in range(8):
    c = i % 2; b = t + i * 4
    prog(c, b - .06, 88 + i, 0, 100, 40 if c == 0 else 88, 70, 40)
    pad(c, P[i:i + 1], b, 54, 88, 4)
    nrp(c, b - .03, 1, 0x21, 90)
    for j in range(17): nrp(c, b + j / 5, 1, 0x20, 40 + j * 3)
    nrp(c, b + 3.8, 1, 0x20, 64); nrp(c, b + 3.8, 1, 0x21, 64)
answers(11, P, t, 66, (0, 2, 1, 3, 2, 4, 3, 5), .5, 100, gate=.9)
prog(11, t - .06, 11, 0, 84, 64, 60, 20, 60)
for lsb, v in ((8, 58), (9, 76), (10, 70), (0x63, 66), (0x64, 74)): nrp(11, t - .02, 1, lsb, v)
line(11, t, "F#5:1.5 A5:.5 C#6:2 B5:1.5 G#5:.5 E5:2 D5:1 F#5:1 A5:2 G#5:1.5 F#5:.5 E5:2 A5:1.5 C#6:.5 F#6:2 E6:1.5 C#6:.5 G#5:2 A5:1 C#6:1 E6:1 C#6:1 D6:2 B5:2", 92)
for lsb in (8, 9, 10, 0x63, 0x64): nrp(11, t + 32, 1, lsb, 64)
low(P, t, 38, "r-----r-----o---")
dr(t, 8, {36: "x-----x---x-----", 39: "--------x-------", 42: "x-x-x-xxx-x-x-xx", 56: "---.------.-----"}, skip=1)
keys(t + 28, KITS[25][4:])
keys(t + 24, KITS[25][:4], .25, 80)
t += 32

# ------------------------------------------------------------------ 13 synth effects: every delay and chorus type
stop("space", t, 116); quiet(t)
P = bars("Bm7 GM7 D A Bm7 GM7 Em7 F#7")
fx(t - .1, 0x30, 7)                                                 # panning delay
for i in range(10): fx(t + i * 3, 0x50, i)
for i in range(8): fx(t + i * 4 + .5, 0x38, (4, 6, 7, 5, 0, 1, 3, 2)[i])
leads(12, t, ["F#5:1 B5:1 D6:2", "B5:1 D6:.5 F#6:.5 D6:2", "A5:1 F#5:1 D5:2", "E5:1 A5:1 C#6:2", "D6:1 B5:1 F#5:2", "G5:1 B5:1 D6:2", "E5:1 G5:1 B5:1 D6:1", "C#6:1 A#5:1 F#5:2"], vol=124, rev=50, cho=50, dly=80, gate=1)
answers(12, P, t, 59, (0, 2, 3, 1), .5, 100)
comp(12, P, t, "X-----X-", 57, 98, 98)
low(P, t, 38, "r--r--r-r--r--rl")
kit(t, 25, 100)
dr(t, 8, {36: "x---x---x---x---", 38: "------------x---", 46: "--x---x---x---x-", 75: "x--x--x---x-x---", 62: "---x-----x--x---"}, skip=1)
fill(t + 28, 2)
t += 32

# ------------------------------------------------------------------ 14 ethnic: quarter tones, hand drums, a second rhythm part
stop("bazaar", t, 126); quiet(t)
P = bars("D D Eb D Gm Gm Eb D")
fx(t - .1, 0x30, 2); fx(t - .1, 0x38, 2); fx(t - .1, 0x50, 0)
kit(t, 0, 100)
for c in (0, 1): gs(t - .1, c, 0x43, 34); gs(t - .1, c, 0x46, 50); gs(t + 32, c, 0x43, 64); gs(t + 32, c, 0x46, 64)      # lowered second and third
leads(13, t, ["D5:.5 Eb5:.5 F#5:1 G5:.5 F#5:.5 Eb5:.5 D5:.5", "A5:.5 G5:.5 F#5:.5 G5:.5 A5:.5 Bb5:.5 A5:1", "G5:.5 Bb5:.5 G5:.5 Eb5:1 G5:.5 Bb5:1", "A5:.5 F#5:.5 D5:1 F#5:.5 A5:.5 D6:1",
              "Bb5:.5 D6:.5 G5:.5 Bb5:.5 D6:.5 C6:.5 Bb5:1", "D5:1 G5:1 Bb5:1 A5:.5 G5:.5", "G5:.25 A5:.25 Bb5:.5 G5:.5 Eb5:.5 G5:.5 Bb5:.5 G5:1", "F#5:.5 G5:.5 Eb5:.5 F#5:.5 D5:2"], vol=108)
for b in range(0, 32, 4):                                           # grace bends
    for i in range(5): bend((b // 4) % 2, t + b + 2 + i * .06, -1 + i / 4)
answers(13, P, t, 62, (0, 2, 1, 2), .25, 100)
comp(13, P, t, "x--x--x-", 50, 78)
low(P, t, 32, "r--r--r-r-f-r---")
gs(t - .1, 10, 0x15, 2); ev(10, t - .05, 0xC0, 0); cc(10, t - .05, 7, 100); cc(10, t - .05, 91, 40)       # part 11: second drum map
for a, k, v in ((1, 64, 60), (2, 62, 110), (4, 62, 20), (5, 63, 90), (6, 63, 40), (3, 62, 5), (3, 63, 5), (1, 47, 40)): sysex(t - .04, 0x41, 0x10 | a, k, v)
dr(t, 8, {64: "x-----x-x-------", 62: "--x-x-----x-x-x-", 63: "-------.-------x", 47: "x---------------"}, 10)
dr(t, 8, {36: "x-----x-x-------", 54: "x.x.x.x.x.x.x.x.", 60: "----x--x----x-xx", 73: "--------------x-"})
t += 32

# ------------------------------------------------------------------ 15 percussion: the whole standard kit, edited drums
stop("samba", t, 138); quiet(t)
P = bars("C F G C Am Dm G C")
fx(t - .1, 0x30, 1)
gs(t - .1, 10, 0x15, 0)
kit(t, 0, 98)
prog(0, t - .06, 112, 0, 110, 40, 50); prog(1, t + 4 - .06, 113, 0, 110, 88, 40)
line(0, t, "C6:.5 -:.5 C6:.5 E6:.5 -:.5 G6:.5 E6:1", 104)
line(1, t + 4, "F5:.5 C6:.25 C6:.25 -:.25 F5:.25 C6:.5 F5:.5 F5:.25 C6:.25 -:.5 C6:.5", 110)
prog(0, t + 8 - .06, 114, 0, 116, 50, 40); line(0, t + 8, "B5:.5 D6:.5 G5:.5 B5:1 A5:.5 G5:.5 D5:.5", 112)
prog(1, t + 12 - .06, 115, 0, 110, 88, 30); line(1, t + 12, "C6:.75 C6:.75 C6:.5 G5:.5 C6:.5 G5:1", 110)
prog(0, t + 16 - .06, 116, 0, 116, 50, 50); line(0, t + 16, "A2:1 A2:.5 E3:.5 A2:.25 A2:.25 A2:.5 E3:1", 116)
prog(1, t + 20 - .06, 117, 0, 112, 80, 40); line(1, t + 20, "D4:.5 A3:.5 F3:.5 D3:.5 A3:.25 F3:.25 D3:.5 D4:1", 112)
prog(0, t + 24 - .06, 118, 0, 112, 50, 40); line(0, t + 24, "G4:.5 D4:.5 B3:.5 G3:.5 D4:.25 B3:.25 G3:.5 G4:1", 112)
prog(1, t + 28 - .06, 119, 0, 110, 64, 40); note(1, t + 28, 3.9, 60, 116)
answers(14, P, t, 60)
for k, (v, m) in enumerate(zip(VARIATIONS[14], ("C6:.5 -:.25 C6:.25 -:.5 C6:.5 G5:.5 C6:.5 C6:1", "A2:.75 A2:.75 A2:.5 -:1 A2:1", "G4:.5 G4:.5 D4:.5 D4:.5 G3:2"))):
    prog(4, t + (4, 16, 24)[k] - .06, v[1], v[0], 104, 96, 40); line(4, t + (4, 16, 24)[k], m, 108)
prog(7, t - .06, 12, 0, 84, 74, 35)
arp(7, P, t, 60, (0, 2, 1, 3), .25, 84)
low(P, t, 33, "r--rf--fr--rf--l")
dr(t, 8, {36: "x--xx--xx--xx--x", 70: "x.xxx.xxx.xxx.xx"}, skip=1)
keys(t, [k for k in range(27, 88)], .5, 104)                        # all 61 sounds of the standard kit, eighth by eighth
for lsb, msb, v in ((38, 0x18, 70), (38, 0x1A, 110), (38, 0x1C, 30), (38, 0x1D, 100), (38, 0x1E, 60), (42, 0x1C, 0)): nrp(9, t + 16, msb, lsb, v)     # snare up, panned, wet; random hi-hat
for lsb, msb, v in ((38, 0x18, 64), (38, 0x1A, 127), (38, 0x1C, 64), (38, 0x1D, 40), (38, 0x1E, 0), (42, 0x1C, 80)): nrp(9, t + 32, msb, lsb, v)
dr(t + 16, 4, {38: "x..x..x...x.x...", 42: "x-x-x-x-x-x-x-x-"}, skip=1)
t += 32

# ------------------------------------------------------------------ 16 sound effects: night landscape, the SFX kit, custom reverb / chorus / delay
stop("night", t, 104); quiet(t)
P = bars("Am7 FM7 C G Am7 FM7 Dm7 E7")
fx(t - .1, 0x31, 4); fx(t - .1, 0x32, 2); fx(t - .1, 0x33, 80); fx(t - .1, 0x34, 76)
for lo, v in ((0x3A, 70), (0x3B, 20), (0x3C, 60), (0x3D, 4), (0x3E, 30), (0x3F, 20)): fx(t - .1, lo, v)
for lo, v in ((0x52, 0x60), (0x53, 24), (0x54, 16), (0x55, 60), (0x56, 110), (0x57, 110), (0x58, 64), (0x59, 86), (0x5A, 40)): fx(t - .1, lo, v)
kit(t, 56, 96, 50)
for i, (k, d) in enumerate(((60, 1), (60, 3), (60, 6), (72, 2), (76, 2), (60, 4), (60, 4), (60, 1))):
    c = i % 2
    prog(c, t + i * 4 - .06, 120 + i, 0, 118, 34 if c == 0 else 94, 60, 0, 30); note(c, t + i * 4, d, k, 118)
for k, v in enumerate(VARIATIONS[15]):
    c = 4 + k % 2; prog(c, t + 1 + k * 3 - .06, v[1], v[0], 108, 100 - 70 * (k % 2), 60); note(c, t + 1 + k * 3, 2.4, 60, 108)
answers(15, P, t, 62, (0, 1, 2, 3), .5, 100)
bed(P, t, 91, vol=74)
prog(11, t - .06, 79, 0, 78, 64, 80, 0, 60)
line(11, t, "E5:2 G5:1 A5:1 C6:2 A5:2 G5:3 E5:1 D5:4 E5:2 A5:1 C6:1 E6:2 C6:2 A5:2 F5:1 D5:1 E5:2 G#5:2", 90)
low(P, t, 38, "r-----------r---")
keys(t + 2, KITS[56], 2, 100)
sysex(t + 27, 0x40, 0x20 | part(6) & 15, 0x20, 76); sysex(t + 27, 0x40, 0x20 | part(6) & 15, 0x21, 80)      # pressure bends the pad up and opens it
for i in range(17): ev(6, t + 28 + i / 4.5, 0xD0, i * 7)
ev(6, t + 32 - .02, 0xD0, 0); sysex(t + 32 - .01, 0x40, 0x20 | part(6) & 15, 0x20, 64); sysex(t + 32 - .01, 0x40, 0x20 | part(6) & 15, 0x21, 64)
for i in range(16): note(9, t + 28 + i / 4, .2, 38, 50 + i * 4, True)
t += 32

# ------------------------------------------------------------------ homecoming: everybody plays the theme, second half a tone higher (master key shift)
stop("finale", t, 144); quiet(t)
fx(t - .1, 0x30, 4); fx(t - .1, 0x38, 2); fx(t - .1, 0x50, 5); fx(t - .1, 0x52, 0x68)
sysex(t - .1, 0x40, 2, 1, 66); sysex(t - .1, 0x40, 2, 3, 67)
kit(t, 16, 104)
CAST = [(0, 81, 8, 100, 64, 40), (1, 80, 0, 80, 40, 30), (2, 80, 96, 84, 90, 30), (3, 81, 96, 74, 24, 30), (4, 61, 8, 84, 88, 0), (5, 48, 8, 78, 40, 0), (6, 50, 0, 72, 64, 0), (7, 0, 0, 84, 84, 0),
        (8, 38, 1, 100, 64, 0), (10, 30, 0, 66, 30, 0), (11, 73, 0, 86, 74, 20), (12, 48, 0, 88, 64, 0), (13, 14, 8, 84, 64, 0), (14, 52, 0, 80, 64, 0), (15, 98, 0, 76, 104, 40)]
for c, p, b, v, pn, dl in CAST: prog(c, t - .06, p, b, v, pn, 45, 20 if c in (5, 6) else 0, dl)
FIN = THEME[:7] + ["C5:2 E5:.5 F5:.5 G5:.5 B5:.5"]
CNT = "E4:2 G4:2 D4:2 G4:2 C5:2 E5:2 A4:2 C5:2 E5:2 G4:2 B4:2 D5:2 A4:2 B4:2 C5:4"
for rep in range(2):
    for i, m in enumerate(FIN if rep == 0 else THEME[:7] + ["C6:3 -:1"]):
        line(0, t + i * 4, m, 112); line(1, t + i * 4, m, 96, 1 if rep else 0, .7); line(11, t + i * 4, m, 94, 1)
    line(12, t, CNT, 100, gate=1)
    arp(2, THEME_PRG, t, 64, (0, 1, 2), 1 / 6, 84, .8)
    arp(3, THEME_PRG, t, 52, (0, 2, 1, 3), .25, 80, .6)
    arp(15, THEME_PRG, t, 72, (5, 3, 4, 2, 3, 1, 2, 0), .5, 80)
    pad(5, THEME_PRG, t, 55, 86); pad(6, THEME_PRG, t, 60, 80); pad(14, THEME_PRG, t, 60, 84)
    bass(8, THEME_PRG, t, "r-rrr-orr-rro-rl", 110)
    for b, d, ch in each(THEME_PRG, t):
        r = (tones(ch)[0] - 40) % 12 + 40
        for o, l in ((0, .9), (1.5, .4)):
            for x in (r, r + 7): note(10, b + o, l, x, 96)
            for x in voicing(ch, 60, 4): note(4, b + o, min(l, .4), x, 104)
        for o in range(int(d * 2)):
            for x in voicing(ch, 60): note(7, b + o / 2, .4, x + (12 if o % 2 else 0), 90)
        note(13, b, 3, tones(ch)[0] % 12 + 60, 92)
    dr(t, 8, {36: "x---x-x-x---x-x-", 40: "----X-------X--.", 46: "--x---x---x---x-", 54: "x.x.x.x.x.x.x.x.", 51: "x---x---x---x---" if rep else "----------------"}, skip=1)
    for b in (0, 16): note(9, t + b, .5, 49 if b else 57, 116, True)
    fill(t + 28, rep ^ 1)
    if rep == 0: sysex(t + 32 - .03, 0x40, 0, 5, 66)
    t += 32

# ------------------------------------------------------------------ arrival: 256 voices of plain waves pile up, everything ends on the first tone
marks.append(("arrival", t))
quiet(t); sysex(t - .02, 0x40, 0, 5, 66)
note(9, t, .5, 49, 124, True); note(9, t, .5, 36, 124, True)
PILE = [(5, 80, 8), (6, 80, 0), (10, 80, 2), (12, 80, 5), (14, 80, 3), (15, 80, 6), (13, 80, 1), (11, 80, 4)]
for c, p, b in PILE: prog(c, t - .06, p, b, 58, 14 + PILE.index((c, p, b)) * 14, 60, 0, 20); cc(c, t - .06, 74, 50)
scale = [n for n in range(36, 100) if n % 12 in (0, 2, 4, 7, 9)][:-2]
for r in range(len(scale)):
    for c, p, b in PILE: note(c, t + r * .25, 13 - r * .25, scale[r], 52)
for x in (96, 98, 100, 103, 105, 108): note(5, t + 6.5, 6.5, x, 48); note(12, t + 6.5, 6.5, x, 48)      # up to the 256th voice
for c, p, b in PILE: ramp(c, t + 2, t + 9, 74, 50, 80, 14)
for i in range(32): note(9, t + 5 + i / 8, .1, 41 if i % 2 else 43, 50 + i * 2, True)
note(9, t + 9, .5, 57, 118, True); note(9, t + 9, .5, 52, 110, True)
prog(1, t + 9 - .1, 126, 0, 104, 64, 60); note(1, t + 9, 7, 60, 110)                 # applause
for i in range(25): raw(t + 9 + i / 6, 0x7F, 0x7F, 4, 1, 0, 127 - i * 5)             # master volume fade
for c in range(16):
    if c != 9: cc(c, t + 13.6, (120, 121, 124, 125)[c % 4], 0); cc(c, t + 13.6, 120, 0); cc(c, t + 13.7, 121, 0)
raw(t + 13.8, 0x7F, 0x7F, 4, 1, 0x7F, 0x7F)
prog(0, t + 13.8, 0, 96, 104, 64, 70, 0, 60)
line(0, t + 14, "G4:.5 C5:.5 E5:.5 G5:1 E5:.5 D5:.5 C5:3", 98)
t += 21

if __name__ == "__main__":
    save("tour.mid", BPM, t)
    print(" ".join(f"{n}@{seconds(b, BPM):.0f}" for n, b in marks))
