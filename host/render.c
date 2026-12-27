// Offline renderer: the firmware's engine on a PC.   render song.mid out.wav [-t tail] [-v voices] [-4] [-c channel mask]
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "../src/smf.h"
#include "../src/synth.h"

static void *load(const char *p, long *n) {
    FILE *f = fopen(p, "rb");
    if (!f) { perror(p); exit(1); }
    fseek(f, 0, SEEK_END);
    *n = ftell(f);
    rewind(f);
    void *b = malloc((size_t)*n + 16);
    if (fread(b, 1, (size_t)*n, f) != (size_t)*n) exit(1);
    fclose(f);
    return b;
}
static void wav(FILE *f, uint32_t bytes, int rate, int fmt, int bits) {
    uint32_t u; uint16_t s;
#define U(x) u = (uint32_t)(x), fwrite(&u, 4, 1, f)
#define S(x) s = (uint16_t)(x), fwrite(&s, 2, 1, f)
    fwrite("RIFF", 4, 1, f); U(36 + bytes); fwrite("WAVEfmt ", 8, 1, f); U(16); S(fmt); S(2); U(rate); U(rate * 2 * bits / 8); S(2 * bits / 8); S(bits);
    fwrite("data", 4, 1, f); U(bytes);
}

int main(int ac, char **av) {
    float tail = 3; int four = 0, vl = 0; double maxt = 1e9; unsigned long mask = 0xFFFF;
    for (int i = 3; i < ac; i++) {
        if (!strcmp(av[i], "-t")) tail = (float)atof(av[++i]);
        else if (!strcmp(av[i], "-v")) vl = atoi(av[++i]);
        else if (!strcmp(av[i], "-m")) maxt = atof(av[++i]);
        else if (!strcmp(av[i], "-4")) four = 1;
        else if (!strcmp(av[i], "-c")) mask = strtoul(av[++i], 0, 0); // only these channels sound
    }
    long n;
    uint8_t *mid = load(av[1], &n);
    synth_init();
    if (vl) synth_set_voice_limit(vl);
    static smf_t s;
    if (!smf_open(&s, mid, (uint32_t)n)) { fprintf(stderr, "bad midi\n"); return 1; }
    FILE *f = fopen(av[2], "wb");
    wav(f, 0, four ? (int)(FS * 4 + .5f) : (int)(FS + .5f), four ? 1 : 3, four ? 16 : 32);
    uint32_t bytes = 0;
    double end = -1, t = 0;
    float pk = 0;
    for (;;) {
        bool more = smf_run(&s, BLOCK / FS);
        if ((!more || t > maxt) && end < 0) { end = t + tail; if (more) { synth_all_off(); s.done = true; } }
        if (end >= 0 && t > end) break;
        for (int i = 0; i < NUM_CH; i++) if (!(mask >> i & 1)) synth_midi((uint8_t)(0xB0 | i), 120, 0);
        synth_block_begin();
        synth_block_work(0);
        synth_block_end();
        if (four) fwrite(synth_out4x, 1, sizeof synth_out4x, f), bytes += sizeof synth_out4x;
        else fwrite(synth_out, 1, sizeof synth_out, f), bytes += sizeof synth_out;
        for (int i = 0; i < BLOCK * 2; i++) if (synth_out[i] > pk) pk = synth_out[i];
        t += BLOCK / FS;
    }
    rewind(f);
    wav(f, bytes, four ? (int)(FS * 4 + .5f) : (int)(FS + .5f), four ? 1 : 3, four ? 16 : 32);
    fclose(f);
    printf("%.1fs notes %u peak voices %u steals %u peak %.3f\n", t, synth_stats.notes, synth_stats.peak_voices, synth_stats.steals, pk);
}
