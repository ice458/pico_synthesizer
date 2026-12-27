// Sound definitions. A tone is 1..3 parts; every part is one voice:
//
//   osc1 (chip waveform) --(phase modulated by osc2: pm)--> x (1-rm + rm*osc2) --> filter --> envelope
//
// osc2 works as a ring modulator (rm), a phase modulator (pm) or both.
#pragma once
#include <stdint.h>

enum { W_END, SIN, SQU, SAW, TRI, PUL, TR4, NOI, NO2 }; // PUL: any duty / PWM, TR4: 4-bit stepped triangle, NOI/NO2: long / short period noise
enum { F_LP, F_HP, F_BP };

// Zero always means "nothing special", so tables only name what matters.
typedef struct {
    uint8_t w, mw;       // osc1 waveform; osc2 waveform (SIN when 0, or SQU)
    uint8_t duty;        // PUL: percent (0 = 50)
    uint8_t ft;          // filter type
    uint8_t excl;        // drums: exclusive group
    uint8_t oneshot;     // ignores note off
    int8_t pan;          // -64..63
    float semi, cents;   // tuning
    float fix;           // fixed pitch: MIDI note number (drums, noise)
    float db;            // level
    float rat;           // osc2 frequency / osc1 frequency
    float rm, pm;        // ring modulation 0..1 (1 = carrier fully suppressed), phase modulation index (rad)
    float md, ms;        // rm/pm depth falls to ms (0..1) with time constant md (s); md = 0: constant
    float a, h, d, s, sr, r; // attack s, hold s, decay time s, sustain level dB below peak, further fall dB/s, release s per 60 dB (0 = 40 ms)
    float ks;            // key scaling: decay speeds double every 24/ks keys
    float fc, fk, q;     // cutoff Hz at middle C (0 = no filter), key tracking 0..1, resonance dB
    float fe, fd;        // filter envelope: octaves, time constant s
    float pe, pt;        // pitch envelope: starts at pe semitones, time constant s
    float vib, vdel;     // vibrato cents, onset s
    float lfo, trem, pwm, wah; // LFO Hz (0 = 5.5), tremolo dB, PWM percent, filter octaves
    float vs;            // velocity -> brightness (0..1)
    float dl;            // start delay s
} part_t;

typedef struct {
    uint8_t bank, prog;
    float drive;         // channel overdrive, dB
    part_t p[3];
} tone_t;

typedef struct {
    uint8_t kit, key;
    part_t p[3];
} drum_t;

// The tables stay in flash; a voice copies its part when it starts.
#if PICO_ON_DEVICE
#define TABLE __attribute__((section(".flashdata.tones")))
#else
#define TABLE
#endif

extern const tone_t tones[];
extern const int num_tones;
extern const drum_t drums[];
extern const int num_drums;
extern const float tone_trim[], drum_trim[]; // measured level corrections, dB (trims.c, written by tools/test/level.py)
