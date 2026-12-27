// Drum sounds, all synthesized. key numbers follow the GM2 / GS standard kit; other kits only list what differs.
#include "tone.h"

enum { STD, ROOM, POWER, ELEC, JAZZ, BRUSH, ORCH, SFX, TR808 }; // index = GS kit number / 8; the 808 kit is number 25
#define D(kit, key, ...) {kit, key, {__VA_ARGS__}}
#define SHOT .oneshot = 1
#define WHITE .w = NOI, .fix = 138
// inharmonic metal: two squares ring modulated against each other
#define METAL(note, ratio) .w = SQU, .mw = SQU, .fix = note, .rat = ratio, .rm = 1

const drum_t drums[] TABLE = {
    // ---- standard kit
    D(STD, 27, {.w = PUL, .duty = 25, .fix = 86, .pe = 24, .pt = 0.02f, .sr = 400, SHOT}),                              // high Q
    D(STD, 28, {WHITE, .ft = F_BP, .fc = 2200, .q = 6, .sr = 320, SHOT}, {WHITE, .dl = 0.03f, .db = 6, .fc = 2500, .sr = 400, SHOT}), // slap
    D(STD, 29, {WHITE, .ft = F_BP, .fc = 1800, .fe = 1.6f, .fd = 0.06f, .q = 12, .a = 0.02f, .sr = 330, .excl = 7, SHOT}), // scratch push
    D(STD, 30, {WHITE, .ft = F_BP, .fc = 4200, .fe = -1.6f, .fd = 0.06f, .q = 12, .a = 0.02f, .sr = 330, .excl = 7, SHOT}),
    D(STD, 31, {.w = SQU, .fix = 100, .rat = 2.4f, .rm = 0.7f, .sr = 700, SHOT}),                                       // sticks
    D(STD, 32, {.w = SQU, .fix = 93, .sr = 1200, SHOT}),                                                               // square click
    D(STD, 33, {.w = SQU, .fix = 88, .rat = 1.5f, .rm = 0.5f, .sr = 700, SHOT}),                                        // metronome
    D(STD, 34, {.w = SQU, .fix = 100, .rat = 1.5f, .rm = 0.4f, .d = 0.02f, .s = 14, .sr = 60, SHOT}),
    D(STD, 35, {.w = TRI, .fix = 31, .pe = 26, .pt = 0.018f, .h = 0.03f, .sr = 170, SHOT}, {WHITE, .db = 14, .fc = 2500, .sr = 900, SHOT}),
    D(STD, 36, {.w = TRI, .fix = 33, .pe = 32, .pt = 0.02f, .h = 0.035f, .sr = 190, SHOT}, {.w = SQU, .fix = 45, .pe = 38, .pt = 0.012f, .db = 10, .sr = 700, SHOT}, {WHITE, .db = 14, .fc = 5000, .sr = 1300, SHOT}),
    D(STD, 37, {.w = SQU, .fix = 81, .rat = 1.62f, .rm = 0.8f, .ft = F_BP, .fc = 1900, .q = 6, .sr = 620, SHOT}, {WHITE, .db = 10, .sr = 1500, SHOT}), // side stick
    D(STD, 38, {.w = TRI, .fix = 54, .pe = 10, .pt = 0.02f, .sr = 260, SHOT}, {.w = NOI, .fix = 134, .ft = F_HP, .fc = 900, .db = 1, .d = 0.05f, .s = 7, .sr = 210, SHOT, .vs = 0.4f}, {.w = NO2, .fix = 128, .db = 14, .sr = 420, SHOT}),
    D(STD, 39, {WHITE, .ft = F_BP, .fc = 1500, .q = 3, .sr = 1500, SHOT}, {WHITE, .ft = F_BP, .fc = 1600, .q = 3, .dl = 0.012f, .sr = 1500, SHOT}, {WHITE, .ft = F_BP, .fc = 1500, .q = 2, .dl = 0.025f, .d = 0.02f, .s = 6, .sr = 230, SHOT}), // clap
    D(STD, 40, {.w = TRI, .fix = 58, .pe = 14, .pt = 0.015f, .sr = 330, SHOT}, {.w = NOI, .fix = 130, .ft = F_HP, .fc = 1500, .d = 0.04f, .s = 5, .sr = 240, SHOT, .vs = 0.4f}, {.w = SQU, .fix = 66, .db = 11, .sr = 600, SHOT}),
    D(STD, 41, {.w = TRI, .fix = 41, .pe = 9, .pt = 0.05f, .sr = 75, SHOT, .pan = -32}, {WHITE, .fc = 1500, .db = 12, .sr = 400, SHOT, .pan = -32}),
    D(STD, 42, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 7500, .sr = 700, SHOT, .excl = 1, .pan = 16}, {METAL(91, 1.47f), .ft = F_HP, .fc = 7000, .db = 3, .sr = 800, SHOT, .excl = 1, .pan = 16}),
    D(STD, 43, {.w = TRI, .fix = 44, .pe = 9, .pt = 0.05f, .sr = 80, SHOT, .pan = -20}, {WHITE, .fc = 1700, .db = 12, .sr = 400, SHOT, .pan = -20}),
    D(STD, 44, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 6000, .sr = 560, SHOT, .excl = 1, .pan = 16}, {METAL(89, 1.47f), .ft = F_HP, .fc = 5500, .db = 5, .sr = 620, SHOT, .excl = 1, .pan = 16}),
    D(STD, 45, {.w = TRI, .fix = 47, .pe = 9, .pt = 0.05f, .sr = 85, SHOT, .pan = -8}, {WHITE, .fc = 1900, .db = 12, .sr = 400, SHOT, .pan = -8}),
    D(STD, 46, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 7000, .d = 0.05f, .s = 4, .sr = 95, SHOT, .excl = 1, .pan = 16}, {METAL(91, 1.47f), .ft = F_HP, .fc = 6500, .db = 2, .sr = 100, SHOT, .excl = 1, .pan = 16}),
    D(STD, 47, {.w = TRI, .fix = 50, .pe = 9, .pt = 0.05f, .sr = 90, SHOT, .pan = 6}, {WHITE, .fc = 2100, .db = 12, .sr = 400, SHOT, .pan = 6}),
    D(STD, 48, {.w = TRI, .fix = 53, .pe = 9, .pt = 0.045f, .sr = 95, SHOT, .pan = 20}, {WHITE, .fc = 2400, .db = 12, .sr = 400, SHOT, .pan = 20}),
    D(STD, 49, {.w = NOI, .fix = 141, .ft = F_HP, .fc = 4500, .d = 0.12f, .s = 5, .sr = 26, SHOT, .pan = 14}, {METAL(88, 1.342f), .ft = F_HP, .fc = 5000, .db = 3, .d = 0.1f, .s = 5, .sr = 30, SHOT, .pan = -14}, {WHITE, .ft = F_BP, .fc = 2500, .db = 6, .sr = 160, SHOT}),
    D(STD, 50, {.w = TRI, .fix = 57, .pe = 9, .pt = 0.04f, .sr = 100, SHOT, .pan = 32}, {WHITE, .fc = 2700, .db = 12, .sr = 400, SHOT, .pan = 32}),
    D(STD, 51, {METAL(92, 1.414f), .ft = F_HP, .fc = 6500, .d = 0.04f, .s = 9, .sr = 28, SHOT, .pan = -26}, {.w = SIN, .fix = 101, .rat = 1.52f, .rm = 0.7f, .db = 9, .sr = 90, SHOT, .pan = -26}, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 8000, .db = 8, .d = 0.03f, .s = 6, .sr = 40, SHOT, .pan = -26}),
    D(STD, 52, {.w = NOI, .fix = 139, .ft = F_HP, .fc = 3000, .d = 0.1f, .s = 4, .sr = 42, SHOT, .pan = -20}, {METAL(83, 1.27f), .ft = F_BP, .fc = 3500, .db = 0, .sr = 48, SHOT, .pan = -20}),
    D(STD, 53, {.w = SQU, .fix = 87, .rat = 1.504f, .rm = 0.8f, .ft = F_BP, .fc = 3200, .q = 2, .d = 0.05f, .s = 5, .sr = 55, SHOT, .pan = -26}, {METAL(92, 1.414f), .ft = F_HP, .fc = 7000, .db = 6, .sr = 50, SHOT, .pan = -26}),
    D(STD, 54, {METAL(98, 1.38f), .ft = F_HP, .fc = 6500, .d = 0.03f, .s = 5, .sr = 210, SHOT}, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 8500, .db = 3, .dl = 0.01f, .sr = 260, SHOT}), // tambourine
    D(STD, 55, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 6000, .d = 0.05f, .s = 4, .sr = 62, SHOT, .pan = 10}, {METAL(94, 1.342f), .ft = F_HP, .fc = 6500, .db = 3, .sr = 66, SHOT, .pan = 10}),
    D(STD, 56, {.w = SQU, .fix = 73, .ft = F_BP, .fc = 1300, .q = 2, .d = 0.03f, .s = 6, .sr = 130, SHOT}, {.w = SQU, .fix = 80, .cents = 40, .db = 2, .ft = F_BP, .fc = 1500, .q = 2, .d = 0.03f, .s = 6, .sr = 130, SHOT}),
    D(STD, 57, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 5000, .d = 0.1f, .s = 5, .sr = 30, SHOT, .pan = -26}, {METAL(90, 1.31f), .ft = F_HP, .fc = 5500, .db = 3, .sr = 36, SHOT, .pan = -10}, {WHITE, .ft = F_BP, .fc = 3000, .db = 6, .sr = 180, SHOT, .pan = -20}),
    D(STD, 58, {.w = SQU, .fix = 62, .rat = 1.5f, .rm = 0.8f, .trem = 18, .lfo = 23, .ft = F_BP, .fc = 2400, .sr = 50, SHOT, .pan = -40}), // vibraslap
    D(STD, 59, {METAL(93, 1.43f), .ft = F_HP, .fc = 6000, .d = 0.05f, .s = 7, .sr = 32, SHOT, .pan = -26}, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 7000, .db = 4, .d = 0.03f, .s = 5, .sr = 42, SHOT, .pan = -26}),
    D(STD, 60, {.w = TRI, .fix = 69, .pe = 4, .pt = 0.01f, .sr = 210, SHOT, .pan = 38}, {.w = NOI, .fix = 130, .fc = 3500, .db = 13, .sr = 1100, SHOT, .pan = 38}),   // bongos
    D(STD, 61, {.w = TRI, .fix = 63, .pe = 4, .pt = 0.012f, .sr = 170, SHOT, .pan = 38}, {.w = NOI, .fix = 130, .fc = 2800, .db = 13, .sr = 1000, SHOT, .pan = 38}),
    D(STD, 62, {.w = TRI, .fix = 65, .pe = 6, .pt = 0.008f, .sr = 420, SHOT, .pan = -30}, {WHITE, .fc = 3500, .db = 10, .sr = 1100, SHOT, .pan = -30}),              // congas
    D(STD, 63, {.w = TRI, .fix = 63, .pe = 3, .pt = 0.012f, .sr = 130, SHOT, .pan = -30}, {WHITE, .fc = 2600, .db = 14, .sr = 900, SHOT, .pan = -30}),
    D(STD, 64, {.w = TRI, .fix = 57, .pe = 3, .pt = 0.014f, .sr = 120, SHOT, .pan = -30}, {WHITE, .fc = 2200, .db = 14, .sr = 900, SHOT, .pan = -30}),
    D(STD, 65, {.w = TRI, .fix = 67, .rat = 1.6f, .rm = 0.4f, .pe = 3, .pt = 0.02f, .sr = 120, SHOT, .pan = 26}, {WHITE, .fc = 5000, .db = 10, .sr = 800, SHOT, .pan = 26}), // timbales
    D(STD, 66, {.w = TRI, .fix = 61, .rat = 1.6f, .rm = 0.4f, .pe = 3, .pt = 0.02f, .sr = 100, SHOT, .pan = 26}, {WHITE, .fc = 4000, .db = 10, .sr = 800, SHOT, .pan = 26}),
    D(STD, 67, {.w = SQU, .fix = 82, .rat = 1.49f, .rm = 0.6f, .ft = F_BP, .fc = 2200, .q = 3, .d = 0.02f, .s = 5, .sr = 150, SHOT, .pan = -38}),                       // agogo
    D(STD, 68, {.w = SQU, .fix = 77, .rat = 1.49f, .rm = 0.6f, .ft = F_BP, .fc = 1700, .q = 3, .d = 0.02f, .s = 5, .sr = 140, SHOT, .pan = -38}),
    D(STD, 69, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 6500, .a = 0.03f, .sr = 520, SHOT, .pan = -38}),                                                              // cabasa
    D(STD, 70, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 7500, .a = 0.008f, .sr = 850, SHOT, .pan = -32}),                                                             // maracas
    D(STD, 71, {.w = SIN, .fix = 98, .trem = 9, .lfo = 32, .a = 0.01f, .h = 0.08f, .sr = 900, .excl = 2, SHOT, .pan = 32}, {WHITE, .ft = F_BP, .fc = 3500, .db = 16, .h = 0.08f, .sr = 900, .excl = 2, SHOT, .pan = 32}), // whistles
    D(STD, 72, {.w = SIN, .fix = 98, .trem = 9, .lfo = 30, .a = 0.01f, .h = 0.4f, .sr = 500, .excl = 2, SHOT, .pan = 32}, {WHITE, .ft = F_BP, .fc = 3500, .db = 16, .h = 0.4f, .sr = 500, .excl = 2, SHOT, .pan = 32}),
    D(STD, 73, {.w = NOI, .fix = 128, .ft = F_BP, .fc = 3000, .q = 3, .trem = 20, .lfo = 60, .h = 0.05f, .sr = 700, .excl = 3, SHOT, .pan = 26}),                       // guiro
    D(STD, 74, {.w = NOI, .fix = 128, .ft = F_BP, .fc = 2600, .fe = 0.5f, .fd = 0.2f, .q = 3, .trem = 20, .lfo = 48, .h = 0.22f, .sr = 400, .excl = 3, SHOT, .pan = 26}),
    D(STD, 75, {.w = TRI, .fix = 99, .rat = 1.41f, .rm = 0.3f, .sr = 520, SHOT}),                                                                                    // claves
    D(STD, 76, {.w = TRI, .fix = 84, .rat = 2.7f, .rm = 0.5f, .pe = 2, .pt = 0.006f, .sr = 480, SHOT, .pan = 26}),                                                     // wood blocks
    D(STD, 77, {.w = TRI, .fix = 77, .rat = 2.7f, .rm = 0.5f, .pe = 2, .pt = 0.006f, .sr = 420, SHOT, .pan = 26}),
    D(STD, 78, {.w = TRI, .fix = 72, .pe = -5, .pt = 0.05f, .a = 0.015f, .h = 0.05f, .sr = 700, .excl = 4, SHOT, .pan = -26}, {.w = PUL, .duty = 20, .fix = 72, .db = 12, .a = 0.015f, .h = 0.05f, .sr = 700, .excl = 4, SHOT, .pan = -26}), // cuica
    D(STD, 79, {.w = TRI, .fix = 64, .pe = 6, .pt = 0.08f, .a = 0.02f, .h = 0.12f, .sr = 500, .excl = 4, SHOT, .pan = -26}, {.w = PUL, .duty = 20, .fix = 64, .pe = 6, .pt = 0.08f, .db = 12, .a = 0.02f, .h = 0.12f, .sr = 500, .excl = 4, SHOT, .pan = -26}),
    D(STD, 80, {.w = SIN, .fix = 110, .rat = 1.47f, .rm = 0.5f, .sr = 520, .excl = 5, SHOT, .pan = -38}),                                                             // triangle
    D(STD, 81, {.w = SIN, .fix = 110, .rat = 1.47f, .rm = 0.5f, .sr = 34, .excl = 5, SHOT, .pan = -38}, {.w = SIN, .fix = 103, .cents = 17, .db = 7, .sr = 44, .excl = 5, SHOT, .pan = -38}),
    D(STD, 82, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 6000, .a = 0.02f, .sr = 640, SHOT, .pan = 20}),                                                               // shaker
    D(STD, 83, {METAL(100, 1.36f), .ft = F_HP, .fc = 7000, .trem = 14, .lfo = 14, .sr = 60, SHOT, .pan = 30}),                                                        // jingle bell
    D(STD, 84, {.w = SIN, .fix = 98, .pe = 22, .pt = 0.45f, .rat = 2.76f, .rm = 0.4f, .trem = 16, .lfo = 19, .sr = 26, SHOT, .pan = -20}),                              // bell tree
    D(STD, 85, {.w = SQU, .fix = 90, .rat = 2.3f, .rm = 0.7f, .sr = 800, SHOT, .pan = 30}, {.w = SQU, .fix = 86, .rat = 2.3f, .rm = 0.7f, .dl = 0.04f, .db = 5, .sr = 800, SHOT, .pan = 30}), // castanets
    D(STD, 86, {.w = TRI, .fix = 36, .pe = 8, .pt = 0.03f, .sr = 260, .excl = 6, SHOT, .pan = -20}, {WHITE, .fc = 900, .db = 10, .sr = 500, .excl = 6, SHOT, .pan = -20}), // surdo
    D(STD, 87, {.w = TRI, .fix = 34, .pe = 9, .pt = 0.04f, .sr = 65, .excl = 6, SHOT, .pan = -20}, {WHITE, .fc = 700, .db = 10, .sr = 300, .excl = 6, SHOT, .pan = -20}),

    // ---- room kit: longer, softer drums
    D(ROOM, 36, {.w = TRI, .fix = 32, .pe = 28, .pt = 0.022f, .h = 0.05f, .sr = 120, SHOT}, {WHITE, .db = 12, .fc = 1500, .sr = 260, SHOT}),
    D(ROOM, 38, {.w = TRI, .fix = 52, .pe = 9, .pt = 0.02f, .sr = 200, SHOT}, {WHITE, .ft = F_HP, .fc = 700, .d = 0.06f, .s = 8, .sr = 130, SHOT}, {WHITE, .ft = F_BP, .fc = 900, .db = 8, .a = 0.01f, .sr = 110, SHOT}),
    D(ROOM, 41, {.w = TRI, .fix = 39, .pe = 10, .pt = 0.07f, .sr = 52, SHOT, .pan = -32}, {WHITE, .fc = 900, .db = 10, .sr = 160, SHOT, .pan = -32}),
    D(ROOM, 43, {.w = TRI, .fix = 42, .pe = 10, .pt = 0.07f, .sr = 54, SHOT, .pan = -20}, {WHITE, .fc = 1000, .db = 10, .sr = 160, SHOT, .pan = -20}),
    D(ROOM, 45, {.w = TRI, .fix = 45, .pe = 10, .pt = 0.07f, .sr = 56, SHOT, .pan = -8}, {WHITE, .fc = 1100, .db = 10, .sr = 160, SHOT, .pan = -8}),
    D(ROOM, 47, {.w = TRI, .fix = 48, .pe = 10, .pt = 0.07f, .sr = 58, SHOT, .pan = 6}, {WHITE, .fc = 1200, .db = 10, .sr = 160, SHOT, .pan = 6}),
    D(ROOM, 48, {.w = TRI, .fix = 51, .pe = 10, .pt = 0.06f, .sr = 60, SHOT, .pan = 20}, {WHITE, .fc = 1300, .db = 10, .sr = 160, SHOT, .pan = 20}),
    D(ROOM, 50, {.w = TRI, .fix = 55, .pe = 10, .pt = 0.06f, .sr = 62, SHOT, .pan = 32}, {WHITE, .fc = 1400, .db = 10, .sr = 160, SHOT, .pan = 32}),
    // ---- power kit: gated
    D(POWER, 36, {.w = TRI, .fix = 31, .pe = 36, .pt = 0.025f, .h = 0.09f, .sr = 320, SHOT}, {.w = SQU, .fix = 38, .pe = 44, .pt = 0.014f, .db = 5, .sr = 500, SHOT}, {WHITE, .db = 9, .fc = 6000, .sr = 900, SHOT}),
    D(POWER, 38, {.w = TRI, .fix = 52, .pe = 14, .pt = 0.025f, .h = 0.06f, .sr = 300, SHOT}, {.w = NOI, .fix = 132, .ft = F_HP, .fc = 600, .h = 0.13f, .sr = 520, SHOT}, {WHITE, .ft = F_BP, .fc = 1200, .db = 4, .h = 0.1f, .sr = 400, SHOT}),
    D(POWER, 40, {.w = TRI, .fix = 56, .pe = 14, .pt = 0.02f, .h = 0.05f, .sr = 320, SHOT}, {.w = NOI, .fix = 128, .ft = F_HP, .fc = 900, .h = 0.11f, .sr = 520, SHOT}),
    // ---- electronic kit: NES-style noise and square drums
    D(ELEC, 35, {.w = TR4, .fix = 34, .pe = 34, .pt = 0.03f, .h = 0.05f, .sr = 330, SHOT}),
    D(ELEC, 36, {.w = TR4, .fix = 36, .pe = 40, .pt = 0.026f, .h = 0.05f, .sr = 330, SHOT}, {.w = NOI, .fix = 118, .db = 10, .sr = 1100, SHOT}),
    D(ELEC, 38, {.w = NOI, .fix = 122, .d = 0.05f, .s = 5, .sr = 230, SHOT}, {.w = SQU, .fix = 54, .pe = 14, .pt = 0.03f, .db = 5, .sr = 380, SHOT}),
    D(ELEC, 40, {.w = NOI, .fix = 126, .d = 0.05f, .s = 4, .sr = 260, SHOT}, {.w = NO2, .fix = 122, .db = 5, .sr = 330, SHOT}),
    D(ELEC, 41, {.w = SQU, .fix = 40, .pe = 16, .pt = 0.08f, .fc = 1500, .sr = 110, SHOT, .pan = -32}),
    D(ELEC, 42, {.w = NOI, .fix = 138, .ft = F_HP, .fc = 5000, .sr = 900, SHOT, .excl = 1, .pan = 16}),
    D(ELEC, 43, {.w = SQU, .fix = 43, .pe = 16, .pt = 0.08f, .fc = 1600, .sr = 115, SHOT, .pan = -20}),
    D(ELEC, 44, {.w = NO2, .fix = 135, .ft = F_HP, .fc = 5000, .sr = 700, SHOT, .excl = 1, .pan = 16}),
    D(ELEC, 45, {.w = SQU, .fix = 46, .pe = 16, .pt = 0.08f, .fc = 1700, .sr = 120, SHOT, .pan = -8}),
    D(ELEC, 46, {.w = NOI, .fix = 138, .ft = F_HP, .fc = 5000, .sr = 130, SHOT, .excl = 1, .pan = 16}),
    D(ELEC, 47, {.w = SQU, .fix = 49, .pe = 16, .pt = 0.08f, .fc = 1800, .sr = 125, SHOT, .pan = 6}),
    D(ELEC, 48, {.w = SQU, .fix = 52, .pe = 16, .pt = 0.07f, .fc = 1900, .sr = 130, SHOT, .pan = 20}),
    D(ELEC, 49, {.w = NOI, .fix = 130, .d = 0.1f, .s = 5, .sr = 36, SHOT}, {.w = NO2, .fix = 131, .db = 8, .sr = 60, SHOT}),
    D(ELEC, 50, {.w = SQU, .fix = 56, .pe = 16, .pt = 0.07f, .fc = 2000, .sr = 135, SHOT, .pan = 32}),
    // ---- TR-808 style
    D(TR808, 35, {.w = SIN, .fix = 30, .pe = 14, .pt = 0.015f, .d = 0.1f, .s = 2, .sr = 60, SHOT}, {WHITE, .fc = 1500, .db = 16, .sr = 1500, SHOT}),
    D(TR808, 36, {.w = SIN, .fix = 32, .pe = 18, .pt = 0.014f, .d = 0.1f, .s = 2, .sr = 48, SHOT}, {.w = SQU, .fix = 60, .db = 16, .fc = 2000, .sr = 1500, SHOT}),
    D(TR808, 37, {.w = SQU, .fix = 83, .rat = 1.33f, .rm = 0.7f, .ft = F_BP, .fc = 2100, .q = 5, .sr = 900, SHOT}),
    D(TR808, 38, {.w = SIN, .fix = 54, .pe = 4, .pt = 0.01f, .sr = 330, SHOT}, {.w = SIN, .fix = 65, .db = 4, .sr = 420, SHOT}, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 1600, .db = 3, .sr = 260, SHOT}),
    D(TR808, 40, {.w = SIN, .fix = 56, .pe = 4, .pt = 0.01f, .sr = 330, SHOT}, {.w = SIN, .fix = 67, .db = 4, .sr = 420, SHOT}, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 2500, .db = 0, .sr = 380, SHOT}),
    D(TR808, 41, {.w = SIN, .fix = 41, .pe = 4, .pt = 0.06f, .sr = 85, SHOT, .pan = -32}),
    D(TR808, 42, {METAL(79, 1.483f), .ft = F_HP, .fc = 8000, .sr = 800, SHOT, .excl = 1, .pan = 16}, {METAL(84, 1.27f), .ft = F_HP, .fc = 8000, .sr = 800, SHOT, .excl = 1, .pan = 16}),
    D(TR808, 43, {.w = SIN, .fix = 44, .pe = 4, .pt = 0.06f, .sr = 90, SHOT, .pan = -20}),
    D(TR808, 44, {METAL(79, 1.483f), .ft = F_HP, .fc = 7000, .sr = 700, SHOT, .excl = 1, .pan = 16}, {METAL(84, 1.27f), .ft = F_HP, .fc = 7000, .sr = 700, SHOT, .excl = 1, .pan = 16}),
    D(TR808, 45, {.w = SIN, .fix = 48, .pe = 4, .pt = 0.06f, .sr = 95, SHOT, .pan = -8}),
    D(TR808, 46, {METAL(79, 1.483f), .ft = F_HP, .fc = 7500, .sr = 110, SHOT, .excl = 1, .pan = 16}, {METAL(84, 1.27f), .ft = F_HP, .fc = 7500, .sr = 120, SHOT, .excl = 1, .pan = 16}),
    D(TR808, 47, {.w = SIN, .fix = 51, .pe = 4, .pt = 0.06f, .sr = 100, SHOT, .pan = 6}),
    D(TR808, 48, {.w = SIN, .fix = 54, .pe = 4, .pt = 0.05f, .sr = 105, SHOT, .pan = 20}),
    D(TR808, 49, {METAL(79, 1.483f), .ft = F_HP, .fc = 5000, .d = 0.1f, .s = 6, .sr = 32, SHOT}, {METAL(84, 1.27f), .ft = F_HP, .fc = 7000, .sr = 38, SHOT}),
    D(TR808, 50, {.w = SIN, .fix = 58, .pe = 4, .pt = 0.05f, .sr = 110, SHOT, .pan = 32}),
    D(TR808, 56, {.w = SQU, .fix = 72, .cents = 20, .ft = F_BP, .fc = 900, .d = 0.02f, .s = 6, .sr = 110, SHOT}, {.w = SQU, .fix = 79, .cents = 30, .ft = F_BP, .fc = 900, .d = 0.02f, .s = 6, .sr = 110, SHOT}),
    D(TR808, 62, {.w = SIN, .fix = 70, .pe = 3, .pt = 0.01f, .sr = 330, SHOT}), D(TR808, 63, {.w = SIN, .fix = 65, .pe = 3, .pt = 0.01f, .sr = 190, SHOT}), D(TR808, 64, {.w = SIN, .fix = 58, .pe = 3, .pt = 0.01f, .sr = 170, SHOT}),
    D(TR808, 75, {.w = TRI, .fix = 99, .sr = 1000, SHOT}),
    // ---- jazz and brush kits
    D(JAZZ, 36, {.w = SIN, .fix = 36, .pe = 14, .pt = 0.018f, .rat = 1.5f, .rm = 0.25f, .sr = 140, SHOT}, {WHITE, .db = 16, .fc = 1500, .sr = 700, SHOT}),
    D(JAZZ, 38, {.w = TRI, .fix = 56, .pe = 6, .pt = 0.015f, .sr = 220, SHOT, .db = 3}, {.w = NOI, .fix = 138, .ft = F_HP, .fc = 1800, .d = 0.03f, .s = 6, .sr = 230, SHOT}),
    D(BRUSH, 36, {.w = SIN, .fix = 36, .pe = 12, .pt = 0.018f, .sr = 160, SHOT}, {WHITE, .db = 16, .fc = 1000, .sr = 500, SHOT}),
    D(BRUSH, 38, {WHITE, .ft = F_BP, .fc = 2800, .a = 0.004f, .sr = 220, SHOT}, {.w = TRI, .fix = 56, .db = 10, .sr = 300, SHOT}),
    D(BRUSH, 39, {WHITE, .ft = F_BP, .fc = 2500, .a = 0.02f, .sr = 330, SHOT}),
    D(BRUSH, 40, {WHITE, .ft = F_BP, .fc = 3500, .a = 0.1f, .h = 0.05f, .sr = 160, SHOT}),
    // ---- orchestra kit: timpani on 41..53
    D(ORCH, 36, {.w = SIN, .fix = 30, .pe = 8, .pt = 0.04f, .rat = 1.5f, .rm = 0.2f, .sr = 45, SHOT}, {WHITE, .db = 13, .fc = 500, .sr = 150, SHOT}),
    D(ORCH, 38, {WHITE, .ft = F_BP, .fc = 2500, .d = 0.04f, .s = 4, .sr = 180, SHOT}, {.w = TRI, .fix = 55, .db = 4, .sr = 250, SHOT}),
#define TIMP(k) D(ORCH, k, {.w = TRI, .fix = k, .pe = 1.2f, .pt = 0.05f, .rat = 1.5f, .rm = 0.5f, .md = 0.3f, .d = 0.3f, .s = 6, .sr = 18, .r = 0.8f}, {.w = NOI, .fix = 110, .db = 13, .fc = 700, .sr = 200})
    TIMP(41), TIMP(42), TIMP(43), TIMP(44), TIMP(45), TIMP(46), TIMP(47), TIMP(48), TIMP(49), TIMP(50), TIMP(51), TIMP(52), TIMP(53),
    D(ORCH, 59, {.w = NOI, .fix = 142, .ft = F_HP, .fc = 3500, .a = 0.02f, .d = 0.2f, .s = 4, .sr = 20, SHOT}, {METAL(86, 1.342f), .ft = F_HP, .fc = 4000, .db = 2, .a = 0.01f, .sr = 24, SHOT}),
    // ---- SFX kit
    D(SFX, 39, {.w = PUL, .duty = 25, .fix = 86, .pe = 24, .pt = 0.02f, .sr = 400, SHOT}),
    D(SFX, 40, {WHITE, .ft = F_BP, .fc = 2200, .q = 6, .sr = 320, SHOT}),
    D(SFX, 47, {.w = NOI, .fix = 126, .ft = F_BP, .fc = 2500, .fe = 1.2f, .fd = 0.05f, .q = 12, .a = 0.01f, .sr = 180, SHOT}),
    D(SFX, 58, {.w = SIN, .fix = 88, .rat = 1.24f, .rm = 0.6f, .trem = 50, .lfo = 20, .r = 0.1f}),
    D(SFX, 68, {.w = NOI, .fix = 122, .fc = 5000, .fe = 1, .fd = 0.1f, .d = 0.08f, .s = 8, .sr = 60, SHOT}, {.w = TRI, .fix = 40, .pe = 24, .pt = 0.04f, .sr = 120, SHOT}),
    D(SFX, 69, {.w = NOI, .fix = 122, .fc = 4000, .d = 0.03f, .s = 10, .sr = 110, .trem = 30, .lfo = 13, .r = 0.1f}),
    D(SFX, 70, {.w = PUL, .duty = 25, .fix = 60, .pe = 40, .pt = 0.12f, .sr = 90, SHOT}),
    D(SFX, 71, {.w = NOI, .fix = 104, .fc = 1500, .fe = 1.5f, .fd = 0.3f, .sr = 20, SHOT}, {.w = TRI, .fix = 26, .pe = 20, .pt = 0.1f, .sr = 30, SHOT}),
    D(SFX, 79, {.w = NOI, .fix = 134, .ft = F_HP, .fc = 2500, .trem = 3, .lfo = 9, .a = 0.3f, .r = 1}),
    D(SFX, 80, {.w = NOI, .fix = 110, .fc = 400, .fe = 2, .fd = 0.4f, .trem = 8, .lfo = 6, .sr = 14, .r = 2}),
    D(SFX, 81, {.w = NOI, .fix = 126, .ft = F_BP, .fc = 700, .wah = 0.8f, .lfo = 0.23f, .q = 14, .a = 0.6f, .r = 1.5f}),
};
const int num_drums = sizeof drums / sizeof drums[0];
