// Melodic tones. Field meanings are in tone.h; levels are balanced afterwards by tools/test/level.py (tone_trim.h).
#include "tone.h"

#define T(prog, ...) {0, prog, 0, {__VA_ARGS__}}
#define TD(prog, drive, ...) {0, prog, drive, {__VA_ARGS__}}
#define V(bank, prog, ...) {bank, prog, 0, {__VA_ARGS__}}
#define VD(bank, prog, drive, ...) {bank, prog, drive, {__VA_ARGS__}}
// common envelopes
#define PLUCK(decay, slope) .d = decay, .s = 9, .sr = slope, .ks = 0.8f
#define KEYS(slope) .d = 0.25f, .s = 6, .sr = slope, .ks = 0.8f, .r = 0.18f
#define BOW .a = 0.05f, .r = 0.25f
#define VIB(c) .vib = c, .vdel = 0.28f

const tone_t tones[] TABLE = {
    // ---- piano
    T(0, {.w = SIN, .rat = 1, .pm = 1.9f, .md = 0.5f, .ms = 0.25f, KEYS(9), .vs = 0.8f}, {.w = PUL, .duty = 25, .db = 13, .cents = 4, .d = 0.12f, .s = 12, .sr = 16, .ks = 1, .r = 0.15f, .fc = 3500, .fk = 0.6f, .vs = 0.8f}),
    T(1, {.w = SIN, .rat = 1, .pm = 2.6f, .md = 0.6f, .ms = 0.35f, KEYS(9), .vs = 0.8f}, {.w = PUL, .duty = 25, .db = 9, .cents = 4, .d = 0.15f, .s = 10, .sr = 14, .ks = 1, .r = 0.15f, .vs = 0.6f}),
    T(2, {.w = TRI, .rat = 1, .pm = 1.4f, .md = 0.6f, .ms = 0.3f, KEYS(7), .vs = 0.7f}, {.w = SQU, .db = 14, .cents = -5, KEYS(12), .fc = 4000, .fk = 0.5f}),
    T(3, {.w = SIN, .rat = 1, .pm = 1.9f, .md = 0.5f, .ms = 0.25f, .cents = -9, KEYS(9), .vs = 0.7f}, {.w = PUL, .duty = 25, .db = 7, .cents = 10, KEYS(13), .fc = 5000, .fk = 0.6f}),
    T(4, {.w = SIN, .rat = 1, .pm = 0.9f, .md = 1.2f, .ms = 0.4f, KEYS(6), .vs = 1}, {.w = SIN, .rat = 14, .pm = 0.9f, .md = 0.12f, .db = 10, .d = 0.4f, .s = 20, .sr = 20, .r = 0.1f, .vs = 1}),
    T(5, {.w = SIN, .rat = 2, .pm = 1.3f, .md = 0.9f, .ms = 0.35f, .cents = 3, KEYS(6), .vs = 1}, {.w = SIN, .rat = 7, .pm = 1.1f, .md = 0.2f, .cents = -4, .db = 5, KEYS(10), .vs = 1}),
    T(6, {.w = PUL, .duty = 12, .d = 0.15f, .s = 6, .sr = 12, .ks = 0.7f, .r = 0.12f}, {.w = SAW, .semi = 12, .db = 9, .cents = 3, .d = 0.1f, .s = 8, .sr = 18, .ks = 0.7f}),
    T(7, {.w = PUL, .duty = 18, .fc = 1400, .fk = 0.6f, .fe = 2, .fd = 0.1f, .q = 6, .d = 0.2f, .s = 6, .sr = 18, .ks = 0.6f, .vs = 0.8f}, {.w = SAW, .rat = 2, .rm = 0.6f, .db = 8, .d = 0.1f, .s = 12, .sr = 25}),
    // ---- chromatic percussion
    T(8, {.w = SIN, .rat = 4, .pm = 0.9f, .md = 0.15f, .ms = 0.1f, .d = 0.3f, .s = 10, .sr = 22, .r = 0.6f, .ks = 0.5f}, {.w = TRI, .semi = 12, .db = 14, .d = 0.05f, .s = 14, .sr = 30, .r = 0.4f}),
    T(9, {.w = SIN, .rat = 3, .rm = 0.4f, .d = 0.3f, .s = 8, .sr = 16, .r = 0.9f}, {.w = SIN, .rat = 2.76f, .semi = 17, .rm = 0.7f, .db = 9, .d = 0.08f, .s = 16, .sr = 30, .r = 0.5f}),
    T(10, {.w = SIN, .rat = 3, .rm = 0.35f, .d = 0.25f, .s = 8, .sr = 18, .r = 0.9f}, {.w = PUL, .duty = 25, .semi = 12, .db = 17, .d = 0.05f, .s = 12, .sr = 30, .r = 0.3f}),
    T(11, {.w = SIN, .rat = 4, .pm = 0.7f, .md = 0.1f, .ms = 0.12f, .sr = 11, .r = 0.7f, .trem = 5, .lfo = 5.2f}, {.w = SIN, .rat = 3, .rm = 0.5f, .db = 16, .sr = 20, .r = 0.5f}),
    T(12, {.w = TRI, .rat = 4, .rm = 0.45f, .md = 0.04f, .d = 0.12f, .s = 8, .sr = 60, .r = 0.3f, .ks = 1}),
    T(13, {.w = TRI, .rat = 3, .rm = 0.6f, .md = 0.05f, .d = 0.07f, .s = 9, .sr = 80, .r = 0.2f, .ks = 0.8f}, {.w = PUL, .duty = 25, .db = 15, .semi = 12, .sr = 160, .ks = 0.5f}),
    T(14, {.w = SIN, .rat = 3.5f, .pm = 1.4f, .md = 1.2f, .ms = 0.3f, .d = 0.4f, .s = 6, .sr = 9, .r = 1.6f}, {.w = SIN, .rat = 2.5f, .rm = 1, .db = 8, .cents = 5, .sr = 14, .r = 1.2f}),
    T(15, {.w = TRI, .rat = 2.5f, .rm = 0.35f, .md = 0.1f, .cents = 5, PLUCK(0.2f, 14), .r = 0.4f}, {.w = PUL, .duty = 12, .cents = -6, .db = 9, PLUCK(0.12f, 18), .r = 0.4f}),
    // ---- organ
    T(16, {.w = SIN, .rat = 3, .rm = 0.5f, .a = 0.005f, .r = 0.06f}, {.w = SIN, .semi = 12, .rat = 2, .rm = 0.4f, .db = 6, .cents = 2, .a = 0.005f, .r = 0.06f}, {.w = SIN, .semi = -12, .db = 9, .a = 0.005f, .r = 0.06f}),
    T(17, {.w = SIN, .rat = 3, .rm = 0.4f, .a = 0.004f, .r = 0.06f}, {.w = SIN, .semi = 19, .db = 2, .d = 0.2f, .s = 30, .sr = 100}, {.w = SIN, .semi = -12, .db = 9, .a = 0.004f, .r = 0.06f}),
    TD(18, 10, {.w = SIN, .rat = 3, .rm = 0.5f, .a = 0.004f, .vib = 7, .lfo = 6.4f, .r = 0.06f}, {.w = SQU, .db = 10, .semi = 12, .cents = 3, .trem = 3, .lfo = 6.4f, .r = 0.06f}, {.w = SIN, .semi = -12, .db = 9, .r = 0.06f}),
    T(19, {.w = SQU, .rat = 2, .rm = 0.3f, .a = 0.05f, .r = 0.5f, .fc = 5000, .fk = 0.3f}, {.w = TRI, .semi = -12, .db = 2, .cents = 4, .a = 0.06f, .r = 0.6f}, {.w = SAW, .semi = 12, .db = 9, .cents = -4, .a = 0.04f, .r = 0.5f}),
    T(20, {.w = PUL, .duty = 30, .a = 0.05f, .r = 0.12f, .fc = 3500, .fk = 0.4f}, {.w = SAW, .rat = 3, .rm = 0.6f, .db = 7, .cents = 5, .a = 0.06f, .r = 0.12f}),
    T(21, {.w = PUL, .duty = 20, .cents = -7, .a = 0.04f, .r = 0.1f}, {.w = SAW, .rat = 2, .rm = 0.5f, .cents = 8, .db = 3, .a = 0.05f, .r = 0.1f}),
    T(22, {.w = SAW, .rat = 2, .rm = 0.45f, .a = 0.04f, .r = 0.1f, .fc = 3200, .fk = 0.3f, VIB(12)}, {.w = PUL, .duty = 15, .db = 8, .a = 0.03f, .r = 0.1f, VIB(12)}),
    T(23, {.w = SAW, .rat = 2, .rm = 0.4f, .cents = -5, .a = 0.03f, .r = 0.1f}, {.w = PUL, .duty = 30, .cents = 6, .semi = 12, .db = 7, .a = 0.03f, .r = 0.1f}),
    // ---- guitar
    T(24, {.w = TRI, .rat = 2, .rm = 0.4f, .md = 0.12f, .ms = 0.2f, PLUCK(0.2f, 14), .r = 0.15f, .vs = 0.5f}, {.w = PUL, .duty = 25, .db = 13, .d = 0.06f, .s = 14, .sr = 24, .fc = 2600, .fk = 0.5f}),
    T(25, {.w = TRI, .rat = 2, .rm = 0.5f, .md = 0.3f, .ms = 0.35f, PLUCK(0.25f, 11), .r = 0.15f, .vs = 0.5f}, {.w = PUL, .duty = 12, .cents = 4, .db = 8, .d = 0.12f, .s = 12, .sr = 18, .r = 0.12f}),
    T(26, {.w = TRI, .rat = 1, .pm = 0.7f, .md = 0.2f, .ms = 0.3f, PLUCK(0.3f, 11), .r = 0.12f, .vs = 0.7f}),
    T(27, {.w = PUL, .duty = 35, .fc = 2200, .fk = 0.5f, .fe = 1.2f, .fd = 0.15f, PLUCK(0.3f, 10), .r = 0.12f, .vs = 0.6f}, {.w = TRI, .rat = 3, .rm = 0.5f, .db = 6, .cents = 5, PLUCK(0.2f, 12), .r = 0.12f}),
    T(28, {.w = PUL, .duty = 30, .fc = 1600, .fk = 0.5f, .fe = 1.5f, .fd = 0.03f, .d = 0.07f, .s = 14, .sr = 110, .vs = 0.6f}, {.w = TRI, .db = 5, .d = 0.06f, .s = 12, .sr = 110}),
    TD(29, 20, {.w = PUL, .duty = 40, .sr = 3, .d = 0.3f, .s = 3, .r = 0.12f, .cents = 3, VIB(6)}, {.w = SAW, .db = 4, .cents = -4, .d = 0.3f, .s = 3, .sr = 3, .r = 0.12f, VIB(6)}),
    TD(30, 30, {.w = SAW, .cents = 5, .sr = 2, .r = 0.12f, VIB(6)}, {.w = PUL, .duty = 30, .cents = -5, .sr = 2, .r = 0.12f, .db = 2, VIB(6)}),
    T(31, {.w = SIN, .semi = 12, .rat = 2, .rm = 0.3f, .sr = 9, .r = 0.4f}, {.w = PUL, .duty = 25, .semi = 12, .db = 14, .cents = 4, .d = 0.1f, .s = 10, .sr = 14, .r = 0.3f}),
    // ---- bass
    T(32, {.w = TRI, .rat = 1, .pm = 0.9f, .md = 0.1f, .ms = 0.2f, .d = 0.2f, .s = 5, .sr = 11, .r = 0.09f, .vs = 0.5f}, {.w = SIN, .db = 5, .sr = 12, .r = 0.09f}),
    T(33, {.w = TR4, .d = 0.3f, .s = 4, .sr = 7, .r = 0.08f}, {.w = PUL, .duty = 30, .db = 6, .fc = 700, .fk = 0.4f, .fe = 1.8f, .fd = 0.12f, .d = 0.2f, .s = 6, .sr = 9, .r = 0.08f, .vs = 0.7f}),
    T(34, {.w = TR4, .d = 0.3f, .s = 4, .sr = 7, .r = 0.08f}, {.w = PUL, .duty = 20, .db = 3, .fc = 1500, .fk = 0.4f, .fe = 1.8f, .fd = 0.08f, .d = 0.2f, .s = 6, .sr = 9, .r = 0.08f, .vs = 0.7f}),
    T(35, {.w = SAW, .fc = 600, .fk = 0.4f, .fe = 0.8f, .fd = 0.2f, .a = 0.02f, .sr = 5, .r = 0.1f, VIB(10)}, {.w = TRI, .db = 1, .a = 0.01f, .sr = 5, .r = 0.1f, VIB(10)}),
    T(36, {.w = SAW, .rat = 2, .rm = 0.5f, .fc = 1500, .fk = 0.3f, .fe = 2.2f, .fd = 0.06f, .q = 5, .d = 0.15f, .s = 6, .sr = 12, .r = 0.06f, .vs = 0.8f}, {.w = TRI, .db = 2, .sr = 10, .r = 0.06f}),
    T(37, {.w = PUL, .duty = 15, .rat = 2, .rm = 0.4f, .fc = 1800, .fk = 0.3f, .fe = 2.2f, .fd = 0.05f, .q = 7, .d = 0.12f, .s = 6, .sr = 12, .r = 0.06f, .vs = 0.8f}, {.w = TRI, .db = 1, .sr = 10, .r = 0.06f}),
    T(38, {.w = SQU, .fc = 700, .fk = 0.4f, .fe = 2.4f, .fd = 0.13f, .q = 8, .sr = 5, .r = 0.05f, .vs = 0.4f}, {.w = SAW, .cents = 6, .db = 6, .fc = 900, .fk = 0.4f, .fe = 2, .fd = 0.1f, .sr = 5, .r = 0.05f}),
    T(39, {.w = PUL, .duty = 25, .d = 0.2f, .s = 4, .sr = 5, .r = 0.05f}, {.w = SQU, .semi = -12, .db = 7, .sr = 5, .r = 0.05f}),
    // ---- strings
    T(40, {.w = SAW, .rat = 2, .rm = 0.25f, BOW, .fc = 4500, .fk = 0.4f, VIB(16), .lfo = 5.8f}, {.w = PUL, .duty = 20, .db = 9, BOW, VIB(16), .lfo = 5.8f}),
    T(41, {.w = SAW, .rat = 2, .rm = 0.3f, BOW, .fc = 2800, .fk = 0.4f, VIB(14)}, {.w = PUL, .duty = 25, .db = 9, BOW, .fc = 3000, .fk = 0.4f, VIB(14)}),
    T(42, {.w = SAW, .rat = 2, .rm = 0.3f, .a = 0.06f, .r = 0.25f, .fc = 2400, .fk = 0.5f, VIB(12)}, {.w = PUL, .duty = 35, .db = 7, .a = 0.07f, .r = 0.25f, .fc = 1800, .fk = 0.5f, VIB(12)}),
    T(43, {.w = SAW, .rat = 2, .rm = 0.3f, .a = 0.07f, .r = 0.25f, .fc = 1500, .fk = 0.5f, VIB(8)}, {.w = TRI, .db = 2, .a = 0.06f, .r = 0.25f}),
    T(44, {.w = SAW, .cents = -8, .trem = 9, .lfo = 11, BOW, .fc = 4500, .fk = 0.4f}, {.w = PUL, .duty = 40, .cents = 8, .trem = 8, .lfo = 11.7f, .db = 3, BOW, .fc = 4000, .fk = 0.4f}),
    T(45, {.w = SQU, .rat = 2, .rm = 0.3f, .fc = 2500, .fk = 0.6f, .fe = 1, .fd = 0.03f, .d = 0.08f, .s = 10, .sr = 55, .ks = 0.8f, .r = 0.3f}, {.w = SAW, .cents = 7, .db = 6, .fc = 2500, .fk = 0.6f, .d = 0.06f, .s = 10, .sr = 60, .ks = 0.8f, .r = 0.3f}),
    T(46, {.w = TRI, .rat = 2, .rm = 0.3f, .md = 0.2f, .d = 0.3f, .s = 8, .sr = 12, .ks = 0.8f, .r = 0.9f}, {.w = PUL, .duty = 25, .db = 16, .cents = 4, .d = 0.05f, .s = 12, .sr = 26, .ks = 0.8f, .r = 0.5f}),
    T(47, {.w = TRI, .pe = 1.2f, .pt = 0.05f, .rat = 1.5f, .rm = 0.5f, .md = 0.3f, .d = 0.3f, .s = 6, .sr = 18, .r = 0.8f}, {.w = NOI, .fix = 110, .db = 13, .fc = 700, .fd = 0.03f, .fe = 1, .sr = 200}),
    T(48, {.w = SAW, .cents = -9, .pan = -30, .a = 0.07f, .r = 0.35f, .fc = 4200, .fk = 0.4f}, {.w = PUL, .duty = 45, .pwm = 18, .lfo = 0.7f, .cents = 9, .pan = 30, .a = 0.08f, .r = 0.35f, .fc = 4200, .fk = 0.4f}),
    T(49, {.w = SAW, .cents = -10, .pan = -36, .a = 0.2f, .r = 0.6f, .fc = 3000, .fk = 0.4f}, {.w = PUL, .duty = 45, .pwm = 20, .lfo = 0.5f, .cents = 10, .pan = 36, .a = 0.24f, .r = 0.6f, .fc = 3000, .fk = 0.4f}),
    T(50, {.w = PUL, .duty = 50, .pwm = 32, .lfo = 0.9f, .cents = -8, .pan = -28, .a = 0.05f, .r = 0.4f}, {.w = PUL, .duty = 40, .pwm = 28, .lfo = 0.63f, .cents = 8, .pan = 28, .a = 0.05f, .r = 0.4f}),
    T(51, {.w = PUL, .duty = 50, .pwm = 34, .lfo = 0.5f, .cents = -10, .pan = -34, .a = 0.12f, .r = 0.8f, .fc = 2600, .fk = 0.4f, .q = 3}, {.w = SAW, .cents = 10, .pan = 34, .a = 0.14f, .r = 0.8f, .fc = 2600, .fk = 0.4f, .q = 3}),
    T(52, {.w = SAW, .ft = F_BP, .fc = 800, .fk = 0.15f, .q = 7, .cents = -7, .a = 0.09f, .r = 0.35f, VIB(9), .pan = -20}, {.w = PUL, .duty = 30, .ft = F_BP, .fc = 1150, .fk = 0.15f, .q = 8, .cents = 7, .db = 1, .a = 0.1f, .r = 0.35f, VIB(9), .pan = 20}, {.w = TRI, .db = 6, .a = 0.08f, .r = 0.3f, VIB(9)}),
    T(53, {.w = TRI, .rat = 2, .rm = 0.25f, .a = 0.05f, .r = 0.2f, VIB(10)}, {.w = SAW, .ft = F_BP, .fc = 600, .fk = 0.2f, .q = 9, .db = 4, .cents = 5, .a = 0.05f, .r = 0.2f, VIB(10)}),
    T(54, {.w = PUL, .duty = 25, .ft = F_BP, .fc = 1000, .fk = 0.3f, .fe = -1, .fd = 0.12f, .q = 6, .a = 0.02f, .r = 0.2f, VIB(14)}, {.w = SAW, .rat = 2, .rm = 0.6f, .db = 6, .cents = 6, .a = 0.03f, .r = 0.2f, VIB(14)}),
    T(55, {.w = PUL, .duty = 35, .cents = 6, .pe = 1.5f, .pt = 0.03f, .d = 0.12f, .s = 5, .sr = 45, .r = 0.3f, .fc = 5000, .fe = 1, .fd = 0.1f}, {.w = SAW, .semi = -12, .cents = -6, .d = 0.12f, .s = 5, .sr = 45, .r = 0.3f}, {.w = NOI, .fix = 125, .db = 10, .sr = 130}),
    // ---- brass
    T(56, {.w = SAW, .rat = 3, .rm = 0.3f, .a = 0.02f, .fc = 2200, .fk = 0.5f, .fe = 1, .fd = 0.12f, .r = 0.1f, VIB(9), .vs = 0.7f}, {.w = PUL, .duty = 20, .db = 6, .a = 0.03f, .r = 0.1f, VIB(9)}),
    T(57, {.w = SAW, .rat = 2, .rm = 0.25f, .a = 0.03f, .fc = 1500, .fk = 0.5f, .fe = 1, .fd = 0.15f, .r = 0.1f, VIB(7), .vs = 0.7f}, {.w = PUL, .duty = 30, .db = 6, .a = 0.04f, .fc = 2500, .fk = 0.5f, .r = 0.1f, VIB(7)}),
    T(58, {.w = SAW, .a = 0.03f, .fc = 900, .fk = 0.5f, .fe = 0.8f, .fd = 0.12f, .r = 0.1f, .vs = 0.6f}, {.w = TRI, .db = 1, .a = 0.02f, .r = 0.1f}),
    T(59, {.w = PUL, .duty = 12, .ft = F_BP, .fc = 1900, .fk = 0.3f, .q = 6, .a = 0.02f, .r = 0.08f, VIB(9)}, {.w = SAW, .rat = 2, .rm = 0.5f, .db = 9, .a = 0.02f, .r = 0.08f, VIB(9)}),
    T(60, {.w = SAW, .a = 0.05f, .fc = 1000, .fk = 0.6f, .fe = 0.5f, .fd = 0.2f, .r = 0.18f, .vs = 0.7f}, {.w = TRI, .db = 3, .a = 0.05f, .r = 0.18f}),
    T(61, {.w = SAW, .cents = -8, .pan = -20, .a = 0.02f, .fc = 2500, .fk = 0.4f, .fe = 1.2f, .fd = 0.15f, .r = 0.12f, .vs = 0.7f}, {.w = PUL, .duty = 30, .cents = 8, .pan = 20, .db = 1, .a = 0.03f, .fc = 3000, .fk = 0.4f, .fe = 1, .fd = 0.15f, .r = 0.12f, .vs = 0.7f}),
    T(62, {.w = SAW, .cents = -9, .pan = -18, .a = 0.01f, .fc = 1800, .fk = 0.4f, .fe = 2, .fd = 0.25f, .q = 4, .r = 0.15f, .vs = 0.6f}, {.w = SAW, .cents = 9, .pan = 18, .a = 0.01f, .fc = 1800, .fk = 0.4f, .fe = 2, .fd = 0.25f, .q = 4, .r = 0.15f, .vs = 0.6f}),
    T(63, {.w = PUL, .duty = 50, .pwm = 25, .lfo = 0.8f, .cents = -7, .pan = -18, .a = 0.04f, .fc = 1500, .fk = 0.4f, .fe = 1.5f, .fd = 0.4f, .r = 0.25f, .vs = 0.6f}, {.w = SAW, .cents = 7, .pan = 18, .a = 0.04f, .fc = 1500, .fk = 0.4f, .fe = 1.5f, .fd = 0.4f, .r = 0.25f, .vs = 0.6f}),
    // ---- reed
    T(64, {.w = PUL, .duty = 35, .a = 0.03f, .fc = 3500, .fk = 0.4f, .r = 0.09f, VIB(14)}, {.w = SAW, .rat = 2, .rm = 0.5f, .db = 7, .a = 0.03f, .r = 0.09f, VIB(14)}),
    T(65, {.w = SAW, .rat = 2, .rm = 0.5f, .a = 0.025f, .fc = 2600, .fk = 0.4f, .fe = 0.7f, .fd = 0.08f, .q = 3, .r = 0.09f, VIB(14), .vs = 0.6f}, {.w = PUL, .duty = 40, .db = 6, .a = 0.03f, .r = 0.09f, .fc = 3000, .fk = 0.4f, VIB(14)}),
    T(66, {.w = SAW, .rat = 2, .rm = 0.5f, .a = 0.03f, .fc = 1900, .fk = 0.4f, .fe = 0.7f, .fd = 0.08f, .q = 4, .r = 0.09f, VIB(14), .vs = 0.6f}, {.w = SQU, .db = 7, .a = 0.03f, .r = 0.09f, .fc = 2400, .fk = 0.4f, VIB(14)}),
    T(67, {.w = SAW, .rat = 2, .rm = 0.45f, .a = 0.03f, .fc = 1400, .fk = 0.4f, .fe = 0.7f, .fd = 0.08f, .q = 4, .r = 0.09f, VIB(8), .vs = 0.6f}, {.w = SQU, .db = 6, .a = 0.03f, .r = 0.09f, .fc = 1800, .fk = 0.4f, VIB(8)}),
    T(68, {.w = PUL, .duty = 12, .a = 0.03f, .fc = 3800, .fk = 0.3f, .r = 0.08f, VIB(12)}, {.w = SQU, .rat = 2, .rm = 0.7f, .db = 8, .a = 0.03f, .r = 0.08f, VIB(12)}),
    T(69, {.w = PUL, .duty = 15, .a = 0.04f, .fc = 2300, .fk = 0.3f, .r = 0.09f, VIB(11)}, {.w = TRI, .rat = 2, .rm = 0.6f, .db = 5, .a = 0.04f, .r = 0.09f, VIB(11)}),
    T(70, {.w = PUL, .duty = 22, .a = 0.035f, .fc = 1400, .fk = 0.4f, .q = 3, .r = 0.08f, VIB(6)}, {.w = TRI, .db = 4, .a = 0.03f, .r = 0.08f, VIB(6)}),
    T(71, {.w = SQU, .a = 0.035f, .fc = 2400, .fk = 0.5f, .r = 0.08f, VIB(5)}, {.w = TRI, .rat = 2, .rm = 0.3f, .db = 5, .a = 0.03f, .r = 0.08f, VIB(5)}),
    // ---- pipe
    T(72, {.w = TRI, .a = 0.02f, .r = 0.08f, VIB(9)}, {.w = SIN, .semi = 12, .db = 12, .a = 0.02f, .r = 0.08f, VIB(9)}),
    T(73, {.w = TRI, .rat = 2, .rm = 0.12f, .a = 0.035f, .r = 0.1f, VIB(12)}, {.w = NOI, .fix = 126, .ft = F_BP, .fc = 2200, .fk = 0.8f, .q = 6, .db = 20, .a = 0.02f, .d = 0.06f, .s = 8, .r = 0.08f}),
    T(74, {.w = TRI, .a = 0.02f, .r = 0.07f, VIB(8)}, {.w = PUL, .duty = 40, .db = 17, .a = 0.02f, .r = 0.07f, VIB(8)}),
    T(75, {.w = SIN, .rat = 2, .rm = 0.25f, .a = 0.03f, .d = 0.3f, .s = 4, .r = 0.2f, VIB(8)}, {.w = NOI, .fix = 126, .ft = F_BP, .fc = 1000, .fk = 1, .q = 14, .db = 9, .d = 0.1f, .s = 9, .r = 0.12f}),
    T(76, {.w = SIN, .rat = 1, .pm = 0.4f, .a = 0.05f, .r = 0.2f}, {.w = NOI, .fix = 126, .ft = F_BP, .fc = 700, .fk = 1, .q = 12, .db = 8, .a = 0.02f, .d = 0.15f, .s = 8, .r = 0.15f}),
    T(77, {.w = TRI, .rat = 2, .rm = 0.3f, .a = 0.05f, .pe = -0.7f, .pt = 0.06f, .r = 0.15f, .vib = 26, .vdel = 0.4f, .lfo = 5}, {.w = NOI, .fix = 126, .ft = F_BP, .fc = 1500, .fk = 0.8f, .q = 9, .db = 9, .d = 0.08f, .s = 9, .r = 0.12f}),
    T(78, {.w = SIN, .rat = 2, .rm = 0.1f, .a = 0.03f, .r = 0.08f, VIB(18)}, {.w = TR4, .db = 14, .a = 0.03f, .r = 0.08f, VIB(18)}),
    T(79, {.w = SIN, .rat = 2, .rm = 0.2f, .a = 0.03f, .r = 0.1f, VIB(9)}, {.w = TRI, .db = 9, .a = 0.03f, .r = 0.1f, VIB(9)}),
    // ---- synth lead: the raw chip voices
    T(80, {.w = SQU, .r = 0.05f, VIB(10)}, {.w = SQU, .cents = 6, .db = 7, .r = 0.05f, VIB(10)}),
    T(81, {.w = SAW, .cents = -5, .r = 0.05f, VIB(8)}, {.w = SAW, .cents = 5, .db = 2, .r = 0.05f, VIB(8)}),
    T(82, {.w = TR4, .a = 0.01f, .r = 0.08f, VIB(12)}, {.w = PUL, .duty = 25, .semi = 12, .db = 14, .a = 0.02f, .r = 0.08f, VIB(12)}),
    T(83, {.w = SAW, .rat = 2, .rm = 0.7f, .r = 0.07f, VIB(8)}, {.w = PUL, .duty = 12, .semi = 12, .db = 4, .d = 0.05f, .s = 20, .sr = 30}, {.w = NOI, .fix = 126, .db = 15, .sr = 300}),
    TD(84, 14, {.w = PUL, .duty = 15, .r = 0.06f, .cents = 5, VIB(9)}, {.w = SAW, .rat = 2, .rm = 0.5f, .db = 2, .cents = -5, .r = 0.06f, VIB(9)}),
    T(85, {.w = SQU, .rat = 2.5f, .rm = 0.35f, .a = 0.02f, .r = 0.1f, .ft = F_BP, .fc = 1300, .fk = 0.4f, .q = 4, VIB(14)}, {.w = TRI, .db = 5, .a = 0.02f, .r = 0.1f, VIB(14)}),
    T(86, {.w = SAW, .r = 0.07f, .cents = 4}, {.w = PUL, .duty = 25, .semi = 7, .db = 3, .cents = -3, .r = 0.07f}),
    T(87, {.w = SAW, .cents = 5, .r = 0.06f, .fc = 3500, .fk = 0.5f, .fe = 1.5f, .fd = 0.15f, .q = 5}, {.w = SQU, .semi = -12, .db = 4, .r = 0.06f}, {.w = PUL, .duty = 20, .cents = -6, .db = 6, .r = 0.06f}),
    // ---- synth pad
    T(88, {.w = SIN, .rat = 3, .pm = 1.1f, .md = 1.5f, .ms = 0.3f, .d = 1, .s = 6, .sr = 2, .r = 1.4f, .pan = -20}, {.w = PUL, .duty = 45, .pwm = 25, .lfo = 0.4f, .cents = 6, .a = 0.4f, .r = 1.4f, .db = 6, .fc = 2000, .fk = 0.4f, .pan = 20}),
    T(89, {.w = SAW, .cents = -7, .pan = -30, .a = 0.35f, .r = 1.2f, .fc = 900, .fk = 0.4f}, {.w = PUL, .pwm = 25, .lfo = 0.35f, .cents = 7, .pan = 30, .a = 0.4f, .r = 1.2f, .fc = 900, .fk = 0.4f}, {.w = TRI, .db = 6, .a = 0.3f, .r = 1}),
    T(90, {.w = PUL, .duty = 40, .pwm = 25, .lfo = 1.1f, .cents = -8, .pan = -28, .a = 0.01f, .r = 0.6f, .fc = 3500, .fk = 0.4f, .fe = 1, .fd = 0.6f}, {.w = SAW, .cents = 8, .pan = 28, .a = 0.01f, .r = 0.6f, .fc = 3500, .fk = 0.4f, .fe = 1, .fd = 0.6f}),
    T(91, {.w = SAW, .ft = F_BP, .fc = 700, .fk = 0.2f, .q = 9, .cents = -8, .a = 0.25f, .r = 1, .pan = -28}, {.w = PUL, .duty = 25, .ft = F_BP, .fc = 1100, .fk = 0.2f, .q = 10, .cents = 8, .a = 0.3f, .r = 1, .pan = 28}, {.w = SIN, .rat = 2, .rm = 0.3f, .db = 5, .a = 0.2f, .r = 1}),
    T(92, {.w = TRI, .rat = 3, .rm = 0.6f, .a = 0.5f, .r = 1.3f, .cents = -5, .pan = -26}, {.w = SAW, .rat = 2, .rm = 0.7f, .ft = F_BP, .fc = 2500, .fk = 0.4f, .q = 9, .wah = 0.5f, .lfo = 0.3f, .a = 0.6f, .r = 1.3f, .cents = 5, .db = 3, .pan = 26}),
    T(93, {.w = TRI, .rat = 4.02f, .rm = 0.8f, .a = 0.25f, .r = 1.3f, .pan = -28}, {.w = SQU, .rat = 2.5f, .rm = 0.6f, .cents = 9, .a = 0.35f, .r = 1.3f, .db = 5, .fc = 4000, .fk = 0.4f, .pan = 28}),
    T(94, {.w = PUL, .duty = 40, .pwm = 25, .lfo = 0.4f, .cents = -9, .a = 0.3f, .r = 1.6f, .fc = 2500, .fk = 0.4f, .pan = -34}, {.w = SAW, .ft = F_BP, .fc = 1000, .fk = 0.3f, .q = 8, .cents = 9, .a = 0.5f, .r = 1.6f, .pan = 34}, {.w = SIN, .semi = 12, .db = 8, .a = 0.6f, .r = 1.6f}),
    T(95, {.w = SAW, .cents = -8, .a = 0.1f, .r = 1.3f, .fc = 1300, .fk = 0.4f, .wah = 1.4f, .lfo = 0.16f, .q = 9, .pan = -30}, {.w = PUL, .duty = 35, .pwm = 25, .lfo = 0.21f, .cents = 8, .a = 0.12f, .r = 1.3f, .fc = 1300, .fk = 0.4f, .wah = 1.4f, .q = 9, .pan = 30}),
    // ---- synth effects
    T(96, {.w = TRI, .rat = 4, .rm = 0.6f, .d = 0.1f, .s = 8, .sr = 12, .r = 1.2f, .pan = -24}, {.w = PUL, .duty = 25, .semi = 12, .dl = 0.09f, .db = 9, .d = 0.05f, .s = 10, .sr = 25, .r = 0.8f, .pan = 34}, {.w = PUL, .pwm = 25, .lfo = 0.4f, .db = 9, .a = 0.5f, .r = 1.2f, .cents = 5}),
    T(97, {.w = PUL, .pwm = 30, .lfo = 0.3f, .cents = -8, .a = 0.6f, .r = 1.4f, .fc = 2200, .fk = 0.4f, .pan = -30}, {.w = SAW, .semi = 7, .cents = 6, .db = 4, .a = 0.9f, .r = 1.4f, .fc = 1800, .fk = 0.4f, .pan = 30}, {.w = TRI, .db = 4, .a = 0.4f, .r = 1.2f}),
    T(98, {.w = SIN, .rat = 3.5f, .pm = 1.3f, .md = 0.3f, .ms = 0.1f, .d = 0.2f, .s = 6, .sr = 9, .r = 1.3f}, {.w = SIN, .semi = 12, .rat = 2.76f, .rm = 0.8f, .db = 6, .cents = 7, .d = 0.15f, .s = 9, .sr = 14, .r = 1.1f}),
    T(99, {.w = TRI, .rat = 2, .rm = 0.4f, .md = 0.2f, PLUCK(0.2f, 10), .r = 1.2f}, {.w = PUL, .pwm = 30, .lfo = 0.4f, .cents = 7, .db = 5, .a = 0.35f, .r = 1.3f, .fc = 1500, .fk = 0.4f}),
    T(100, {.w = SAW, .rat = 3, .rm = 0.7f, .d = 0.3f, .s = 7, .sr = 3, .r = 1.2f, .cents = -6, .pan = -26}, {.w = SIN, .rat = 5, .pm = 0.9f, .semi = 12, .db = 5, .d = 0.3f, .s = 7, .sr = 3, .r = 1.2f, .cents = 6, .pan = 26}),
    T(101, {.w = TRI, .rat = 1.5f, .pm = 1.6f, .a = 0.6f, .r = 1.4f, .vib = 20, .lfo = 3}, {.w = PUL, .duty = 20, .ft = F_BP, .fc = 900, .wah = 1.5f, .lfo = 0.4f, .q = 10, .a = 0.7f, .r = 1.4f, .cents = 9}),
    T(102, {.w = PUL, .duty = 25, .d = 0.15f, .s = 9, .sr = 18, .r = 0.4f}, {.w = PUL, .duty = 25, .dl = 0.18f, .db = 7, .d = 0.15f, .s = 9, .sr = 18, .r = 0.4f, .pan = -40}, {.w = PUL, .duty = 25, .dl = 0.36f, .db = 13, .d = 0.15f, .s = 9, .sr = 18, .r = 0.4f, .pan = 40}),
    T(103, {.w = SAW, .rat = 1.5f, .rm = 0.8f, .fc = 2500, .fk = 0.4f, .wah = 1.2f, .lfo = 0.5f, .q = 8, .a = 0.05f, .r = 0.9f, .cents = -8}, {.w = PUL, .duty = 40, .pwm = 25, .lfo = 0.6f, .cents = 8, .a = 0.05f, .r = 0.9f, .db = 2}),
    // ---- ethnic
    T(104, {.w = SAW, .rat = 3, .rm = 0.5f, .fc = 3500, .fk = 0.4f, .wah = 0.3f, .lfo = 2.5f, .q = 8, .pe = 0.35f, .pt = 0.06f, PLUCK(0.2f, 11), .r = 0.3f}, {.w = PUL, .duty = 8, .cents = 7, .db = 7, PLUCK(0.2f, 11), .r = 0.3f}),
    T(105, {.w = PUL, .duty = 20, .rat = 2, .rm = 0.4f, .md = 0.05f, .d = 0.1f, .s = 8, .sr = 30, .ks = 0.7f, .r = 0.15f}, {.w = TRI, .db = 3, .d = 0.1f, .s = 8, .sr = 28, .ks = 0.7f, .r = 0.15f}),
    T(106, {.w = PUL, .duty = 12, .rat = 4, .rm = 0.5f, .md = 0.04f, .ms = 0.2f, .pe = 0.4f, .pt = 0.03f, .d = 0.1f, .s = 7, .sr = 30, .ks = 0.6f, .r = 0.15f}, {.w = NOI, .fix = 122, .db = 14, .sr = 400}),
    T(107, {.w = PUL, .duty = 25, .rat = 4, .rm = 0.5f, .md = 0.08f, .ms = 0.1f, .pe = 0.25f, .pt = 0.04f, PLUCK(0.2f, 14), .r = 0.5f, .fc = 5000, .fk = 0.4f}, {.w = TRI, .db = 5, PLUCK(0.2f, 13), .r = 0.5f}),
    T(108, {.w = SIN, .rat = 5.4f, .pm = 0.8f, .md = 0.05f, .d = 0.15f, .s = 8, .sr = 30, .ks = 0.7f, .r = 0.4f}, {.w = SQU, .db = 18, .d = 0.05f, .s = 10, .sr = 50, .r = 0.2f}),
    T(109, {.w = PUL, .duty = 12, .a = 0.03f, .r = 0.06f}, {.w = SAW, .rat = 3, .rm = 0.6f, .db = 3, .cents = 5, .a = 0.03f, .r = 0.06f}, {.w = PUL, .duty = 25, .fix = 46, .db = 10, .a = 0.05f, .r = 0.06f}),
    T(110, {.w = SAW, .rat = 2, .rm = 0.4f, .a = 0.03f, .r = 0.12f, .fc = 4500, .fk = 0.3f, .q = 3, VIB(18)}, {.w = PUL, .duty = 15, .db = 5, .a = 0.03f, .r = 0.12f, VIB(18)}),
    T(111, {.w = PUL, .duty = 10, .rat = 2, .rm = 0.3f, .a = 0.02f, .pe = -0.5f, .pt = 0.04f, .r = 0.08f, VIB(20)}, {.w = SAW, .db = 6, .a = 0.03f, .cents = 6, .r = 0.08f, VIB(20)}),
    // ---- percussive
    T(112, {.w = SIN, .rat = 2.76f, .rm = 0.5f, .d = 0.1f, .s = 6, .sr = 22, .r = 0.9f}, {.w = SIN, .semi = 12, .rat = 2.7f, .pm = 1, .db = 7, .cents = 14, .sr = 40, .r = 0.6f}),
    T(113, {.w = SQU, .rat = 1.48f, .rm = 0.7f, .mw = SQU, .d = 0.04f, .s = 8, .sr = 60, .r = 0.3f, .ft = F_BP, .fc = 1600, .fk = 0.9f, .q = 4}),
    T(114, {.w = SIN, .rat = 2, .pm = 1.4f, .md = 0.15f, .ms = 0.25f, .d = 0.15f, .s = 6, .sr = 24, .r = 0.4f, .pe = 0.2f, .pt = 0.03f}, {.w = TRI, .rat = 3, .rm = 0.8f, .cents = 9, .db = 7, .sr = 40, .r = 0.3f}),
    T(115, {.w = TRI, .rat = 2.7f, .rm = 0.6f, .pe = 3, .pt = 0.008f, .sr = 260, .oneshot = 1}, {.w = NOI, .fix = 122, .db = 15, .sr = 900, .oneshot = 1}),
    T(116, {.w = TRI, .semi = -12, .pe = 9, .pt = 0.045f, .d = 0.2f, .s = 6, .sr = 50, .oneshot = 1}, {.w = NOI, .fix = 105, .db = 9, .fc = 900, .sr = 160, .oneshot = 1}),
    T(117, {.w = TRI, .pe = 7, .pt = 0.07f, .sr = 55, .oneshot = 1}, {.w = NOI, .fix = 115, .db = 14, .fc = 2500, .sr = 300, .oneshot = 1}),
    T(118, {.w = SQU, .pe = 14, .pt = 0.09f, .sr = 60, .fc = 1800, .fk = 0.5f, .oneshot = 1}, {.w = NOI, .fix = 122, .db = 10, .sr = 160, .oneshot = 1}),
    T(119, {.w = NOI, .fix = 137, .ft = F_HP, .fc = 3500, .a = 1.4f, .sr = 700}, {.w = SQU, .mw = SQU, .fix = 90, .rat = 1.483f, .rm = 1, .ft = F_HP, .fc = 6000, .db = 6, .a = 1.4f, .sr = 700}),
    // ---- sound effects
    T(120, {.w = NOI, .fix = 126, .ft = F_BP, .fc = 2500, .fk = 0.5f, .fe = 1.2f, .fd = 0.05f, .q = 12, .a = 0.01f, .sr = 180, .oneshot = 1}, {.w = SAW, .rat = 3.3f, .rm = 1, .pe = 12, .pt = 0.05f, .db = 12, .sr = 240, .oneshot = 1}),
    T(121, {.w = NOI, .fix = 130, .ft = F_BP, .fc = 2800, .fk = 0.4f, .q = 4, .a = 0.08f, .sr = 50, .r = 0.3f}),
    T(122, {.w = NOI, .fix = 126, .fc = 900, .wah = 1.3f, .lfo = 0.14f, .trem = 14, .a = 0.8f, .r = 2, .pan = -30}, {.w = NOI, .fix = 130, .ft = F_BP, .fc = 2500, .wah = 1, .lfo = 0.11f, .trem = 16, .db = 6, .a = 1, .r = 2, .pan = 30}),
    T(123, {.w = SIN, .fix = 101, .vib = 900, .lfo = 8, .trem = 24, .a = 0.02f, .r = 0.1f}, {.w = SIN, .fix = 106, .vib = 500, .lfo = 11, .trem = 30, .db = 4, .a = 0.02f, .r = 0.1f, .dl = 0.13f, .pan = 25}),
    T(124, {.w = SIN, .fix = 88, .rat = 1.24f, .rm = 0.6f, .trem = 50, .lfo = 20, .r = 0.1f}, {.w = PUL, .duty = 25, .fix = 84, .db = 10, .trem = 50, .lfo = 20, .r = 0.1f}),
    T(125, {.w = NOI, .fix = 108, .fc = 900, .trem = 26, .lfo = 11, .a = 0.4f, .r = 1}, {.w = SAW, .fix = 31, .fc = 500, .trem = 18, .lfo = 11, .db = 3, .a = 0.4f, .r = 1}),
    T(126, {.w = NOI, .fix = 130, .ft = F_BP, .fc = 1500, .q = 2, .trem = 6, .lfo = 13, .a = 0.3f, .r = 1.2f, .pan = -30}, {.w = NOI, .fix = 127, .ft = F_BP, .fc = 2300, .q = 2, .trem = 8, .lfo = 17, .a = 0.4f, .r = 1.2f, .pan = 30}),
    T(127, {.w = NOI, .fix = 122, .fc = 5000, .fe = 1, .fd = 0.1f, .d = 0.08f, .s = 8, .sr = 60, .oneshot = 1}, {.w = TRI, .fix = 40, .pe = 24, .pt = 0.04f, .sr = 120, .oneshot = 1}),

    // ---- GS variations
    V(8, 0, {.w = SIN, .rat = 1, .pm = 1.2f, .md = 0.6f, .ms = 0.2f, .cents = -4, KEYS(9), .pan = -25, .vs = 0.8f}, {.w = SIN, .rat = 1, .pm = 1.7f, .md = 0.4f, .ms = 0.2f, .cents = 4, KEYS(9), .pan = 25, .vs = 0.8f}),
    V(8, 4, {.w = SIN, .rat = 1, .pm = 0.9f, .md = 1.2f, .ms = 0.4f, .cents = -8, .pan = -30, KEYS(6), .vs = 1}, {.w = SIN, .rat = 1, .pm = 0.9f, .md = 1.2f, .ms = 0.4f, .cents = 8, .pan = 30, KEYS(6), .vs = 1}),
    V(16, 4, {.w = SIN, .rat = 1, .pm = 2, .md = 0.6f, .ms = 0.35f, KEYS(7), .vs = 1}, {.w = SIN, .rat = 14, .pm = 1.2f, .md = 0.1f, .db = 7, .sr = 50, .vs = 1}),
    V(8, 5, {.w = SIN, .rat = 2, .pm = 1.3f, .md = 0.9f, .ms = 0.35f, .cents = 9, .pan = 30, KEYS(6), .vs = 1}, {.w = SIN, .rat = 7, .pm = 1.1f, .md = 0.2f, .cents = -9, .pan = -30, .db = 2, KEYS(8), .vs = 1}),
    V(8, 6, {.w = PUL, .duty = 12, .cents = -6, .d = 0.15f, .s = 6, .sr = 12, .r = 0.12f, .pan = -20}, {.w = PUL, .duty = 18, .cents = 6, .d = 0.15f, .s = 6, .sr = 12, .r = 0.12f, .pan = 20}),
    V(24, 6, {.w = PUL, .duty = 12, .d = 0.15f, .s = 6, .sr = 12, .r = 0.3f}, {.w = PUL, .duty = 25, .db = 14, .dl = 0.12f, .sr = 40}),
    V(8, 14, {.w = SIN, .rat = 2.4f, .pm = 2.2f, .md = 1.5f, .ms = 0.3f, .d = 0.5f, .s = 6, .sr = 6, .r = 2.5f}, {.w = SIN, .semi = -12, .rat = 1.19f, .rm = 0.6f, .db = 3, .sr = 7, .r = 2.5f}),
    V(9, 14, {.w = SIN, .rat = 2.76f, .pm = 1.8f, .md = 1, .ms = 0.3f, .d = 0.5f, .s = 6, .sr = 8, .r = 2}, {.w = SIN, .rat = 5.4f, .rm = 0.9f, .db = 8, .sr = 14, .r = 1.6f}),
    V(8, 16, {.w = SIN, .rat = 3, .rm = 0.6f, .cents = -5, .vib = 6, .lfo = 6.5f, .r = 0.06f, .pan = -20}, {.w = SIN, .rat = 3, .rm = 0.6f, .cents = 5, .vib = 6, .lfo = 6.1f, .r = 0.06f, .pan = 20}, {.w = SIN, .semi = -12, .db = 12, .r = 0.06f}),
    V(16, 16, {.w = SQU, .r = 0.05f, .fc = 5000, .fk = 0.4f}, {.w = TRI, .semi = 12, .db = 5, .r = 0.05f}),
    V(8, 17, {.w = SIN, .rat = 3, .rm = 0.5f, .cents = 6, .r = 0.06f}, {.w = SIN, .semi = 12, .db = 0, .d = 0.25f, .s = 30, .sr = 100}, {.w = SIN, .semi = -12, .cents = -5, .db = 13, .r = 0.06f}),
    V(8, 19, {.w = SQU, .cents = -6, .a = 0.05f, .r = 0.6f, .pan = -30}, {.w = TRI, .cents = 6, .semi = -12, .db = 6, .a = 0.06f, .r = 0.6f, .pan = 30}),
    V(16, 19, {.w = SAW, .rat = 2, .rm = 0.3f, .a = 0.05f, .r = 0.8f}, {.w = SQU, .semi = -12, .db = 6, .a = 0.05f, .r = 0.8f}, {.w = SQU, .semi = 19, .db = 9, .a = 0.04f, .r = 0.6f}),
    V(8, 21, {.w = SAW, .rat = 2, .rm = 0.4f, .a = 0.04f, .r = 0.1f}, {.w = SQU, .db = 7, .a = 0.04f, .r = 0.1f}),
    V(8, 24, {.w = TRI, .rat = 3, .rm = 0.4f, .md = 0.15f, .ms = 0.2f, PLUCK(0.15f, 18), .r = 0.12f}, {.w = PUL, .duty = 15, .db = 10, .sr = 60}),
    V(16, 24, {.w = TRI, .rat = 2, .rm = 0.5f, .md = 0.2f, .ms = 0.2f, PLUCK(0.2f, 12), .r = 0.15f}, {.w = TRI, .semi = 12, .db = 10, .cents = 5, PLUCK(0.15f, 16), .r = 0.15f}),
    V(8, 25, {.w = PUL, .duty = 15, .cents = -6, PLUCK(0.25f, 12), .r = 0.2f, .pan = -28}, {.w = TRI, .semi = 12, .cents = 7, .db = 3, PLUCK(0.2f, 14), .r = 0.2f, .pan = 28}, {.w = TRI, .db = 2, PLUCK(0.25f, 12), .r = 0.15f}),
    V(16, 25, {.w = PUL, .duty = 20, .rat = 2, .rm = 0.4f, .md = 0.05f, .d = 0.1f, .s = 8, .sr = 26, .ks = 0.7f, .r = 0.12f}, {.w = SAW, .semi = 12, .db = 11, .sr = 40}),
    V(8, 26, {.w = TRI, .rat = 1, .pm = 0.4f, .sr = 6, .a = 0.02f, .r = 0.12f, VIB(9)}),
    V(8, 27, {.w = PUL, .duty = 35, .cents = -8, .pan = -30, .fc = 3000, .fk = 0.5f, PLUCK(0.3f, 10), .r = 0.15f}, {.w = PUL, .duty = 25, .cents = 8, .pan = 30, .fc = 3000, .fk = 0.5f, PLUCK(0.3f, 10), .r = 0.15f}),
    V(8, 28, {.w = PUL, .duty = 20, .fc = 1500, .fk = 0.5f, .fe = 2.5f, .fd = 0.05f, .q = 10, .d = 0.08f, .s = 12, .sr = 80}, {.w = SAW, .db = 5, .sr = 120}),
    VD(16, 28, 18, {.w = SAW, .fc = 1200, .fk = 0.4f, .fe = 1.5f, .fd = 0.05f, .d = 0.12f, .s = 9, .sr = 60}, {.w = SQU, .semi = -12, .db = 16, .d = 0.1f, .s = 9, .sr = 70}),
    VD(8, 30, 34, {.w = SAW, .cents = 6, .sr = 1, .r = 0.2f, .a = 0.01f, VIB(12)}, {.w = SQU, .cents = -6, .semi = 12, .db = 7, .sr = 0, .a = 0.5f, .r = 0.3f, VIB(12)}),
    V(8, 31, {.w = SIN, .semi = 19, .sr = 5, .a = 0.03f, .r = 0.4f, VIB(14)}, {.w = PUL, .duty = 25, .semi = 12, .db = 12, .a = 0.05f, .sr = 5, .r = 0.4f, VIB(14)}),
    V(1, 38, {.w = SAW, .fc = 500, .fk = 0.4f, .fe = 2.8f, .fd = 0.1f, .q = 10, .sr = 6, .r = 0.05f}, {.w = SQU, .semi = -12, .db = 13, .sr = 6, .r = 0.05f}),
    V(8, 38, {.w = SAW, .fc = 350, .fk = 0.4f, .fe = 3.2f, .fd = 0.14f, .q = 18, .sr = 6, .r = 0.04f}),
    V(9, 38, {.w = SQU, .fc = 500, .fk = 0.4f, .fe = 2.5f, .fd = 0.08f, .q = 14, .sr = 10, .r = 0.05f}, {.w = TR4, .db = 3, .sr = 8, .r = 0.05f}),
    V(8, 39, {.w = SQU, .rat = 0.5f, .rm = 0.5f, .d = 0.15f, .s = 5, .sr = 8, .r = 0.05f}, {.w = TRI, .db = 1, .sr = 8, .r = 0.05f}),
    V(16, 39, {.w = SIN, .rat = 1, .pm = 2.4f, .md = 0.12f, .ms = 0.15f, .sr = 9, .r = 0.05f}, {.w = SIN, .db = 4, .sr = 8, .r = 0.05f}),
    V(8, 40, {.w = SAW, .rat = 2, .rm = 0.25f, .a = 0.12f, .r = 0.3f, .fc = 3000, .fk = 0.4f, VIB(16)}),
    V(8, 48, {.w = SAW, .cents = -9, .pan = -30, .a = 0.06f, .r = 0.4f, .fc = 5000, .fk = 0.4f}, {.w = PUL, .duty = 35, .cents = 9, .pan = 30, .a = 0.07f, .r = 0.4f}, {.w = SAW, .semi = 12, .db = 7, .a = 0.05f, .r = 0.35f}),
    V(8, 50, {.w = SAW, .cents = -11, .pan = -34, .a = 0.03f, .r = 0.4f}, {.w = SAW, .cents = 11, .pan = 34, .a = 0.03f, .r = 0.4f}, {.w = SAW, .semi = 12, .db = 5, .a = 0.03f, .r = 0.4f}),
    V(8, 61, {.w = SAW, .cents = -10, .pan = -26, .a = 0.02f, .fc = 3500, .fk = 0.4f, .fe = 1, .fd = 0.12f, .r = 0.12f}, {.w = SAW, .cents = 10, .pan = 26, .a = 0.02f, .fc = 3500, .fk = 0.4f, .fe = 1, .fd = 0.12f, .r = 0.12f}, {.w = PUL, .duty = 25, .semi = -12, .db = 6, .a = 0.03f, .fc = 2500, .fk = 0.4f, .r = 0.12f}),
    V(8, 62, {.w = SQU, .cents = -8, .fc = 1500, .fk = 0.4f, .fe = 2.2f, .fd = 0.2f, .q = 6, .r = 0.12f}, {.w = SAW, .cents = 8, .fc = 1500, .fk = 0.4f, .fe = 2.2f, .fd = 0.2f, .q = 6, .r = 0.12f}),
    V(8, 63, {.w = SAW, .cents = -9, .a = 0.08f, .fc = 1200, .fk = 0.4f, .fe = 1, .fd = 0.5f, .r = 0.4f, .pan = -20}, {.w = SAW, .cents = 9, .a = 0.08f, .fc = 1200, .fk = 0.4f, .fe = 1, .fd = 0.5f, .r = 0.4f, .pan = 20}),
    V(1, 80, {.w = SQU, .r = 0.03f}),
    V(2, 80, {.w = PUL, .duty = 25, .r = 0.03f}),
    V(3, 80, {.w = PUL, .duty = 12, .r = 0.03f}),
    V(4, 80, {.w = TR4, .r = 0.03f}),
    V(5, 80, {.w = NO2, .semi = 36, .r = 0.03f}),
    V(6, 80, {.w = PUL, .duty = 25, .d = 0.12f, .s = 8, .sr = 12, .r = 0.05f}, {.w = PUL, .duty = 25, .semi = 12, .db = 12, .d = 0.04f, .s = 30, .sr = 200}),
    V(8, 80, {.w = SIN, .r = 0.05f, VIB(10)}),
    V(1, 81, {.w = SAW, .r = 0.03f}),
    V(8, 81, {.w = SAW, .cents = -10, .pan = -24, .r = 0.07f}, {.w = SAW, .cents = 10, .pan = 24, .r = 0.07f}, {.w = PUL, .duty = 25, .db = 4, .r = 0.07f}),
    V(8, 98, {.w = SIN, .rat = 7, .pm = 0.8f, .md = 0.2f, .d = 0.15f, .s = 8, .sr = 12, .r = 1}, {.w = PUL, .duty = 12, .semi = 24, .db = 18, .sr = 30, .r = 0.6f}),
    V(8, 102, {.w = SQU, .d = 0.1f, .s = 10, .sr = 24, .r = 0.3f}, {.w = SQU, .dl = 0.12f, .db = 6, .d = 0.1f, .s = 10, .sr = 24, .r = 0.3f, .pan = -45}, {.w = SQU, .dl = 0.24f, .db = 12, .d = 0.1f, .s = 10, .sr = 24, .r = 0.3f, .pan = 45}),
    V(8, 107, {.w = TRI, .rat = 2, .rm = 0.6f, .md = 0.08f, .pe = 0.3f, .pt = 0.05f, PLUCK(0.2f, 13), .r = 0.4f}, {.w = PUL, .duty = 10, .db = 9, .sr = 40}),
    V(8, 115, {.w = SQU, .rat = 2.4f, .rm = 0.5f, .sr = 300, .oneshot = 1, .ft = F_BP, .fc = 1300, .fk = 0.7f, .q = 6}),
    V(8, 116, {.w = SIN, .semi = -12, .pe = 12, .pt = 0.06f, .d = 0.3f, .s = 6, .sr = 35, .oneshot = 1}, {.w = NOI, .fix = 100, .db = 8, .fc = 600, .sr = 120, .oneshot = 1}),
    V(8, 118, {.w = SIN, .pe = 10, .pt = 0.1f, .sr = 38, .oneshot = 1}, {.w = SQU, .rat = 1.7f, .rm = 1, .db = 14, .sr = 260, .oneshot = 1}),
    V(1, 122, {.w = NOI, .fix = 134, .ft = F_HP, .fc = 2500, .trem = 3, .lfo = 9, .a = 0.3f, .r = 1}),               // rain
    V(2, 122, {.w = NOI, .fix = 110, .fc = 400, .fe = 2, .fd = 0.4f, .trem = 8, .lfo = 6, .sr = 14, .r = 2}),          // thunder
    V(3, 122, {.w = NOI, .fix = 126, .ft = F_BP, .fc = 700, .wah = 0.8f, .lfo = 0.23f, .q = 14, .a = 0.6f, .r = 1.5f}),  // wind
    V(5, 122, {.w = SIN, .fix = 74, .wah = 1, .vib = 700, .lfo = 7, .trem = 12, .r = 0.3f}),                            // bubble
    V(1, 124, {.w = SQU, .fix = 81, .rat = 1.2f, .rm = 0.5f, .trem = 40, .lfo = 14, .r = 0.05f}),
    V(1, 125, {.w = SAW, .fix = 38, .rat = 0.5f, .rm = 0.5f, .vib = 60, .lfo = 0.8f, .fc = 900, .a = 0.2f, .r = 0.5f}),   // engine
    V(5, 125, {.w = PUL, .duty = 30, .fix = 77, .vib = 350, .lfo = 0.4f, .a = 0.1f, .r = 0.2f}),                          // siren
    V(1, 127, {.w = NOI, .fix = 122, .fc = 4000, .d = 0.03f, .s = 10, .sr = 110, .trem = 30, .lfo = 13, .r = 0.1f}),      // machine gun
    V(2, 127, {.w = PUL, .duty = 25, .fix = 60, .pe = 40, .pt = 0.12f, .sr = 90, .oneshot = 1}),                          // laser gun
    V(3, 127, {.w = NOI, .fix = 104, .fc = 1500, .fe = 1.5f, .fd = 0.3f, .sr = 20, .oneshot = 1}, {.w = TRI, .fix = 26, .pe = 20, .pt = 0.1f, .sr = 30, .oneshot = 1}), // explosion

    // ---- bank 96: one ring modulated voice per tone. The depth moves after the attack (md, ms), so the metal fades into the plain wave or stays as its colour.
    // piano
    V(96, 0, {.w = TRI, .rat = 2, .rm = 0.7f, .md = 0.35f, .ms = 0.3f, KEYS(10), .vs = 0.7f}), V(96, 1, {.w = TRI, .rat = 4, .rm = 0.6f, .md = 0.5f, .ms = 0.3f, KEYS(10), .vs = 0.7f}),
    V(96, 2, {.w = PUL, .duty = 40, .rat = 2, .rm = 0.5f, .md = 0.25f, .ms = 0.2f, KEYS(9), .vs = 0.7f}), V(96, 3, {.w = TRI, .rat = 2.012f, .rm = 0.8f, .ms = 1, KEYS(11), .vs = 0.6f}),
    V(96, 4, {.w = SIN, .rat = 6, .rm = 0.55f, .md = 0.3f, .ms = 0.15f, KEYS(6), .vs = 1}), V(96, 5, {.w = SIN, .rat = 9, .rm = 0.5f, .md = 0.18f, .ms = 0.2f, KEYS(7), .vs = 1}),
    V(96, 6, {.w = PUL, .duty = 15, .rat = 3, .rm = 0.35f, .md = 0.1f, .ms = 0.4f, .d = 0.18f, .s = 7, .sr = 13, .ks = 0.7f, .r = 0.1f}), V(96, 7, {.w = SQU, .mw = SQU, .rat = 4, .rm = 0.45f, .md = 0.07f, .ms = 0.3f, .d = 0.15f, .s = 8, .sr = 20, .ks = 0.6f, .r = 0.06f}),
    // chromatic percussion
    V(96, 8, {.w = SIN, .rat = 5, .rm = 0.6f, .md = 0.08f, .ms = 0.2f, .d = 0.25f, .s = 9, .sr = 24, .r = 0.6f}), V(96, 9, {.w = SIN, .rat = 5.42f, .rm = 0.45f, .md = 0.15f, .ms = 0.3f, .d = 0.3f, .s = 7, .sr = 17, .r = 1}),
    V(96, 10, {.w = TRI, .rat = 6.03f, .rm = 0.4f, .md = 0.12f, .ms = 0.25f, .d = 0.2f, .s = 8, .sr = 20, .r = 0.8f}), V(96, 11, {.w = SIN, .rat = 5, .rm = 0.35f, .md = 0.2f, .ms = 0.25f, .sr = 10, .r = 0.8f, .trem = 5, .lfo = 4.8f}),
    V(96, 12, {.w = SIN, .rat = 5, .rm = 0.7f, .md = 0.025f, .d = 0.1f, .s = 9, .sr = 55, .ks = 1, .r = 0.3f}), V(96, 13, {.w = TRI, .rat = 7, .rm = 0.7f, .md = 0.02f, .d = 0.05f, .s = 9, .sr = 90, .ks = 0.8f, .r = 0.2f}),
    V(96, 14, {.w = SIN, .rat = 1.72f, .rm = 0.75f, .md = 1.5f, .ms = 0.4f, .d = 0.5f, .s = 6, .sr = 8, .r = 1.8f}), V(96, 15, {.w = SAW, .rat = 2.02f, .rm = 0.7f, .md = 0.2f, .ms = 0.5f, PLUCK(0.15f, 16), .r = 0.5f}),
    // organ
    V(96, 16, {.w = SIN, .rat = 4, .rm = 0.6f, .a = 0.004f, .r = 0.05f}), V(96, 17, {.w = SIN, .rat = 5, .rm = 0.8f, .md = 0.09f, .ms = 0.35f, .a = 0.003f, .r = 0.05f}),
    V(96, 18, {.w = TRI, .rat = 2, .rm = 0.75f, .a = 0.004f, .r = 0.05f, .vib = 9, .lfo = 6.6f, .trem = 2}), V(96, 19, {.w = SQU, .rat = 4, .rm = 0.4f, .a = 0.06f, .r = 0.7f}),
    V(96, 20, {.w = PUL, .duty = 35, .rat = 2, .rm = 0.55f, .a = 0.06f, .r = 0.12f}), V(96, 21, {.w = PUL, .duty = 25, .rat = 2.008f, .rm = 0.6f, .a = 0.04f, .r = 0.1f}),
    V(96, 22, {.w = SQU, .rat = 2, .rm = 0.35f, .a = 0.05f, .r = 0.09f, VIB(15)}), V(96, 23, {.w = PUL, .duty = 30, .rat = 4.01f, .rm = 0.45f, .a = 0.035f, .r = 0.1f, .trem = 2, .lfo = 5}),
    // guitar
    V(96, 24, {.w = TRI, .rat = 3, .rm = 0.55f, .md = 0.07f, .ms = 0.15f, PLUCK(0.18f, 15), .r = 0.14f}), V(96, 25, {.w = SAW, .rat = 3, .rm = 0.5f, .md = 0.12f, .ms = 0.25f, PLUCK(0.2f, 13), .r = 0.14f}),
    V(96, 26, {.w = SIN, .rat = 2, .rm = 0.5f, .md = 0.15f, .ms = 0.3f, PLUCK(0.3f, 12), .r = 0.12f}), V(96, 27, {.w = PUL, .duty = 30, .rat = 2, .rm = 0.6f, .md = 0.3f, .ms = 0.4f, PLUCK(0.3f, 11), .r = 0.12f}),
    V(96, 28, {.w = PUL, .duty = 30, .rat = 2, .rm = 0.7f, .md = 0.03f, .d = 0.05f, .s = 14, .sr = 120, .r = 0.05f}), VD(96, 29, 16, {.w = PUL, .duty = 35, .rat = 2, .rm = 0.5f, .d = 0.3f, .s = 3, .sr = 4, .r = 0.1f, VIB(7)}),
    VD(96, 30, 26, {.w = SAW, .rat = 0.5f, .rm = 0.45f, .sr = 3, .r = 0.1f, VIB(7)}), V(96, 31, {.w = SIN, .semi = 12, .rat = 2, .rm = 0.6f, .md = 0.4f, .ms = 0.2f, .sr = 10, .r = 0.5f}),
    // bass
    V(96, 32, {.w = TRI, .rat = 2, .rm = 0.7f, .md = 0.06f, .ms = 0.1f, .d = 0.2f, .s = 5, .sr = 13, .r = 0.08f}), V(96, 33, {.w = TR4, .rat = 2, .rm = 0.5f, .md = 0.15f, .ms = 0.2f, .d = 0.25f, .s = 5, .sr = 8, .r = 0.07f}),
    V(96, 34, {.w = PUL, .duty = 30, .rat = 4, .rm = 0.6f, .md = 0.05f, .ms = 0.15f, .d = 0.2f, .s = 5, .sr = 9, .r = 0.07f}), V(96, 35, {.w = TRI, .rat = 2, .rm = 0.45f, .a = 0.02f, .sr = 6, .r = 0.1f, VIB(12)}),
    V(96, 36, {.w = SAW, .rat = 6, .rm = 0.8f, .md = 0.035f, .ms = 0.1f, .d = 0.12f, .s = 7, .sr = 13, .r = 0.05f, .vs = 0.7f}), V(96, 37, {.w = SQU, .rat = 8, .rm = 0.75f, .md = 0.03f, .ms = 0.12f, .d = 0.1f, .s = 6, .sr = 13, .r = 0.05f, .vs = 0.7f}),
    V(96, 38, {.w = SQU, .rat = 2, .rm = 0.85f, .md = 0.12f, .ms = 0.15f, .d = 0.25f, .s = 4, .sr = 6, .r = 0.05f}), V(96, 39, {.w = SAW, .mw = SQU, .rat = 0.5f, .rm = 0.3f, .d = 0.2f, .s = 4, .sr = 7, .r = 0.05f}),
    // strings
    V(96, 40, {.w = SAW, .rat = 4, .rm = 0.3f, BOW, VIB(17), .lfo = 5.9f}), V(96, 41, {.w = SAW, .rat = 2, .rm = 0.45f, BOW, VIB(14)}),
    V(96, 42, {.w = PUL, .duty = 30, .rat = 2, .rm = 0.4f, .a = 0.07f, .r = 0.25f, VIB(12)}), V(96, 43, {.w = PUL, .duty = 40, .rat = 2, .rm = 0.3f, .a = 0.09f, .r = 0.25f, VIB(7)}),
    V(96, 44, {.w = SAW, .rat = 2.015f, .rm = 0.5f, .trem = 9, .lfo = 11.5f, BOW}), V(96, 45, {.w = SAW, .rat = 2, .rm = 0.7f, .md = 0.04f, .ms = 0.1f, .d = 0.07f, .s = 10, .sr = 60, .ks = 0.8f, .r = 0.25f}),
    V(96, 46, {.w = TRI, .rat = 2, .rm = 0.6f, .md = 0.12f, .ms = 0.15f, .d = 0.3f, .s = 8, .sr = 13, .ks = 0.8f, .r = 1}), V(96, 47, {.w = SIN, .rat = 1.51f, .rm = 0.6f, .md = 0.25f, .ms = 0.2f, .pe = 1, .pt = 0.04f, .d = 0.3f, .s = 6, .sr = 20, .r = 0.9f}),
    // ensemble
    V(96, 48, {.w = SAW, .rat = 2.006f, .rm = 0.5f, .a = 0.08f, .r = 0.35f}), V(96, 49, {.w = SAW, .rat = 4.007f, .rm = 0.4f, .a = 0.22f, .r = 0.6f}),
    V(96, 50, {.w = PUL, .pwm = 28, .lfo = 0.8f, .rat = 2.007f, .rm = 0.5f, .a = 0.05f, .r = 0.4f}), V(96, 51, {.w = PUL, .pwm = 33, .lfo = 0.45f, .rat = 4.01f, .rm = 0.5f, .a = 0.14f, .r = 0.8f}),
    V(96, 52, {.w = TRI, .rat = 4.008f, .rm = 0.45f, .a = 0.1f, .r = 0.35f, VIB(10)}), V(96, 53, {.w = SIN, .rat = 2, .rm = 0.55f, .a = 0.06f, .r = 0.2f, VIB(11)}),
    V(96, 54, {.w = SQU, .rat = 6, .rm = 0.35f, .md = 0.2f, .ms = 0.5f, .a = 0.03f, .r = 0.2f, VIB(13)}), V(96, 55, {.w = SAW, .rat = 0.5f, .rm = 0.6f, .pe = 1.5f, .pt = 0.03f, .d = 0.1f, .s = 5, .sr = 45, .r = 0.3f}),
    // brass
    V(96, 56, {.w = SAW, .rat = 2, .rm = 0.7f, .md = 0.1f, .ms = 0.5f, .a = 0.02f, .r = 0.09f, VIB(9)}), V(96, 57, {.w = SAW, .rat = 2, .rm = 0.55f, .md = 0.15f, .ms = 0.4f, .a = 0.035f, .r = 0.1f, VIB(7)}),
    V(96, 58, {.w = PUL, .duty = 40, .rat = 2, .rm = 0.4f, .md = 0.1f, .ms = 0.3f, .a = 0.03f, .r = 0.1f}), V(96, 59, {.w = PUL, .duty = 12, .rat = 5, .rm = 0.4f, .a = 0.02f, .r = 0.07f, VIB(9)}),
    V(96, 60, {.w = TRI, .rat = 2, .rm = 0.6f, .a = 0.05f, .r = 0.18f}), V(96, 61, {.w = SAW, .rat = 2.009f, .rm = 0.6f, .md = 0.2f, .ms = 0.6f, .a = 0.02f, .r = 0.12f}),
    V(96, 62, {.w = SAW, .rat = 4.01f, .rm = 0.7f, .md = 0.3f, .ms = 0.35f, .a = 0.01f, .r = 0.15f}), V(96, 63, {.w = PUL, .pwm = 22, .lfo = 0.7f, .rat = 2.005f, .rm = 0.6f, .md = 0.5f, .ms = 0.4f, .a = 0.04f, .r = 0.25f}),
    // reed
    V(96, 64, {.w = PUL, .duty = 35, .rat = 2, .rm = 0.45f, .a = 0.025f, .r = 0.08f, VIB(14)}), V(96, 65, {.w = PUL, .duty = 30, .rat = 4, .rm = 0.4f, .md = 0.06f, .ms = 0.7f, .a = 0.025f, .r = 0.08f, VIB(14)}),
    V(96, 66, {.w = SAW, .rat = 2, .rm = 0.65f, .md = 0.08f, .ms = 0.7f, .a = 0.03f, .r = 0.09f, VIB(13)}), V(96, 67, {.w = SAW, .rat = 0.5f, .rm = 0.25f, .a = 0.03f, .r = 0.09f, VIB(8)}),
    V(96, 68, {.w = PUL, .duty = 12, .rat = 2, .rm = 0.5f, .a = 0.03f, .r = 0.07f, VIB(12)}), V(96, 69, {.w = PUL, .duty = 18, .rat = 2, .rm = 0.4f, .a = 0.04f, .r = 0.08f, VIB(11)}),
    V(96, 70, {.w = PUL, .duty = 22, .rat = 4, .rm = 0.3f, .a = 0.035f, .r = 0.08f, VIB(6)}), V(96, 71, {.w = SQU, .rat = 2, .rm = 0.25f, .a = 0.035f, .r = 0.08f, VIB(5)}),
    // pipe
    V(96, 72, {.w = SIN, .rat = 2, .rm = 0.3f, .a = 0.02f, .r = 0.07f, VIB(9)}), V(96, 73, {.w = TRI, .rat = 4, .rm = 0.2f, .md = 0.05f, .ms = 0.4f, .a = 0.035f, .r = 0.1f, VIB(12)}),
    V(96, 74, {.w = TRI, .rat = 2, .rm = 0.3f, .a = 0.02f, .r = 0.07f, VIB(7)}), V(96, 75, {.w = SIN, .rat = 3, .rm = 0.6f, .md = 0.06f, .ms = 0.25f, .a = 0.02f, .d = 0.3f, .s = 4, .r = 0.2f, VIB(8)}),
    V(96, 76, {.w = SIN, .rat = 5, .rm = 0.3f, .md = 0.1f, .ms = 0.3f, .a = 0.05f, .r = 0.2f}), V(96, 77, {.w = TRI, .rat = 2.02f, .rm = 0.4f, .a = 0.05f, .pe = -0.7f, .pt = 0.06f, .r = 0.15f, .vib = 25, .vdel = 0.4f, .lfo = 4.9f}),
    V(96, 78, {.w = SIN, .rat = 4, .rm = 0.15f, .a = 0.03f, .r = 0.08f, VIB(18)}), V(96, 79, {.w = TR4, .rat = 2, .rm = 0.2f, .a = 0.03f, .r = 0.1f, VIB(9)}),
    // synth lead
    V(96, 80, {.w = SQU, .rat = 4, .rm = 0.5f, .md = 0.08f, .ms = 0.2f, .r = 0.05f, VIB(10)}), V(96, 81, {.w = SAW, .rat = 2, .rm = 0.4f, .md = 0.1f, .ms = 0.4f, .r = 0.05f, VIB(8)}),
    V(96, 82, {.w = TR4, .rat = 4, .rm = 0.5f, .a = 0.01f, .r = 0.08f, VIB(12)}), V(96, 83, {.w = SAW, .rat = 7, .rm = 0.9f, .md = 0.025f, .ms = 0.25f, .r = 0.07f, VIB(8)}),
    VD(96, 84, 12, {.w = SAW, .mw = SQU, .rat = 2, .rm = 0.6f, .r = 0.06f, VIB(9)}), V(96, 85, {.w = SQU, .rat = 3.98f, .rm = 0.55f, .a = 0.03f, .r = 0.1f, VIB(14)}),
    V(96, 86, {.w = SAW, .rat = 2.5f, .rm = 0.5f, .r = 0.07f}), V(96, 87, {.w = SAW, .mw = SQU, .rat = 0.5f, .rm = 0.5f, .md = 0.3f, .ms = 0.6f, .r = 0.06f}),
    // synth pad
    V(96, 88, {.w = TRI, .rat = 6.01f, .rm = 0.7f, .md = 1.2f, .ms = 0.3f, .d = 1, .s = 5, .sr = 2, .r = 1.4f}), V(96, 89, {.w = TRI, .rat = 2.004f, .rm = 0.5f, .a = 0.4f, .r = 1.2f}),
    V(96, 90, {.w = PUL, .pwm = 25, .lfo = 1, .rat = 2.01f, .rm = 0.7f, .md = 0.6f, .ms = 0.4f, .a = 0.01f, .r = 0.6f}), V(96, 91, {.w = SIN, .rat = 4.006f, .rm = 0.65f, .a = 0.3f, .r = 1, VIB(6)}),
    V(96, 92, {.w = TRI, .rat = 5.01f, .rm = 0.65f, .a = 0.55f, .r = 1.3f}), V(96, 93, {.w = SQU, .rat = 3.51f, .rm = 0.55f, .a = 0.3f, .r = 1.3f}),
    V(96, 94, {.w = SIN, .rat = 2.006f, .rm = 0.8f, .a = 0.5f, .r = 1.6f}), V(96, 95, {.w = SAW, .rat = 6.02f, .rm = 0.9f, .md = 2, .ms = 0.1f, .a = 0.1f, .r = 1.3f}),
    // synth effects
    V(96, 96, {.w = TRI, .rat = 7.02f, .rm = 0.7f, .md = 0.3f, .ms = 0.4f, .d = 0.1f, .s = 8, .sr = 12, .r = 1.2f}), V(96, 97, {.w = PUL, .pwm = 28, .lfo = 0.3f, .rat = 1.503f, .rm = 0.45f, .a = 0.6f, .r = 1.4f}),
    V(96, 98, {.w = SIN, .rat = 7.03f, .rm = 0.6f, .md = 0.4f, .ms = 0.3f, .d = 0.2f, .s = 6, .sr = 10, .r = 1.3f}), V(96, 99, {.w = TRI, .rat = 3.01f, .rm = 0.6f, .md = 0.25f, .ms = 0.3f, PLUCK(0.2f, 9), .r = 1.2f}),
    V(96, 100, {.w = SAW, .rat = 5.02f, .rm = 0.6f, .d = 0.3f, .s = 7, .sr = 3, .r = 1.2f}), V(96, 101, {.w = SIN, .rat = 1.27f, .rm = 0.7f, .a = 0.6f, .r = 1.4f, .vib = 22, .lfo = 3}),
    V(96, 102, {.w = SQU, .rat = 2.01f, .rm = 0.7f, .d = 0.15f, .s = 8, .sr = 16, .r = 0.9f, .trem = 12, .lfo = 5.5f}), V(96, 103, {.w = SAW, .rat = 1.41f, .rm = 0.7f, .a = 0.05f, .r = 0.9f}),
    // ethnic
    V(96, 104, {.w = SAW, .rat = 4.02f, .rm = 0.7f, .ms = 1, .pe = 0.35f, .pt = 0.06f, PLUCK(0.2f, 12), .r = 0.3f}), V(96, 105, {.w = PUL, .duty = 20, .rat = 3, .rm = 0.6f, .md = 0.04f, .ms = 0.2f, .d = 0.1f, .s = 8, .sr = 30, .ks = 0.7f, .r = 0.15f}),
    V(96, 106, {.w = PUL, .duty = 12, .rat = 6, .rm = 0.6f, .md = 0.04f, .ms = 0.3f, .pe = 0.4f, .pt = 0.03f, .d = 0.1f, .s = 7, .sr = 32, .ks = 0.6f, .r = 0.12f}), V(96, 107, {.w = PUL, .duty = 25, .rat = 2, .rm = 0.7f, .md = 0.1f, .ms = 0.2f, .pe = 0.25f, .pt = 0.04f, PLUCK(0.2f, 14), .r = 0.5f}),
    V(96, 108, {.w = SIN, .rat = 6.3f, .rm = 0.6f, .md = 0.04f, .ms = 0.1f, .d = 0.15f, .s = 8, .sr = 30, .ks = 0.7f, .r = 0.4f}), V(96, 109, {.w = PUL, .duty = 15, .rat = 4, .rm = 0.5f, .a = 0.03f, .r = 0.05f}),
    V(96, 110, {.w = SAW, .rat = 2, .rm = 0.55f, .a = 0.03f, .r = 0.12f, VIB(18)}), V(96, 111, {.w = PUL, .duty = 10, .rat = 3, .rm = 0.3f, .a = 0.02f, .pe = -0.5f, .pt = 0.04f, .r = 0.08f, VIB(20)}),
    // percussive
    V(96, 112, {.w = SIN, .semi = 12, .rat = 2.41f, .rm = 0.7f, .d = 0.1f, .s = 6, .sr = 24, .r = 0.9f}), V(96, 113, {.w = SQU, .mw = SQU, .rat = 1.48f, .rm = 0.6f, .d = 0.03f, .s = 8, .sr = 65, .r = 0.3f}),
    V(96, 114, {.w = SIN, .rat = 2.02f, .rm = 0.8f, .md = 0.2f, .ms = 0.4f, .d = 0.15f, .s = 6, .sr = 24, .r = 0.4f, .pe = 0.2f, .pt = 0.03f}), V(96, 115, {.w = TRI, .rat = 2.6f, .rm = 0.7f, .pe = 3, .pt = 0.008f, .sr = 270, .oneshot = 1}),
    V(96, 116, {.w = TRI, .semi = -12, .rat = 1.6f, .rm = 0.6f, .md = 0.04f, .pe = 9, .pt = 0.045f, .d = 0.2f, .s = 6, .sr = 50, .oneshot = 1}), V(96, 117, {.w = SIN, .rat = 1.6f, .rm = 0.5f, .md = 0.05f, .pe = 7, .pt = 0.07f, .sr = 55, .oneshot = 1}),
    V(96, 118, {.w = SQU, .rat = 2.3f, .rm = 0.8f, .md = 0.05f, .pe = 14, .pt = 0.09f, .sr = 65, .oneshot = 1}), V(96, 119, {.w = SQU, .mw = SQU, .fix = 91, .rat = 1.471f, .rm = 1, .a = 1.4f, .sr = 700}),
    // sound effects
    V(96, 120, {.w = SAW, .rat = 3.7f, .rm = 1, .pe = 10, .pt = 0.04f, .sr = 200, .oneshot = 1}), V(96, 121, {.w = NOI, .fix = 128, .rat = 0.01f, .rm = 0.8f, .a = 0.08f, .sr = 60, .r = 0.3f}),
    V(96, 122, {.w = NOI, .fix = 124, .rat = 0.0003f, .rm = 0.9f, .a = 0.9f, .r = 2}), V(96, 123, {.w = SIN, .fix = 102, .rat = 0.005f, .rm = 1, .vib = 800, .lfo = 7.5f, .a = 0.02f, .r = 0.1f}),
    V(96, 124, {.w = SIN, .fix = 87, .rat = 1.25f, .rm = 0.7f, .trem = 45, .lfo = 19, .r = 0.1f}), V(96, 125, {.w = NOI, .fix = 106, .rat = 0.004f, .rm = 1, .trem = 20, .lfo = 11, .a = 0.4f, .r = 1}),
    V(96, 126, {.w = NOI, .fix = 130, .rat = 0.0017f, .rm = 0.5f, .trem = 6, .lfo = 14, .a = 0.3f, .r = 1.2f}), V(96, 127, {.w = NOI, .fix = 120, .rat = 1.9f, .rm = 0.7f, .d = 0.06f, .s = 9, .sr = 70, .oneshot = 1}),
};
const int num_tones = sizeof tones / sizeof tones[0];
