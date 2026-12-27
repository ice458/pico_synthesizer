#include "smf.h"
#include "synth.h"
#include <string.h>

static uint32_t be(const uint8_t *p, int n) { uint32_t v = 0; while (n--) v = v << 8 | *p++; return v; }
static uint32_t vlq(const uint8_t **p, const uint8_t *e) {
    uint32_t v = 0;
    while (*p < e) { uint8_t b = *(*p)++; v = v << 7 | (b & 127); if (!(b & 128)) break; }
    return v;
}

bool smf_open(smf_t *s, const uint8_t *d, uint32_t len) {
    memset(s, 0, sizeof *s);
    const uint8_t *e = d + len;
    if (len < 22 || memcmp(d, "MThd", 4)) return false;
    s->division = be(d + 12, 2);
    if (s->division & 0x8000) s->division = 480; // SMPTE files are not supported precisely
    s->tempo = 500000;
    d += 8 + be(d + 4, 4);
    while (d + 8 <= e && s->ntrk < SMF_TRACKS) {
        uint32_t n = be(d + 4, 4);
        if (n > (uint32_t)(e - d - 8)) n = (uint32_t)(e - d - 8);
        if (!memcmp(d, "MTrk", 4)) {
            s->trk[s->ntrk].p = d + 8;
            s->trk[s->ntrk].end = d + 8 + n;
            s->trk[s->ntrk].due = vlq(&s->trk[s->ntrk].p, d + 8 + n);
            s->ntrk++;
        }
        d += 8 + n;
    }
    return s->ntrk > 0;
}

static void event(smf_t *s, int i) {
    const uint8_t **p = &s->trk[i].p, *e = s->trk[i].end;
    uint8_t b = **p;
    if (b == 0xFF) {
        uint8_t t = (*p)[1];
        *p += 2;
        uint32_t n = vlq(p, e);
        if (t == 0x51 && n == 3) s->tempo = be(*p, 3);
        if (t == 0x2F) { *p = e; return; }
        *p += n;
    } else if (b == 0xF0 || b == 0xF7) {
        (*p)++;
        uint32_t n = vlq(p, e);
        if (b == 0xF0 && n < 255) {
            uint8_t m[256];
            m[0] = 0xF0;
            memcpy(m + 1, *p, n);
            synth_sysex(m, (int)n + 1);
        }
        *p += n;
    } else {
        if (b & 0x80) { s->trk[i].run = b; (*p)++; }
        uint8_t r = s->trk[i].run;
        if (r < 0x80) { *p = e; return; }
        int n = (r & 0xE0) == 0xC0 ? 1 : 2;
        synth_midi(r, (*p)[0], n == 2 ? (*p)[1] : 0);
        *p += n;
    }
    if (*p < e) s->trk[i].due += vlq(p, e);
}

bool smf_run(smf_t *s, float sec) {
    if (s->done) return false;
    s->frac += (double)sec * 1e6 / s->tempo * s->division;
    for (;;) {
        uint32_t next = UINT32_MAX;
        for (int i = 0; i < s->ntrk; i++)
            if (s->trk[i].p < s->trk[i].end && s->trk[i].due < next) next = s->trk[i].due;
        if (next == UINT32_MAX) { s->done = true; return false; }
        if ((double)(next - s->tick) > s->frac) return true;
        s->frac -= next - s->tick;
        s->tick = next;
        uint32_t tempo = s->tempo;
        for (int i = 0; i < s->ntrk; i++)
            while (s->trk[i].p < s->trk[i].end && s->trk[i].due == next) event(s, i);
        if (tempo != s->tempo) s->frac = s->frac * tempo / s->tempo;
    }
}
