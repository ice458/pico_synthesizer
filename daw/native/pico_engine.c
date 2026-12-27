// The synth engine of ../../src as a Windows DLL: the same sound as the board, for playback without hardware and WAV export.
#include <string.h>
#include "../../src/synth.h"
#define API __declspec(dllexport)

API float pe_rate(void) { return FS; }
API void pe_init(void) { synth_init(); synth_reset(2); }
API void pe_midi(int st, int a, int b) { synth_midi((uint8_t)st, (uint8_t)a, (uint8_t)b); }
// A note that takes its voices, chokes others and moves the random start phases on as usual, but is not heard: for rendering
// one track exactly as it sounds in the whole song.
API void pe_ghost(int ch, int key, int vel) {
    uint32_t last = 0;
    for (int i = 0; i < VOICE_POOL; i++) if (voices[i].age > last) last = voices[i].age;
    synth_midi((uint8_t)(0x90 | ch), (uint8_t)key, (uint8_t)vel);
    for (int i = 0; i < VOICE_POOL; i++) if (voices[i].age > last) voices[i].base_db = 200; // attenuation
}
API void pe_sysex(const uint8_t *m, int n) { synth_sysex(m, n); }

// renders one block of 64 stereo frames
API void pe_render(float *out) {
    synth_block_begin();
    synth_block_work(0);
    synth_block_end();
    memcpy(out, synth_out, sizeof synth_out);
}

typedef struct { int voices, peak, steals; int ch_voices[NUM_CH]; float ch_level[NUM_CH]; uint8_t keys[NUM_CH][16]; } state_t;
API void pe_state(state_t *s) {
    memset(s, 0, sizeof *s);
    for (int i = 0; i < VOICE_POOL; i++) {
        const voice_t *v = &voices[i];
        if (v->active != 1) continue;
        s->voices++;
        s->ch_voices[v->ch]++;
        s->ch_level[v->ch] += v->level * v->level;
        if (!v->released) s->keys[v->ch][v->key >> 3] |= (uint8_t)(1 << (v->key & 7));
    }
    s->peak = (int)synth_stats.peak_voices;
    s->steals = (int)synth_stats.steals;
}

API int pe_tones(void) { return num_tones; }
API int pe_tone(int i) { // bank, program, voices per note
    int n = 0;
    while (n < 3 && tones[i].p[n].w) n++;
    return tones[i].bank << 16 | tones[i].prog << 8 | n;
}
API int pe_drums(void) { return num_drums; }
API int pe_drum(int i) { return drums[i].kit << 8 | drums[i].key; }
