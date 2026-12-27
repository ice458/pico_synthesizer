"""Composes the demo song (data/demo.mid): "PICO STARLIGHT", an original piece that walks through what the synth can do.

Intro (ring modulated tones) - verse (chip band) - build - chorus (everything) - break (FM keys, 808) - duel (harpsichord / guitar) - last chorus - ending
"""
import compose
from compose import *

BPM = 168

# ------------------------------------------------------------------ material (A major / F# minor)
VERSE = bars("F#m D E C#m F#m D Bm,C#7 F#m")
V_MEL = ["C#5:.5 F#5:.5 E5:.5 C#5:.5 B4:.5 C#5:1 A4:.5  -:.5 A4:.5 B4:.5 C#5:.5 D5:1 C#5:.5 B4:.5",
         "B4:.5 E5:.5 D5:.5 B4:.5 G#4:.5 B4:1 C#5:.5  C#5:1.5 B4:.5 G#4:2",
         "A4:.5 C#5:.5 F#5:.5 G#5:.5 A5:1 G#5:.5 F#5:.5  F#5:.5 E5:.5 D5:.5 E5:.5 F#5:1 A4:1",
         "B4:.5 D5:.5 F#5:.5 D5:.5 F5:.5 G#5:.5 B5:.5 G#5:.5  F#5:2.5 -:.5 C#5:.5 E5:.5"]
CHOR = bars("D E C#m F#m Bm E A C#7 D E C#m F#m Bm E A A")
C_MEL = ["F#5:.75 F#5:.75 E5:.5 F#5:1 A5:1  G#5:.75 F#5:.75 E5:.5 B4:1.5 C#5:.5",
         "E5:.75 E5:.75 F#5:.5 G#5:1 E5:1  F#5:.75 E5:.75 C#5:.5 A4:1.5 B4:.5",
         "D5:.75 D5:.75 C#5:.5 D5:1 F#5:1  E5:.75 D5:.75 C#5:.5 B4:1 G#4:.5 B4:.5",
         "C#5:1.5 B4:.25 C#5:.25 E5:2  F5:.5 G#5:.5 B5:1 G#5:.5 F5:.5 C#5:.5 E5:.5",
         "F#5:.75 F#5:.75 E5:.5 F#5:1 A5:1  B5:.75 A5:.75 G#5:.5 E5:1.5 E5:.5",
         "G#5:.75 G#5:.75 F#5:.5 G#5:1 B5:1  A5:.75 G#5:.75 F#5:.5 C#5:1.5 C#5:.5",
         "D5:.5 E5:.5 F#5:.5 A5:1 F#5:.5 E5:.5 D5:.5  E5:.5 F#5:.5 G#5:.5 B5:1 G#5:.5 F#5:.5 E5:.5",
         "A5:3 E5:.5 G#5:.5  A5:3 -:1"]
COUNTER = ["A4:2 F#4:2  B4:2 G#4:2", "G#4:2 C#5:2  C#5:2 A4:2", "F#4:2 B4:2  G#4:2 E4:2", "E4:2 A4:2  G#4:2 F4:2",
           "D5:2 A4:2  E5:2 B4:2", "C#5:2 G#4:2  A4:2 C#5:2", "B4:2 D5:2  D5:2 G#4:2", "C#5:2 E5:2  C#5:3 -:1"]
CIRCLE = bars("F#m Bm E A D G#o C#7 F#m")


# ------------------------------------------------------------------ set-up
sysex(0, 0x40, 0, 0x7F, 0)
sysex(.3, 0x40, 1, 0x30, 4)       # hall 2
sysex(.3, 0x40, 1, 0x38, 2)       # chorus 3
sysex(.3, 0x40, 1, 0x50, 5)       # stereo delay
sysex(.3, 0x40, 1, 0x52, 0x6B)    # delay time, near a dotted eighth
sysex(.3, 0x40, 1, 0x58, 0x38)

t = 1.0
# ------------------------------------------------------------------ intro: the ring modulated tones (bank 96), then the raw chip voices
prog(0, t - .5, 80, 96, 92, 64, 45, 0, 40)
prog(2, t - .5, 81, 96, 88, 40, 30, 0, 30)
prog(3, t - .5, 38, 96, 88, 64, 10)
prog(10, t - .5, 80, 2, 92, 88, 30, 0, 40)
ev(9, t - .5, 0xC0, 24)
cc(9, t - .5, 7, 94); cc(9, t - .5, 91, 24)
note(9, t, .2, 27, 110)
line(0, t, "C#5:.75 F#5:.75 A5:.5 G#5:.75 F#5:.75 E5:.5  F#5:.75 E5:.75 D5:.5 A4:2  B4:.75 E5:.75 G#5:.5 F#5:.75 E5:.75 D5:.5  C#5:4", 96)
arp(2, VERSE[:4], t, 54, [0, 1, 2, 3, 2, 1], .25, 78, .6)
t += 16
line(0, t, "C#5:.75 F#5:.75 A5:.5 G#5:.75 F#5:.75 E5:.5  F#5:.75 E5:.75 D5:.5 A5:2  B5:.75 A5:.75 G#5:.5 F#5:.5 G#5:.5 F5:.5 C#5:.5  F#5:3 -:1", 100)
arp(2, bars("F#m D Bm,C#7 F#m"), t, 54, [0, 1, 2, 3, 2, 1], .25, 80, .6)
arp(10, bars("F#m D Bm,C#7 F#m"), t, 66, [0, 1, 2], 1 / 6, 72, .9)
bass(3, bars("F#m D Bm,C#7 F#m"), t, "r-r-o-r-r-r-o-ro")
drum(t, 4, {"k": "x---x---x---x---", "c": "..x...x...x...x."}, 1)
fill(t + 12, 1)
t += 16

# ------------------------------------------------------------------ verse: chip band
prog(0, t - .1, 80, 6, 96, 64, 45, 0, 45)
prog(1, t - .1, 80, 3, 84, 34, 40, 0, 30)
prog(3, t - .1, 39, 0, 92, 64, 8)
prog(4, t - .1, 50, 0, 62, 64, 60, 30)
prog(7, t - .1, 4, 0, 74, 50, 45, 30)
for rep in range(2):
    melody(0, t, V_MEL, vel=98 + rep * 6)
    arp(10, VERSE, t, 66, [0, 1, 2], 1 / 6, 66, .9)
    arp(2, VERSE, t, 54, [0, 2, 1, 3, 2, 4, 3, 1], .25, 72, .55)
    bass(3, VERSE, t, "r-ror-r-o-r-r-ol")
    drum(t, 8, {"k": "x--x--x-x--x----x--x--x-x--x--x-", "s": "----x-------x--.", "c": "x.x.x.x.x.x.x.x.", "o": "--------------x-"}, 1)
    if rep:
        pad(4, VERSE, t, 57, 74)
        for i, m in enumerate(V_MEL): line(1, t + i * 8 + .5, m, 60, 0, .5)
        for b, d, ch in each(VERSE, t):
            for o in (.5, 1.5, 2.75):
                if o < d:
                    for x in voicing(ch, 57): note(7, b + o, .35, x, 84)
        fill(t + 28, 0)
    else:
        fill(t + 28, 1)
    t += 32

# ------------------------------------------------------------------ build
B = bars("Bm C#m D E Bm C#m D E")
prog(12, t - .1, 48, 8, 84, 64, 60, 20)
prog(13, t - .1, 119, 0, 100)
prog(6, t - .1, 28, 16, 84, 40, 20)
prog(14, t - .1, 47, 0, 104, 64, 60)
pad(12, B, t, 57, 88, 4)
line(0, t, "D5:1.5 C#5:.5 B4:1 F#5:1  E5:1.5 D#5:.5 C#5:1 G#5:1  F#5:1.5 E5:.5 D5:1 A5:1  G#5:2 E5:1 B4:1"
     "  D5:1 F#5:1 B5:1 F#5:1  E5:1 G#5:1 C#6:1 G#5:1  A5:1 F#5:1 A5:1 D6:1  B5:4", 104)
for b, d, ch in each(B, t):
    r = (tones(ch)[0] - 40) % 12 + 40
    for i in range(8): note(6, b + i / 2, .3, r, 92 + 8 * (i % 2 == 0)); note(6, b + i / 2, .3, r + 7, 88)
bass(3, B, t, "r-r-r-r-r-r-r-r-")
arp(2, B, t, 54, [0, 1, 2, 3, 4, 5, 4, 3], .25, 76, .6)
ramp(2, t, t + 32, 74, 34, 100, 60)
cc(2, t, 71, 90)
drum(t, 6, {"k": "x---x---x---x---", "s": "--------------.-", "c": "..x...x...x...x.", "x": "----x-------x---"})
drum(t + 24, 1, {"k": "x-x-x-x-x-x-x-x-", "s": "x---x---x-x-x-x-"})
fill(t + 28, 2)
note(13, t + 28, 4, 60, 110)
for i in range(16): note(14, t + 28 + i / 4, .2, 40, 50 + i * 4)
t += 32


# ------------------------------------------------------------------ chorus: everything
def chorus(t, big):
    prog(0, t - .1, 81, 8, 100, 64, 45, 30, 40)
    prog(1, t - .1, 80, 0, 74, 64, 45, 0, 30)
    prog(2, t - .1, 81, 1, 84, 30, 30, 0, 30)
    prog(3, t - .1, 38, 1, 98, 64, 6)
    prog(4, t - .1, 48, 8, 78, 64, 60, 30)
    prog(5, t - .1, 61, 8, 84, 64, 40)
    prog(6, t - .1, 30, 0, 78, 24, 30)
    prog(7, t - .1, 1, 0, 78, 96, 40)
    prog(8, t - .1, 52, 0, 80, 64, 70, 20)
    prog(10, t - .1, 80, 3, 86, 100, 30, 0, 30)
    prog(12, t - .1, 49, 0, 80, 64, 70)
    ev(9, t - .1, 0xC0, 16)
    cc(9, t - .1, 7, 97); cc(9, t - .1, 91, 34)
    melody(0, t, C_MEL, vel=110)
    melody(1, t, C_MEL, vel=92, oct=1 if big else 0, gate=.8)
    melody(12, t, COUNTER, vel=92, gate=.98)
    pad(4, CHOR, t, 55, 84)
    pad(8, CHOR, t, 62, 80)
    arp(2, CHOR, t, 57, [0, 1, 2, 3, 4, 3, 2, 1], .25, 80, .6)
    arp(10, CHOR, t, 69, [0, 1, 2, 3], 1 / 8 if big else 1 / 6, 70, .9)
    bass(3, CHOR, t, "r-rrr-orr-rro-rl", 108)
    for b, d, ch in each(CHOR, t):
        r = (tones(ch)[0] - 40) % 12 + 40
        for x in (r, r + 7, r + 12):  # power chords
            for o, l in ((0, 1.4), (1.5, 1.4), (3, .9)): note(6, b + o, l, x, 96)
        for o, l in ((0, .3), (.75, .3), (2.5, .6)):
            for x in voicing(ch, 60, 4): note(5, b + o, l, x, 104)
        v = voicing(ch, 60)
        for i, o in enumerate((0, .5, 1, 1.5, 2, 2.5, 3, 3.5)):
            for x in ([v[0] - 12] + v if i % 2 == 0 else v[1:]): note(7, b + o, .4, x, 88 if i % 2 == 0 else 72)
    drum(t, 16, {"k": "x---x-x-x---x-x-x---x-x-x-x-x-x-", "s": "----X-------X--.", "c": "--x---x---x---x-", "t": "x.x.x.x.x.x.x.x."}, 1)
    if big: drum(t, 16, {"r": "x-x-x-x-x-x-x-x-"}, 1)
    for i in (0, 4, 8, 12): note(9, t + i * 4, .5, 49 if i % 8 == 0 else 57, 112)
    fill(t + 28, 1); fill(t + 60, 0)


chorus(t, False)
t += 64

# ------------------------------------------------------------------ break: FM keys, music box, 808, slow filter
note(9, t, .5, 49, 110)
BRK = bars("DM7 C#m7 Bm7 E7 DM7 C#m7 F#m7 E7")
for c in (0, 1, 2, 5, 6, 8, 10, 12): cc(c, t - .05, 123, 0)
prog(7, t, 4, 8, 78, 64, 70, 40, 30)
prog(4, t, 95, 0, 80, 64, 90, 40)
prog(8, t, 10, 0, 92, 78, 80, 0, 60)
prog(3, t, 35, 0, 98, 64, 20)
prog(1, t, 85, 0, 98, 50, 70, 20, 50)
ev(9, t + .3, 0xC0, 25)
cc(9, t + .3, 91, 50)
pad(4, BRK, t, 54, 78)
for b, d, ch in each(BRK, t):
    v = voicing(ch, 57)
    for o, l in ((0, 1.4), (1.5, .4), (2.5, 1.4)):
        for x in v: note(7, b + o, l, x, 82)
    note(3, b, 1.8, (tones(ch)[0] - 30) % 12 + 30, 100)
    note(3, b + 2.5, 1.3, (tones(ch)[0] - 30) % 12 + 37, 92)
line(8, t, "F#5:1 A5:1 C#6:1.5 A5:.5  G#5:1 E5:1 B5:2  D5:1 F#5:1 A5:1.5 F#5:.5  E5:1 G#5:1 D6:2", 90)
cc(1, t, 5, 58); cc(1, t, 65, 127); cc(1, t, 126, 1)   # gliding mono lead
line(1, t + 16, "C#5:2 F#5:1 E5:1  G#5:2 E5:1 B4:1  A4:1.5 C#5:.5 E5:1 A5:1  G#5:2 B5:2", 96, 0, 1.02)
line(8, t + 16, "-:.5 A5:.5 -:.5 C#6:.5 -:2  -:.5 G#5:.5 -:.5 B5:.5 -:2  -:.5 A5:.5 -:.5 C#6:.5 -:2  -:.5 G#5:.5 -:.5 D6:.5 -:2", 76)
for b in (4, 12, 20, 28): ramp(1, t + 16 + b % 16, t + 16 + b % 16 + 1.5, 1, 0, 50, 8)
drum(t, 8, {"k": "x-----x---x-----", "p": "--------x-------", "c": "x-x-x-x-x-x-x.x.", "w": "---.------.-----"}, 1)
fill(t + 28, 2)
note(13, t + 28, 4, 60, 100)
t += 32
cc(1, t - .1, 65, 0); cc(1, t - .1, 127, 0)

# ------------------------------------------------------------------ duel: harpsichord against overdriven guitar, over a circle of fifths
ev(9, t - .05, 0xC0, 0)
cc(9, t - .05, 91, 30)
prog(11, t - .1, 6, 8, 104, 64, 45)
prog(0, t - .1, 30, 8, 100, 64, 50, 0, 45)
prog(3, t - .1, 37, 0, 100, 64, 8)
prog(4, t - .1, 48, 0, 74, 64, 60)
prog(5, t - .1, 55, 0, 108, 64, 50)
prog(10, t - .1, 80, 2, 88, 90, 30, 0, 30)
prog(6, t - .1, 29, 0, 84, 34, 25)
note(9, t, .5, 57, 116)
for rep in range(2):
    pad(4, CIRCLE, t, 55, 84)
    bass(3, CIRCLE, t, "r-ro-rr-o-rr-rol", 106)
    drum(t, 8, {"k": "x-x---x-x-x---x-", "s": "----X--.-.--X---", "r": "x-x-x-x-x-x-x-x-", "h": "----x-------x---"}, 1)
    for b, d, ch in each(CIRCLE, t):
        r = (tones(ch)[0] - 40) % 12 + 40
        for o in (0, 1.5, 3):
            for x in (r, r + tones(ch)[1][2]): note(6, b + o, .45, x, 96)
    if rep == 0:
        k = 0
        for b, d, ch in each(CIRCLE, t):      # broken chords, 16ths, both hands
            v = voicing(ch, 61, 9)
            up = [0, 2, 1, 3, 2, 4, 3, 5, 6, 4, 5, 3, 4, 2, 3, 1]
            for i, u in enumerate(up): note(11, b + i / 4, .22, v[u], 100 if i % 4 == 0 else 84)
            note(11, b, 1.9, v[0] - 24, 92); note(11, b + 2, 1.9, v[2] - 24, 86)
        fill(t + 28, 1)
    else:                                       # guitar solo with bends, answered by chip arpeggios
        line(0, t, "C#6:1.5 B5:.25 A5:.25 F#5:.5 A5:.5 B5:.5 C#6:.5  D6:1.5 C#6:.25 B5:.25 F#5:1 B5:.5 D6:.5"
             "  E6:.25 D6:.25 B5:.25 G#5:.25 D6:.25 B5:.25 G#5:.25 E5:.25 B5:.5 G#5:.5 D6:1  C#6:1 A5:.5 E5:.5 A5:.5 B5:.5 C#6:.5 E6:.5"
             "  F#6:1.5 E6:.25 D6:.25 A5:.5 D6:.5 E6:.5 F#6:.5  D6:.25 B5:.25 G#5:.25 D6:.25 B5:.25 G#5:.25 B5:.25 G#5:.25 D5:.5 G#5:.5 B5:.5 D6:.5"
             "  C#6:.25 B5:.25 G#5:.25 F5:.25 B5:.25 G#5:.25 F5:.25 C#5:.25 F5:.25 G#5:.25 B5:.25 C#6:.25 F6:.5 G#6:.5  F#6:3.5 -:.5", 108, 0, 1.0)
        for b, a in ((0, -2), (4, -1), (12, -2), (16, -2), (28, -2)):   # scoop into the long notes
            for i in range(9): bend(0, t + b + i * .05, a * (1 - i / 8))
        for b in (.6, 4.6, 16.6, 29): ramp(0, t + b, t + b + .7, 1, 10, 80, 6); cc(0, t + b + .95 if b < 29 else t + 31.6, 1, 0)
        arp(10, CIRCLE, t, 66, [0, 1, 2, 3, 4, 5, 4, 3, 2, 1], 1 / 8, 68, .9)
        k = 0
        for b, d, ch in each(CIRCLE, t):
            for x in voicing(ch, 60): note(11, b + 2, .25, x, 90); note(11, b + 2.5, .25, x, 90); note(11, b + 3.25, .25, x, 90)
        for i in (0, 4): note(5, t + i * 4, .8, 54 if i == 0 else 50, 112)
        fill(t + 28, 0)
        for i in range(4):
            note(5, t + 28 + i, .5, 54 + i * 2, 100 + i * 6)
    t += 32

# ------------------------------------------------------------------ last chorus, a whole tone up
compose.key = 2
prog(14, t - .1, 14, 8, 100, 64, 70)
prog(11, t - .1, 98, 0, 94, 110, 70, 0, 40)
chorus(t, True)
for b, d, ch in each(CHOR, t):
    if int((b - t) / 4) % 2 == 0: note(14, b, 6, (tones(ch)[0] - 60) % 12 + 60, 92)
    v = voicing(ch, 72, 6)
    for i, u in enumerate((5, 3, 4, 2, 3, 1, 2, 0)): note(11, b + i / 2, .5, v[u], 78)
t += 64

# ------------------------------------------------------------------ ending: the chorus head three times, a ring modulated tone has the last word
END = bars("D E F#m,E D E A A")
note(9, t, .5, 49, 120)
line(0, t, "F#5:.75 F#5:.75 E5:.5 F#5:1 A5:1  G#5:.75 F#5:.75 E5:.5 B5:2  A5:.75 G#5:.75 F#5:.5 G#5:.75 F#5:.75 E5:.5"
     "  F#5:.75 G#5:.75 A5:.5 B5:1 C#6:1  B5:.75 A5:.75 G#5:.5 B5:1 D6:1  C#6:8", 114)
line(1, t, "D5:2 F#5:2  E5:2 G#5:2  C#5:2 B4:2  D5:2 F#5:2  E5:2 G#5:2  E5:8", 92)
pad(4, END, t, 55, 90); pad(8, END, t, 62, 88)
pad(5, END[:5], t, 60, 104, 4, .5); pad(6, END, t, 45, 90)
bass(3, END[:5], t, "r-rrr-orr-rro-rl", 108)
arp(10, END[:5], t, 69, [0, 1, 2, 3], 1 / 8, 72, .9)
arp(2, END[:5], t, 57, [0, 1, 2, 3, 4, 3, 2, 1], .25, 82, .6)
drum(t, 5, {"k": "x---x-x-x---x-x-", "s": "----X-------X--.", "r": "x-x-x-x-x-x-x-x-"}, 1)
fill(t + 16, 0)
t += 20
note(9, t, .5, 49, 124); note(9, t, .5, 57, 120); note(9, t, .5, 36, 124); note(3, t, 7.5, 33, 112); note(14, t, 6, 69, 104)
for i in range(32): note(9, t + i / 8, .1, 41 if i % 2 else 43, 50 + i * 2)
for i, x in enumerate(voicing("A", 45, 12) * 2): note(7, t + i / 6, 4, x + (12 if i > 11 else 0), 84)
for c in (4, 8, 6): ramp(c, t + 4, t + 8, 11, 127, 0, 20)
t += 9
prog(0, t - .3, 0, 96, 104, 64, 70, 0, 60)
line(0, t, "A5:.5 E5:.5 C#5:.5 A5:3", 96)
note(9, t + 1.5, .2, 27, 70)

if __name__ == "__main__":
    save("demo.mid", BPM, t)
