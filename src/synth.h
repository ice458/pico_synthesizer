// GM / GM2 / GS synthesizer engine. Platform independent; see main.c for the RP2350 side and host/ for the PC build.
#pragma once
#include <stdbool.h>
#include <stdint.h>
#include "tone.h"

// The DAC runs from clk_sys / 31 / 64 at 4x the engine rate, so the sample clock has no fractional-divider jitter.
#define SYS_CLOCK_HZ 380000000.0f
#define DAC_CLKDIV 31
#define OVERSAMPLE 4
#define FS (SYS_CLOCK_HZ / (64.0f * DAC_CLKDIV * OVERSAMPLE)) // 47883 Hz

#define BLOCK 64            // samples per render block (1.34 ms)
#define NUM_CH 16
#define MAX_VOICES 256      // musical voices
#define VOICE_POOL 288      // extra slots hold stolen voices while they fade out
#define NUM_BUS (NUM_CH + 1) // one per channel + one for drums that take no reverb
#define SYNTH_CORES 2

#ifndef RAMFUNC
#define RAMFUNC
#endif

typedef struct {
    // oscillators and filter (inner loops)
    uint32_t p1, p2;     // phases
    uint32_t rnd;        // noise state
    int32_t nval;        // current noise value
    float z1, z2;        // filter state
    float b0, a1, a2, q_db;
    float gl, gr;        // gains reached at the end of the previous block
    part_t part;
    // note
    uint8_t active;      // 0 free, 1 sounding, 2 fading out after a steal, 3 done
    uint8_t ch, key, vel, bus;
    bool drum, released, sustained, sostenuto, fresh, filter_on;
    uint32_t age;
    // control-rate state
    uint8_t stage;
    float amp, db, time;          // envelope: linear attack, then dB
    float me, fe, pe;             // decaying modulation: osc2 depth, filter, pitch
    float km, kf, kp;             // their per-block factors
    float lfo, vlfo, vwait, delay;
    float base_db, base_cents, pan, porta, porta_rate, bright, fc_oct;
    float k_attack, k_decay, k_sustain, k_release; // per second
    float level;                  // last total gain, for voice stealing
} voice_t;

typedef struct {
    uint8_t bank_msb, bank_lsb, prog;
    uint8_t vol, expr, pan, mod, hold, sost, soft, porta_time, porta_on, porta_src;
    uint8_t rev, cho, dly;
    uint8_t cutoff, reso, attack, decay, release, vib_rate, vib_depth, vib_delay; // 64 = as programmed
    uint8_t cpress, poly_press[128];
    uint8_t rpn_msb, rpn_lsb, nrpn_msb, nrpn_lsb, data_msb, data_lsb;
    bool nrpn;
    bool mono;
    uint8_t drum;        // 0 melodic, 1/2 drum map
    int16_t bend;        // -8192..8191
    float bend_range, fine, coarse, mod_range; // semitones, cents, semitones, cents
    float cp_pitch, cp_fc, cp_vib;             // channel pressure routing (cents)
    int8_t scale[12];
    uint8_t rx_ch, key_lo, key_hi, vel_depth, vel_offset;
    int8_t key_shift;
    uint8_t last_key;
    const tone_t *tone;   // melodic
    uint8_t kit;          // drums
    // derived, refreshed on every change
    float gain, pitch;
} channel_t;

typedef struct {
    uint32_t voices, peak_voices, steals, notes, limit;
    uint32_t load_q10, peak_load_q10; // block render time / block period, 1024 = 100 %
    uint32_t underruns, blocks, events;
} synth_stats_t;

extern synth_stats_t synth_stats;
extern voice_t voices[VOICE_POOL];
extern channel_t channels[NUM_CH];

void synth_init(void);
void synth_reset(int mode); // 0 GM, 1 GM2, 2 GS, 3 XG
void synth_midi(uint8_t status, uint8_t d1, uint8_t d2);
void synth_sysex(const uint8_t *msg, int len); // F0 .. F7
void synth_all_off(void);

// One block = begin (core 0), then work() on every core until it returns, then end (core 0).
void synth_block_begin(void);
void synth_block_work(int core);
void synth_block_end(void);
void synth_set_voice_limit(int n);

// Finished audio of the previous block
extern int16_t synth_out4x[BLOCK * OVERSAMPLE * 2]; // interleaved R,L words for the DAC, oversampled + noise shaped
extern float synth_out[BLOCK * 2];                  // the same signal at FS, after the limiter

// fx.c
typedef struct {
    float reverb_level, reverb_time, reverb_damp, reverb_predelay_ms, reverb_size;
    uint8_t reverb_type;
    float chorus_level, chorus_fb, chorus_delay_ms, chorus_rate, chorus_depth_ms, chorus_to_rev;
    float delay_ms, delay_fb, delay_level, delay_to_rev, delay_ratio_l, delay_ratio_r, delay_lev_c, delay_lev_l, delay_lev_r;
    float eq_low_db, eq_high_db;
    uint8_t eq_low_freq, eq_high_freq;
} fx_params_t;
extern fx_params_t fx;
void fx_init(void);
void fx_update(void); // after changing fx
void fx_reverb(const float *in, float *out);  // mono-in stereo pair in[BLOCK*2], out[BLOCK*2]
void fx_chorus(const float *in, float *out);
void fx_delay(const float *in, float *out);
void fx_output(const float *mix, float master, float *out48, int16_t *out4x);
