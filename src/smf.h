// Standard MIDI File player that reads directly from memory (flash).
#pragma once
#include <stdbool.h>
#include <stdint.h>
#define SMF_TRACKS 64
typedef struct {
    struct { const uint8_t *p, *end; uint32_t due; uint8_t run; } trk[SMF_TRACKS];
    int ntrk;
    uint32_t tempo, division, tick;
    double frac; // ticks
    bool done;
} smf_t;
bool smf_open(smf_t *s, const uint8_t *data, uint32_t len);
bool smf_run(smf_t *s, float seconds); // sends due events to the synth; false at the end
