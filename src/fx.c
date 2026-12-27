// Reverb (8-line feedback delay network), chorus, tempo delay, master EQ, look-ahead limiter and the 4x DAC interpolator.
#include "synth.h"
#include "dsp.h"

fx_params_t fx;

// ---------------------------------------------------------------- reverb
#define LINES 8
#define LINE_MAX 3072
#define AP 4
#define AP_MAX 512
#define PRE_MAX 4096
static float line[LINES][LINE_MAX];
static float ap[AP][AP_MAX];
static float pre[PRE_MAX];
static float lp[LINES], fbk[LINES], damp, rev_gain, hp_x, hp_y;
static int len[LINES], ap_len[AP], pre_len;
static uint32_t rpos;
static float rlfo;

// ---------------------------------------------------------------- chorus / delay
#define CHO_LEN 4096
static float cho_buf[CHO_LEN];
static uint32_t cho_pos;
static float cho_phase;
#define DLY_LEN 24000 // runs at half rate, 16 bit: 1 s in 48 KB
static int16_t dly_buf[DLY_LEN];
static int dly_pos;
static float dly_zl, dly_zr, dly_in;

// ---------------------------------------------------------------- output stage
#define HB1 12
#define HB2 4
static float hb1[HB1], hb2[HB2];
static float up1[2][64 + 2 * HB1 * 2], up2[2][128 + 2 * HB2 * 2];
static float look[BLOCK * 2], lim_gain = 1, lim_next = 1, out_gain;
static float eq_c[2][3], eq_z[2][2];
static bool eq_on;
static float ns_e1[2], ns_e2[2];
static uint32_t dith = 1;

static float bessel_i0(float x) { float s = 1, t = 1; for (int k = 1; k < 30; k++) { t *= x / (2 * k); s += t * t; } return s; }
static void halfband(float *h, int n, float beta) { // odd taps of a unity-gain interpolating half-band filter
    float s = 0;
    for (int i = 0; i < n; i++) {
        float t = (float)(2 * i + 1) * 0.5f, r = (float)(2 * i + 1) / (2 * n);
        h[i] = sinf(3.14159265f * t) / (3.14159265f * t) * bessel_i0(beta * sqrtf(1 - r * r)) / bessel_i0(beta);
        s += 2 * h[i];
    }
    for (int i = 0; i < n; i++) h[i] /= s;
}

void fx_init(void) {
    halfband(hb1, HB1, 6.5f);
    halfband(hb2, HB2, 6.0f);
    memset(line, 0, sizeof line);
    lim_gain = lim_next = 1;
}

static void shelf(float *c, float f, float db, bool high) { // first order: y = x + g*band
    float g = tanf(3.14159265f * f / FS);
    c[0] = g / (1 + g);
    c[1] = db2lin(db) - 1;
    c[2] = high;
}

void fx_update(void) {
    static const uint16_t base[LINES] = {1427, 1637, 1801, 1999, 2203, 2411, 2689, 2953}, apl[AP] = {149, 211, 337, 467};
    static const float at_time = 6.9078f;
    if (fx.reverb_type < 6) {
        float t60 = clampf(fx.reverb_time, 0.1f, 20);
        for (int i = 0; i < LINES; i++) {
            len[i] = (int)(base[i] * clampf(fx.reverb_size, 0.3f, 1)) | 1;
            fbk[i] = expf(-at_time * (float)len[i] / (FS * t60));
        }
        rev_gain = fx.reverb_level * 0.55f / sqrtf(clampf(t60, .5f, 8));
    } else {
        for (int i = 0; i < LINES; i++) len[i] = base[i] | 1;
    }
    for (int i = 0; i < AP; i++) ap_len[i] = apl[i];
    pre_len = clampi((int)(fx.reverb_predelay_ms * 0.001f * FS), 1, PRE_MAX - 2);
    damp = clampf(fx.reverb_damp, 0, 0.95f);
    static const float lf[2] = {200, 400}, hf[2] = {3000, 6000};
    eq_on = fx.eq_low_db != 0 || fx.eq_high_db != 0;
    shelf(eq_c[0], lf[fx.eq_low_freq & 1], fx.eq_low_db, false);
    shelf(eq_c[1], hf[fx.eq_high_freq & 1], fx.eq_high_db, true);
}

void RAMFUNC fx_reverb(const float *in, float *out) {
    if (fx.reverb_type >= 6) { // GS "delay" and "panning delay" live in the reverb slot; reuse one long line pair
        static float z;
        int d = clampi((int)(fx.reverb_time * FS / 4), 64, LINES * LINE_MAX / 4 - 1);
        float *b = &line[0][0];
        // decimated by 4 to reach 0.5 s inside the reverb memory
        static uint32_t w;
        bool pan = fx.reverb_type == 7;
        static int side, cnt;
        for (int i = 0; i < BLOCK; i += 4) {
            float x = 0;
            for (int k = 0; k < 4; k++) x += in[2 * (i + k)] + in[2 * (i + k) + 1];
            uint32_t r = (w + LINES * LINE_MAX - (uint32_t)d) % (LINES * LINE_MAX);
            float y = b[r];
            float yn = b[(r + 1) % (LINES * LINE_MAX)];
            b[w] = x * 0.125f + y * 0.4f;
            w = (w + 1) % (LINES * LINE_MAX);
            if (++cnt >= d) { cnt = 0; side ^= 1; }
            float gl = (pan ? (side ? 1.0f : 0.15f) : 0.7f) * fx.reverb_level, gr = (pan ? (side ? 0.15f : 1.0f) : 0.7f) * fx.reverb_level;
            for (int k = 0; k < 4; k++) {
                float v = y + (yn - y) * (float)k * 0.25f;
                z += 0.4f * (v - z);
                out[2 * (i + k)] = z * gl;
                out[2 * (i + k) + 1] = z * gr;
            }
        }
        return;
    }
    // slow modulation of two lines breaks up metallic modes
    rlfo += BLOCK * 0.7f / FS;
    if (rlfo >= 1) rlfo -= 1;
    float m = (rlfo < 0.5f ? rlfo * 4 - 1 : 3 - rlfo * 4) * 6 + 8;
    int mi = (int)m;
    float mf = m - (float)mi;
    const float k1 = 1 - damp, k2 = damp;
    uint32_t p = rpos;
    float l0 = lp[0], l1 = lp[1], l2 = lp[2], l3 = lp[3], l4 = lp[4], l5 = lp[5], l6 = lp[6], l7 = lp[7];
    static uint32_t wp[LINES], ap_p[AP];
    for (int i = 0; i < BLOCK; i++) {
        float x = in[2 * i] + in[2 * i + 1];
        // DC / rumble cut, then predelay
        hp_y = x - hp_x + 0.985f * hp_y;
        hp_x = x;
        pre[p & (PRE_MAX - 1)] = hp_y;
        x = pre[(p - (uint32_t)pre_len) & (PRE_MAX - 1)];
        for (int a = 0; a < AP; a++) {
            float *q = &ap[a][ap_p[a]];
            float d = *q, v = x - 0.62f * d;
            *q = v;
            x = d + 0.62f * v;
            if (++ap_p[a] >= (uint32_t)ap_len[a]) ap_p[a] = 0;
        }
#define TAP(n, st)                                   \
    float *q##n = &line[n][wp[n]];                   \
    st = *q##n * k1 + st * k2;                       \
    float d##n = st * fbk[n];
        TAP(0, l0) TAP(1, l1) TAP(2, l2) TAP(3, l3) TAP(4, l4) TAP(5, l5) TAP(6, l6) TAP(7, l7)
#undef TAP
        // fractional, moving extra delay on line 7
        {
            int r = (int)wp[7] + mi;
            if (r >= len[7]) r -= len[7];
            int r2 = r + 1 >= len[7] ? 0 : r + 1;
            l7 += (line[7][r] + mf * (line[7][r2] - line[7][r]) - *q7) * k1;
            d7 = l7 * fbk[7];
        }
        out[2 * i] = (d0 - d2 + d4 - d6 + 0.5f * (d1 + d7)) * rev_gain;
        out[2 * i + 1] = (d1 - d3 + d5 - d7 + 0.5f * (d0 + d6)) * rev_gain;
        float s = (d0 + d1 + d2 + d3 + d4 + d5 + d6 + d7) * 0.25f; // Householder feedback matrix
        *q0 = x + d0 - s; *q1 = x + d1 - s; *q2 = d2 - s - x; *q3 = d3 - s - x;
        *q4 = x + d4 - s; *q5 = d5 - s - x; *q6 = x + d6 - s; *q7 = d7 - s - x;
        for (int n = 0; n < LINES; n++)
            if (++wp[n] >= (uint32_t)len[n]) wp[n] = 0;
        p++;
    }
    rpos = p;
    lp[0] = l0; lp[1] = l1; lp[2] = l2; lp[3] = l3; lp[4] = l4; lp[5] = l5; lp[6] = l6; lp[7] = l7;
}

static inline float cho_tap(float d) {
    int i = (int)d;
    float f = d - (float)i;
    float a = cho_buf[(cho_pos - (uint32_t)i) & (CHO_LEN - 1)], b = cho_buf[(cho_pos - (uint32_t)i - 1) & (CHO_LEN - 1)];
    return a + f * (b - a);
}
static inline float sine01(float p) { p -= (float)(int)p; float x = p < .5f ? p * 4 - 1 : 3 - p * 4; return x * (1.5f - 0.5f * x * x); }

void RAMFUNC fx_chorus(const float *in, float *out) {
    float base = fx.chorus_delay_ms * 0.001f * FS, dep = fx.chorus_depth_ms * 0.001f * FS;
    float step = fx.chorus_rate / FS, ph = cho_phase, lev = fx.chorus_level * 0.75f, fb = fx.chorus_fb;
    if (base + 2 * dep > CHO_LEN - 8) base = CHO_LEN - 8 - 2 * dep;
    if (base < 4) base = 4;
    // the LFO is evaluated per block edge and interpolated
    float d0[4], d1[4], e = ph + step * BLOCK;
    static const float ofs[4] = {0, 0.25f, 0.5f, 0.75f};
    for (int k = 0; k < 4; k++) { d0[k] = base + dep * (1 + sine01(ph + ofs[k])); d1[k] = (base + dep * (1 + sine01(e + ofs[k])) - d0[k]) / BLOCK; }
    for (int i = 0; i < BLOCK; i++) {
        float a = cho_tap(d0[0]), b = cho_tap(d0[1]), c = cho_tap(d0[2]), d = cho_tap(d0[3]);
        for (int k = 0; k < 4; k++) d0[k] += d1[k];
        cho_pos++;
        cho_buf[cho_pos & (CHO_LEN - 1)] = (in[2 * i] + in[2 * i + 1]) * 0.7f + a * fb;
        out[2 * i] = (a + 0.6f * b) * lev;
        out[2 * i + 1] = (c + 0.6f * d) * lev;
    }
    cho_phase = e >= 1 ? e - 1 : e;
}

void RAMFUNC fx_delay(const float *in, float *out) {
    int dc = clampi((int)(fx.delay_ms * 0.0005f * FS), 1, DLY_LEN - 1);
    int dl = clampi((int)((float)dc * fx.delay_ratio_l), 1, DLY_LEN - 1), dr = clampi((int)((float)dc * fx.delay_ratio_r), 1, DLY_LEN - 1);
    float lc = fx.delay_level * fx.delay_lev_c, ll = fx.delay_level * fx.delay_lev_l, lr = fx.delay_level * fx.delay_lev_r;
    for (int i = 0; i < BLOCK; i += 2) {
        int w = dly_pos;
#define RD(n) (float)dly_buf[(w - (n)) < 0 ? w - (n) + DLY_LEN : w - (n)] * (1 / 16384.0f)
        float c = RD(dc), l = RD(dl), r = RD(dr);
        dly_in += 0.6f * ((in[2 * i] + in[2 * i + 1] + in[2 * i + 2] + in[2 * i + 3]) * 0.35f - dly_in);
        float v = (dly_in + c * fx.delay_fb) * 16384.0f;
        dly_buf[w] = (int16_t)clampf(v, -32767, 32767);
        dly_pos = w + 1 >= DLY_LEN ? 0 : w + 1;
        c *= lc;
        float yl = c + l * ll, yr = c + r * lr;
        out[2 * i] = 0.5f * (yl + dly_zl); out[2 * i + 1] = 0.5f * (yr + dly_zr);
        out[2 * i + 2] = dly_zl = yl; out[2 * i + 3] = dly_zr = yr;
    }
}

static float RAMFUNC peak(const float *x, int n) {
    float m = 0;
    for (int i = 0; i < n; i++) { float a = fabsf(x[i]); if (a > m) m = a; }
    return m;
}

void RAMFUNC fx_output(const float *mix, float master, float *o48, int16_t *o4x) {
    // `look` holds the previous block; its gain ramp already knows the peak of the new one
    static float cur[BLOCK * 2];
    float g0 = out_gain, g1 = master * 0.75f, dg = (g1 - g0) / BLOCK;
    out_gain = g1;
    for (int i = 0; i < BLOCK; i++) {
        float l = mix[2 * i] * g0, r = mix[2 * i + 1] * g0;
        g0 += dg;
        if (eq_on) {
            for (int s = 0; s < 2; s++) {
                float a = eq_c[s][0], g = eq_c[s][1];
                eq_z[s][0] += a * (l - eq_z[s][0]);
                eq_z[s][1] += a * (r - eq_z[s][1]);
                if (s == 0) { l += g * eq_z[s][0]; r += g * eq_z[s][1]; }
                else { l += g * (l - eq_z[s][0]); r += g * (r - eq_z[s][1]); }
            }
        }
        cur[2 * i] = l; cur[2 * i + 1] = r;
    }
    float pk = peak(cur, BLOCK * 2);
    float want = pk > 0.89f ? 0.89f / pk : 1.0f;
    float end = lim_next < want ? lim_next : want;      // must suit both this block and the next
    float rel = lim_gain + (1 - lim_gain) * 0.006f;      // ~220 ms recovery
    if (end > rel) end = rel;
    float g = lim_gain, d = (end - g) / BLOCK;
    lim_gain = end;
    lim_next = want;
    for (int i = 0; i < BLOCK; i++) {
        g += d;
        o48[2 * i] = look[2 * i] * g;
        o48[2 * i + 1] = look[2 * i + 1] * g;
    }
    memcpy(look, cur, sizeof look);

    // 48k -> 96k -> 192k half-band interpolation, then 2nd-order noise shaping to 16 bit
    for (int c = 0; c < 2; c++) {
        float *x = up1[c], *y = up2[c];
        memmove(x, x + BLOCK, 2 * HB1 * sizeof(float));
        for (int i = 0; i < BLOCK; i++) x[2 * HB1 + i] = o48[2 * i + c];
        memmove(y, y + 2 * BLOCK, 2 * HB2 * sizeof(float));
        float *w = y + 2 * HB2;
        for (int i = 0; i < BLOCK; i++) {
            const float *a = x + i + HB1, *b = a + 1;
            float s = 0;
            for (int k = 0; k < HB1; k += 4)
                s += hb1[k] * (a[-k] + b[k]) + hb1[k + 1] * (a[-k - 1] + b[k + 1]) + hb1[k + 2] * (a[-k - 2] + b[k + 2]) + hb1[k + 3] * (a[-k - 3] + b[k + 3]);
            w[2 * i] = a[0] * 32000.0f;
            w[2 * i + 1] = s * 32000.0f;
        }
        float e1 = ns_e1[c], e2 = ns_e2[c];
        uint32_t rn = dith;
        int16_t *o = o4x + c;
        for (int i = 0; i < 2 * BLOCK; i++) {
            const float *a = y + i + HB2, *b = a + 1;
            float t[2] = {a[0], hb2[0] * (a[0] + b[0]) + hb2[1] * (a[-1] + b[1]) + hb2[2] * (a[-2] + b[2]) + hb2[3] * (a[-3] + b[3])};
            for (int k = 0; k < 2; k++) {
                rn = rn * 1664525u + 1013904223u;
                float v = t[k] - 1.6f * e1 + 0.72f * e2;
                int q = (int)(v + (float)(int32_t)rn * (0.5f / 2147483648.0f) + 40000.5f) - 40000;
                q = clampi(q, -32768, 32767);
                float e = (float)q - v;
                e = clampf(e, -2, 2);
                e2 = e1; e1 = e;
                *o = (int16_t)q;
                o += 2;
            }
        }
        ns_e1[c] = e1; ns_e2[c] = e2; dith = rn;
    }
}
