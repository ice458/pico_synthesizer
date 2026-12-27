// Voice engine: two-operator oscillators with band-limited chip waveforms, filter, modulation and mixing.
#include "synth.h"
#include "dsp.h"

synth_stats_t synth_stats;
voice_t voices[VOICE_POOL];
channel_t channels[NUM_CH];
float synth_out[BLOCK * 2];
int16_t synth_out4x[BLOCK * OVERSAMPLE * 2];

// Band-limited waveforms, one table per octave of harmonics (256, 128 .. 1). All have the same length so that every
// shift in the inner loops is a constant.
#define LEVELS 9
#define WAVE_BITS 10
#define WAVE_LEN (1 << WAVE_BITS)
enum { T_SAW, T_SQU, T_TRI, T_TR4, NUM_TABS };
static int16_t wave_mem[NUM_TABS][LEVELS][WAVE_LEN + 1] __attribute__((aligned(4)));
static int16_t sin_mem[2 * WAVE_LEN + 1] __attribute__((aligned(4)));   // for building the tables
static int16_t sin_tab[WAVE_LEN + 1] __attribute__((aligned(4)));

#define FC_STEP 25                       // cents per filter table entry
#define FC_MIN 1500
#define FC_MAX 13400
static float fc_cos[(FC_MAX - FC_MIN) / FC_STEP + 2], fc_sin[(FC_MAX - FC_MIN) / FC_STEP + 2];
static float pan_tab[129];               // sin(0..pi/2)

static float bus[SYNTH_CORES][NUM_BUS][BLOCK * 2];
static uint32_t bus_used[SYNTH_CORES];
enum { DRY, REV, CHO, DLY, NUM_SUMS };
static float sums[SYNTH_CORES][NUM_SUMS][BLOCK * 2]; // per core; added up in sums[0] at the end of the block
static float wet_rev[BLOCK * 2], wet_cho[BLOCK * 2], wet_dly[BLOCK * 2];
static float ch_l[NUM_BUS][3];           // smoothed effect sends
static float drv_z[NUM_CH][4], drv_g[NUM_CH]; // overdrive filters, smoothed volume

static uint16_t job_voice[VOICE_POOL];
static int job_count;
static int job_next, jobs_done, bus_next;
#define FX_JOBS 4
extern float synth_master_gain, synth_master_cents;
extern int synth_active;

static float harmonic(int tab, int h) { // amplitude of sin(h x)
    const float pi = 3.14159265f;
    switch (tab) {
    case T_SAW: return 2 / (pi * h);
    case T_SQU: return h & 1 ? 4 / (pi * h) : 0;
    default: return h & 1 ? (h & 2 ? -8 : 8) / (pi * pi * h * h) : 0;
    }
}

void synth_engine_init(void) {
    static float acc[2048], tr4_s[33];
    for (int i = 0; i <= 2048; i++) sin_mem[i] = (int16_t)lrintf(32767 * sinf(i * (6.2831853f / 2048)));
    for (int i = 0; i <= WAVE_LEN; i++) sin_tab[i] = sin_mem[i * 2];
    // stepped triangle: harmonics of the 32-step 4-bit staircase
    for (int i = 0; i < 32; i++) tr4_s[i] = ((i < 8 ? i + 8 : i < 24 ? 23 - i : i - 24) - 7.5f) / 7.5f;
    for (int t = 0; t < NUM_TABS; t++) {
        memset(acc, 0, sizeof acc);
        int h = 1;
        for (int l = LEVELS - 1; l >= 0; l--) { // add harmonics from the duller tables to the brighter ones
            for (int top = 256 >> l; h <= top; h++) {
                float a = t == T_TR4 ? 0 : harmonic(t, h), b = 0;
                if (t == T_TR4) {
                    if (!(h & 1)) continue;
                    for (int i = 0; i < 32; i++) { // exact Fourier series of the staircase
                        float x0 = h * i * (6.2831853f / 32), x1 = h * (i + 1) * (6.2831853f / 32);
                        a += tr4_s[i] * (cosf(x0) - cosf(x1));
                        b += tr4_s[i] * (sinf(x1) - sinf(x0));
                    }
                    a *= 1 / (3.14159265f * h);
                    b *= 1 / (3.14159265f * h);
                }
                if (a == 0 && b == 0) continue;
                for (int i = 0; i < 2048; i++) {
                    unsigned p = (unsigned)(i * h);
                    acc[i] += (a * sin_mem[p & 2047] + b * sin_mem[(p + 512) & 2047]) * (1 / 32767.0f);
                }
            }
            for (int i = 0; i <= WAVE_LEN; i++) wave_mem[t][l][i] = (int16_t)lrintf(clampf(acc[(i * 2) & 2047] * 27000, -32767, 32767)); // room for the Gibbs overshoot
        }
    }
    for (unsigned i = 0; i < sizeof fc_cos / 4; i++) {
        float w = 6.2831853f * 8.1757989f * powf(2, (FC_MIN + (float)i * FC_STEP) / 1200) / FS;
        if (w > 3.0f) w = 3.0f;
        fc_cos[i] = cosf(w);
        fc_sin[i] = sinf(w);
    }
    for (int i = 0; i <= 128; i++) pan_tab[i] = sinf(i / 128.0f * 1.5707963f);
}

// ---------------------------------------------------------------- inner loops
// Stage 1 writes one block of mono samples (integer, Q28), stage 2 filters or converts it, stage 3 mixes it into the stereo bus.

#if defined(__ARM_FEATURE_DSP)
static inline uint32_t mla(uint32_t a, uint32_t b, uint32_t c) { uint32_t r; __asm__("mla %0, %1, %2, %3" : "=r"(r) : "r"(a), "r"(b), "r"(c)); return r; }
#else
static inline uint32_t mla(uint32_t a, uint32_t b, uint32_t c) { return a * b + c; }
#endif
#define UNROLL _Pragma("GCC unroll 4")

// Linear interpolation, Q30. The weights (1-f) | f << 16 are Q15.
#define W1 0xFFFFu
#define W0 0x7FFFu
static inline int32_t look(const int16_t *tab, uint32_t ph) {
    uint32_t f = (ph >> (32 - WAVE_BITS - 15)) & 0x7FFF;
    return SMUAD(ld32(tab + (ph >> (32 - WAVE_BITS))), mla(f, W1, W0));
}
#define MULHI(a, b) ((int32_t)(((int64_t)(a) * (b)) >> 32))

typedef struct {
    const int16_t *tab, *mtab;
    uint32_t inc1, inc2, duty;
    int32_t pm, a, r;  // phase modulation, and amplitude a + r * osc2 (Q30, Q15)
} osc_t;

static __attribute__((noinline)) void RAMFUNC osc_plain(voice_t *v, const osc_t *o, int32_t *restrict out) {
    const int16_t *t = o->tab;
    uint32_t p = v->p1, inc = o->inc1;
    UNROLL for (int i = 0; i < BLOCK; i++) {
        out[i] = look(t, p) >> 2;
        p += inc;
    }
    v->p1 = p;
}

static __attribute__((noinline)) void RAMFUNC osc_pulse(voice_t *v, const osc_t *o, int32_t *restrict out) { // difference of two saws: any duty cycle, band-limited
    const int16_t *t = o->tab;
    uint32_t p = v->p1, inc = o->inc1, duty = o->duty;
    UNROLL for (int i = 0; i < BLOCK; i++) {
        out[i] = (look(t, p) >> 2) - (look(t, p + duty) >> 2);
        p += inc;
    }
    v->p1 = p;
}

static __attribute__((noinline)) void RAMFUNC osc_mod(voice_t *v, const osc_t *o, int32_t *restrict out) {
    const int16_t *t = o->tab, *mt = o->mtab;
    uint32_t p = v->p1, q = v->p2, inc = o->inc1, inc2 = o->inc2;
    int32_t pm = o->pm, a = o->a, r = o->r;
    UNROLL for (int i = 0; i < BLOCK; i++) {
        int32_t m = look(mt, q) >> 15;
        out[i] = MULHI(look(t, p + (uint32_t)(m * pm)), a + m * r);
        p += inc;
        q += inc2;
    }
    v->p1 = p;
    v->p2 = q;
}

static __attribute__((noinline)) void RAMFUNC osc_rm(voice_t *v, const osc_t *o, int32_t *restrict out) { // ring modulation only
    const int16_t *t = o->tab, *mt = o->mtab;
    uint32_t p = v->p1, q = v->p2, inc = o->inc1, inc2 = o->inc2;
    int32_t a = o->a, r = o->r;
    UNROLL for (int i = 0; i < BLOCK; i++) {
        out[i] = MULHI(look(t, p), a + (look(mt, q) >> 15) * r);
        p += inc;
        q += inc2;
    }
    v->p1 = p;
    v->p2 = q;
}

static __attribute__((noinline)) void RAMFUNC osc_pulse_mod(voice_t *v, const osc_t *o, int32_t *restrict out) {
    const int16_t *t = o->tab, *mt = o->mtab;
    uint32_t p = v->p1, q = v->p2, duty = o->duty;
    for (int i = 0; i < BLOCK; i++) {
        int32_t m = look(mt, q) >> 15;
        uint32_t pp = p + (uint32_t)(m * o->pm);
        out[i] = MULHI((look(t, pp) >> 1) - (look(t, pp + duty) >> 1), o->a + m * o->r) * 2;
        p += o->inc1;
        q += o->inc2;
    }
    v->p1 = p;
    v->p2 = q;
}

static __attribute__((noinline)) void RAMFUNC osc_noise(voice_t *v, const osc_t *o, bool short_period, int32_t *restrict out) { // sample and hold noise, optionally ring modulated
    uint32_t p = v->p1, r = v->rnd, inc = o->inc1;
    int32_t x = v->nval;
    if (short_period) { // 15-bit shift register, taps 0 and 6: 93 steps
        for (int i = 0; i < BLOCK; i++) {
            uint32_t n = p + inc;
            if (n < p) {
                r = r >> 1 | ((r ^ r >> 6) & 1) << 14;
                x = r & 1 ? 0x0C000000 : -0x0C000000;
            }
            p = n;
            out[i] = x;
        }
    } else {
        UNROLL for (int i = 0; i < BLOCK; i++) {
            uint32_t n = p + inc;
            if (n < p) {
                r = r * 1664525u + 1013904223u;
                x = (int32_t)r >> 4;
            }
            p = n;
            out[i] = x;
        }
    }
    if (o->r) {
        uint32_t q = v->p2;
        for (int i = 0; i < BLOCK; i++) {
            out[i] = MULHI(out[i], o->a + (look(o->mtab, q) >> 15) * o->r) * 4;
            q += o->inc2;
        }
        v->p2 = q;
    }
    v->p1 = p;
    v->rnd = r;
    v->nval = x;
}

static void RAMFUNC convert(const int32_t *restrict x, float *restrict y) { UNROLL for (int i = 0; i < BLOCK; i++) y[i] = (float)x[i]; }

static __attribute__((noinline)) void RAMFUNC filter(voice_t *v, int type, const int32_t *restrict x, float *restrict o) {
    float z1 = v->z1, z2 = v->z2;
    const float b0 = v->b0, a1 = v->a1, a2 = v->a2;
#define LOOP(E1, E2)                                      \
    UNROLL for (int i = 0; i < BLOCK; i++) {              \
        float u = (float)x[i] * b0, y = u + z1;           \
        z1 = E1 - a1 * y;                                 \
        z2 = E2 - a2 * y;                                 \
        o[i] = y;                                         \
    }
    if (type == F_LP) LOOP(u + u + z2, u)
    else if (type == F_HP) LOOP(z2 - u - u, u)
    else LOOP(z2, -u)
#undef LOOP
    v->z1 = fabsf(z1) < 1e-10f ? 0 : z1;
    v->z2 = fabsf(z2) < 1e-10f ? 0 : z2;
}

static void RAMFUNC mix(voice_t *v, const float *restrict x, float gl1, float gr1, float *restrict out) {
    float gl = v->gl, gr = v->gr, dl = (gl1 - gl) * (4.0f / BLOCK), dr = (gr1 - gr) * (4.0f / BLOCK);
    for (int i = 0; i < BLOCK / 4; i++) { // gains move in steps of 4 samples
        gl += dl;
        gr += dr;
        float a = x[0], b = x[1], c = x[2], d = x[3];
        float o0 = out[0], o1 = out[1], o2 = out[2], o3 = out[3];
        o0 += a * gl; o1 += a * gr; o2 += b * gl; o3 += b * gr;
        out[0] = o0; out[1] = o1; out[2] = o2; out[3] = o3;
        o0 = out[4]; o1 = out[5]; o2 = out[6]; o3 = out[7];
        o0 += c * gl; o1 += c * gr; o2 += d * gl; o3 += d * gr;
        out[4] = o0; out[5] = o1; out[6] = o2; out[7] = o3;
        x += 4;
        out += 8;
    }
    v->gl = gl1;
    v->gr = gr1;
}

// ---------------------------------------------------------------- modulation

enum { ENV_DELAY, ENV_ATTACK, ENV_HOLD, ENV_DECAY, ENV_SUSTAIN, ENV_RELEASE };
#define DT (BLOCK / FS)

static inline float tri(float p) { return p < 0.25f ? 4 * p : p < 0.75f ? 2 - 4 * p : 4 * p - 4; }

static inline bool driven(const channel_t *c) { return !c->drum && c->tone && c->tone->drive > 0; }

static void RAMFUNC voice_block(voice_t *v, int core) {
    const part_t *z = &v->part;
    const channel_t *c = &channels[v->ch];
    int32_t raw[BLOCK];
    float buf[BLOCK];

    switch (v->stage) {
    case ENV_DELAY:
        v->delay -= DT;
        if (v->delay > 0) { if (v->active == 2) v->active = 3; return; }
        v->stage = ENV_ATTACK;
        // fall through
    case ENV_ATTACK:
        v->amp += v->k_attack * DT;
        if (v->amp >= 1) { v->amp = 1; v->time = 0; v->stage = ENV_HOLD; }
        break;
    case ENV_HOLD:
        v->time += DT;
        if (v->time >= z->h) v->stage = ENV_DECAY;
        break;
    case ENV_DECAY:
        v->db += v->k_decay * DT;
        if (v->db >= z->s) { v->db = z->s; v->stage = ENV_SUSTAIN; }
        break;
    case ENV_SUSTAIN: v->db += v->k_sustain * DT; break;
    case ENV_RELEASE: v->db += v->k_release * DT; break;
    }

    // LFOs: one for tremolo / PWM / wah, one for vibrato (which also carries the mod wheel and aftertouch)
    float ml = 0, vib = 0;
    if (z->trem != 0 || z->pwm != 0 || z->wah != 0) {
        v->lfo += DT * (z->lfo > 0 ? z->lfo : 5.5f);
        if (v->lfo >= 1) v->lfo -= 1;
        ml = tri(v->lfo);
    }
    float press = (float)c->cpress * (1 / 127.0f), pp = (float)c->poly_press[v->key] * (1 / 127.0f);
    float depth = c->mod * (1 / 127.0f) * c->mod_range + (press + pp) * c->cp_vib;
    if (v->vwait > 0) v->vwait -= DT;
    else depth += z->vib + ((int)c->vib_depth - 64) * 0.8f;
    if (depth > 0) {
        v->vlfo += DT * (z->vib > 0 && z->lfo > 0 ? z->lfo : 5.6f) * (c->vib_rate == 64 ? 1 : exp2_fast(((int)c->vib_rate - 64) * (1 / 40.0f)));
        if (v->vlfo >= 1) v->vlfo -= 1;
        vib = tri(v->vlfo) * depth;
    }

    // pitch
    if (v->porta != 0) {
        float d = v->porta_rate * DT;
        v->porta = v->porta > d ? v->porta - d : v->porta < -d ? v->porta + d : 0;
    }
    float cents = v->base_cents + v->pe * 100 + vib + synth_master_cents + press * c->cp_pitch + (v->drum ? 0 : v->porta);
    if (v->drum) cents += c->fine;
    else if (z->fix == 0) cents += c->pitch + c->scale[v->key % 12];
    float fr = exp2_fast(cents * (1 / 1200.0f)) * (8.1757989f / FS); // osc1 frequency / sample rate
    if (fr > 0.98f) fr = 0.98f;

    // osc2 depth
    float dm = v->me * v->bright;
    if (z->md > 0) dm = (z->ms + (1 - z->ms) * v->me) * v->bright;
    float rm = z->rm * (dm > 1 ? 1 : dm), pm = z->pm * dm;
    bool mod = rm != 0 || pm > 0.002f;
    osc_t o;
    o.inc1 = (uint32_t)(fr * 4294967296.0f);
    float f2 = fr * z->rat;
    o.inc2 = f2 < 0.98f ? (uint32_t)(f2 * 4294967296.0f) : 0xFA000000u;
    if (mod) {
        o.mtab = z->mw == SQU ? wave_mem[T_SQU][3] : sin_tab;
        o.pm = (int32_t)(pm * 20861.0f);
        o.a = (int32_t)((1 - fabsf(rm)) * 1073741823.0f);
        o.r = (int32_t)(rm * 32767.0f);
    } else o.r = 0;

    // oscillators
    if (z->w >= NOI) osc_noise(v, &o, z->w == NO2, raw);
    else {
        if (z->w == SIN) o.tab = sin_tab;
        else {
            static const uint8_t tab_of[] = {[SQU] = T_SQU, [SAW] = T_SAW, [TRI] = T_TRI, [PUL] = T_SAW, [TR4] = T_TR4};
            float hm = 0.56f - (mod ? f2 * (1 + pm) : 0); // harmonics that fit
            int l = 0;
            while (l < LEVELS - 1 && (float)(256 >> l) * fr > hm) l++;
            o.tab = wave_mem[tab_of[z->w]][l];
        }
        if (z->w == PUL) {
            float du = (z->duty ? z->duty : 50) + ml * z->pwm;
            o.duty = (uint32_t)(clampf(du, 3, 97) * 42949672.0f);
            if (mod) osc_pulse_mod(v, &o, raw); else osc_pulse(v, &o, raw);
        } else if (!mod) osc_plain(v, &o, raw);
        else if (o.pm) osc_mod(v, &o, raw);
        else osc_rm(v, &o, raw);
        if (!mod) v->p2 += o.inc2 * BLOCK;
    }

    // filter
    float db = v->base_db + v->db;
    int dcut = (int)c->cutoff - 64, dres = (int)c->reso - 64;
    if (z->fc > 0 || v->filter_on || dcut < 0 || dres > 0 || c->soft) {
        if (!v->filter_on || ((v->age ^ synth_stats.blocks) & 1)) { // coefficients move every other block
            float fc = z->fc > 0 ? v->fc_oct + z->fe * v->fe + ml * z->wah : 11.0f; // octaves above 8.176 Hz
            fc = fc * 1200 + dcut * 75.0f - (c->soft ? 700.0f : 0) + press * c->cp_fc;
            fc = clampf(fc, FC_MIN, FC_MAX - 1);
            float t = (fc - FC_MIN) * (1.0f / FC_STEP);
            int i = (int)t;
            t -= (float)i;
            float cs = fc_cos[i] + t * (fc_cos[i + 1] - fc_cos[i]), sn = fc_sin[i] + t * (fc_sin[i + 1] - fc_sin[i]);
            float qdb = clampf(z->q + dres * 0.35f, 0, 36);
            float al = sn * 0.5f * db2lin(3.01f - qdb);
            float ia0 = 1.0f / (1.0f + al);
            v->b0 = z->ft == F_BP ? al * ia0 : (z->ft == F_HP ? 1 + cs : 1 - cs) * 0.5f * ia0;
            v->a1 = -2 * cs * ia0;
            v->a2 = (1 - al) * ia0;
            v->q_db = z->ft != F_BP ? qdb * 0.5f : 0; // keep resonant sounds from jumping out
            v->filter_on = true;
        }
        db += v->q_db;
        filter(v, z->ft, raw, buf);
    } else convert(raw, buf);

    v->me *= v->km;
    v->fe *= v->kf;
    v->pe *= v->kp;

    // level and position
    float gl = 0, gr = 0;
    if (v->active == 2) v->active = 3; // stolen: ramp to zero in this block, then free
    else {
        if (z->trem != 0) db += (1 + ml) * 0.5f * z->trem;
        float g = v->amp * db2lin(-db) * (driven(c) ? 0.3f : c->gain); // volume comes after the overdrive
        v->level = g;
        if (v->stage > ENV_ATTACK && v->db > 78) v->active = 3;
        int pi = (int)(clampf(v->pan + (float)(c->pan - 64), -64, 63) * (128 / 127.0f) + 64.5f);
        g *= 1.0f / 268435456.0f;
        gl = g * pan_tab[128 - pi];
        gr = g * pan_tab[pi];
        if (v->fresh) { // instant attacks start at full level
            v->fresh = false;
            if (v->amp >= 1) { v->gl = gl; v->gr = gr; }
        }
        if (v->active == 3) gl = gr = 0;
    }
    if (!(bus_used[core] >> v->bus & 1)) {
        bus_used[core] |= 1u << v->bus;
        memset(bus[core][v->bus], 0, sizeof bus[0][0]);
    }
    mix(v, buf, gl, gr, bus[core][v->bus]);
}

// Per-channel overdrive: asymmetric soft clipping, then a gentle cabinet roll-off.
static void RAMFUNC overdrive(float drive_db, float *restrict x, float *restrict z) {
    float g = db2lin(drive_db) * 4, og = 0.25f * db2lin(-drive_db * 0.72f);
    for (int s = 0; s < 2; s++) {
        float lp = z[s * 2], dc = z[s * 2 + 1];
        for (int i = s; i < BLOCK * 2; i += 2) {
            float u = x[i] * g + 0.12f;
            u = clampf(u, -1.5f, 1.5f);
            u = u - u * u * u * (4 / 27.0f);
            dc += (u - dc) * 0.002f;
            lp += (u - dc - lp) * 0.55f;
            x[i] = lp * og * 4;
        }
        z[s * 2] = lp;
        z[s * 2 + 1] = dc;
    }
}

// ---------------------------------------------------------------- block scheduling

void RAMFUNC synth_block_begin(void) {
    int n = 0, m = 0;
    for (int i = 0; i < VOICE_POOL; i++) {
        if (voices[i].active == 3) voices[i].active = 0;
        if (voices[i].active) {
            job_voice[n++] = (uint16_t)i;
            m += voices[i].active == 1;
        }
    }
    synth_active = m;
    synth_stats.voices = (uint32_t)m;
    if ((uint32_t)m > synth_stats.peak_voices) synth_stats.peak_voices = (uint32_t)m;
    synth_stats.blocks++;
    job_count = n;
    jobs_done = bus_next = 0;
    bus_used[0] = bus_used[1] = 0; // here, not in work(): core 1 may still be waking up when core 0 needs both
    __atomic_store_n(&job_next, 0, __ATOMIC_RELEASE);
}

// Channel strip: join both cores' buses, overdrive, add to the dry mix and the effect sends.
static void RAMFUNC bus_block(int b, int core) {
    const channel_t *c = &channels[b < NUM_CH ? b : 0];
    float t[3] = {0, 0, 0};
    if (b < NUM_CH) {
        float r = c->rev * (1 / 127.0f);
        t[0] = 0.5f * r + 0.55f * r * r;
        t[1] = c->cho * (1 / 127.0f);
        t[2] = c->dly * (1 / 127.0f);
    }
    uint32_t in0 = bus_used[0] >> b & 1, in1 = bus_used[1] >> b & 1;
    if (!(in0 | in1)) { memcpy(ch_l[b], t, sizeof t); return; }
    float *p = bus[in0 ? 0 : 1][b];
    if (in0 & in1) {
        const float *q = bus[1][b];
        UNROLL for (int i = 0; i < BLOCK * 2; i++) p[i] += q[i];
    }
    if (b < NUM_CH && driven(c)) {
        overdrive(c->tone->drive, p, drv_z[b]);
        float g = drv_g[b], d = (c->gain * (1 / 0.3f) - g) * (1.0f / BLOCK);
        for (int i = 0; i < BLOCK * 2; i += 2) { g += d; p[i] *= g; p[i + 1] *= g; }
        drv_g[b] = g;
    }
    float *dry = sums[core][DRY];
    UNROLL for (int i = 0; i < BLOCK * 2; i++) dry[i] += p[i];
    for (int k = 0; k < 3; k++) {
        float g = ch_l[b][k], d = (t[k] - g) * (1.0f / BLOCK), *out = sums[core][REV + k];
        ch_l[b][k] = t[k];
        if (g == 0 && d == 0) continue;
        UNROLL for (int i = 0; i < BLOCK * 2; i += 2) {
            float x = p[i] * g, y = p[i + 1] * g;
            out[i] += x;
            out[i + 1] += y;
            g += d;
        }
    }
}

// Runs on both cores at once. Each takes the next job as soon as it is free: first the effects (which work on the previous
// block's sums) and the voices, then, once all voices are finished, the channel strips.
void RAMFUNC synth_block_work(int core) {
    int total = job_count + FX_JOBS;
    for (;;) {
        int j = __atomic_fetch_add(&job_next, 1, __ATOMIC_ACQ_REL);
        if (j >= total) break;
        switch (j) {
        case 0: fx_reverb(sums[0][REV], wet_rev); break;
        case 1: fx_output(sums[0][DRY], synth_master_gain, synth_out, synth_out4x); break;
        case 2: fx_chorus(sums[0][CHO], wet_cho); break;
        case 3: fx_delay(sums[0][DLY], wet_dly); break;
        default: voice_block(&voices[job_voice[j - FX_JOBS]], core);
        }
        __atomic_fetch_add(&jobs_done, 1, __ATOMIC_ACQ_REL);
    }
    while (__atomic_load_n(&jobs_done, __ATOMIC_ACQUIRE) < total) {}
    memset(sums[core], 0, sizeof sums[core]); // the effects are done with it
    for (;;) {
        int b = __atomic_fetch_add(&bus_next, 1, __ATOMIC_ACQ_REL);
        if (b >= NUM_BUS) return;
        bus_block(b, core);
    }
}

void RAMFUNC synth_block_end(void) {
    float cr = fx.chorus_to_rev, dr = fx.delay_to_rev;
    UNROLL for (int i = 0; i < BLOCK * 2; i++) {
        sums[0][DRY][i] += sums[1][DRY][i] + wet_rev[i] + wet_cho[i] + wet_dly[i];
        sums[0][REV][i] += sums[1][REV][i] + wet_cho[i] * cr + wet_dly[i] * dr;
        sums[0][CHO][i] += sums[1][CHO][i];
        sums[0][DLY][i] += sums[1][DLY][i];
    }
}
