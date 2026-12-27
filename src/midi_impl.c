// MIDI implementation: channel state, note handling, voice allocation, GM/GM2/GS/XG system exclusive.
#include "synth.h"
#include "dsp.h"

void synth_engine_init(void);
float synth_master_gain = 1, synth_master_cents;

static uint32_t age;
int synth_active; // sounding voices; recounted at every block, kept up to date in between
static int voice_limit = MAX_VOICES;
static int mode;
static float m_vol = 1, m_fine, m_coarse;
static uint32_t rnd = 12345;

typedef struct { int8_t pitch; uint8_t level, pan, rev, cho, excl; } drum_edit_t;
static drum_edit_t drum_edit[2][128];

enum { ENV_DELAY, ENV_ATTACK, ENV_HOLD, ENV_DECAY, ENV_SUSTAIN, ENV_RELEASE };

// ---------------------------------------------------------------- presets

static const tone_t *find(int bank, int prog) {
    for (int i = 0; i < num_tones; i++)
        if (tones[i].bank == bank && tones[i].prog == prog) return &tones[i];
    return 0;
}
static int16_t drum_index[9][128]; // kit number / 8 (8: the 808 kit, number 25), key

static void select_preset(channel_t *c) {
    if (c->drum) {
        int k = c->prog;
        if (mode == 3) k = k >= 48 ? 48 : k; // XG kit numbers match GS up to the classic kit
        c->kit = (uint8_t)(k == 25 ? 8 : k < 64 ? k >> 3 : 0);
        return;
    }
    int b = c->bank_msb;
    if (b == 121 || (mode == 3 && b == 0)) { // GM2 / XG variations come in the LSB; the nearest GS ones are at 8
        b = c->bank_lsb;
        if (b == 1 || b == 2) b = 8;
    }
    const tone_t *p = find(b, c->prog);      // GS rule: fall back to the sub-capital, then the capital tone
    if (!p) p = find(b & ~7, c->prog);
    if (!p) p = find(0, c->prog);
    c->tone = p;
}

// ---------------------------------------------------------------- channel state

static void refresh(channel_t *c) {
    float v = c->vol * (1 / 127.0f), e = c->expr * (1 / 127.0f);
    c->gain = v * v * e * e * (c->soft ? 0.7f : 1.0f);
    c->pitch = (float)c->bend * (1 / 8192.0f) * c->bend_range * 100 + c->fine + c->coarse * 100;
}

static void refresh_master(void) {
    synth_master_gain = m_vol * m_vol;
    synth_master_cents = m_fine + m_coarse * 100;
}

static void reset_controllers(channel_t *c) { // RP-015
    c->mod = 0; c->expr = 127; c->hold = c->sost = c->soft = 0;
    c->porta_on = 0; c->porta_src = 255; c->cpress = 0; c->bend = 0;
    memset(c->poly_press, 0, sizeof c->poly_press);
    c->rpn_msb = c->rpn_lsb = c->nrpn_msb = c->nrpn_lsb = 127;
    refresh(c);
}

static void reverb_macro(int t) {
    static const float rt[8] = {0.75f, 1.0f, 1.35f, 1.8f, 2.5f, 1.9f, 0, 0}, dp[8] = {.45f, .42f, .38f, .36f, .34f, .16f, 0, 0},
                       sz[8] = {.45f, .6f, .75f, .92f, 1.0f, .7f, 1, 1}, pd[8] = {2, 5, 8, 14, 20, 4, 0, 0};
    t &= 7;
    fx.reverb_type = (uint8_t)t;
    fx.reverb_time = rt[t]; fx.reverb_damp = dp[t]; fx.reverb_size = sz[t]; fx.reverb_predelay_ms = pd[t];
    if (t >= 6) { fx.reverb_time = 0.34f; }
    fx.reverb_level = 1;
}

static float cho_ms(int v) { return v < 100 ? 1 + v * 0.13f : 14 + (float)(v - 100) * 0.55f; }
static void chorus_macro(int t) {
    static const uint8_t m[8][4] = {{0, 112, 3, 5}, {5, 80, 9, 19}, {8, 80, 3, 19}, {16, 64, 9, 16}, {64, 127, 2, 24}, {112, 20, 1, 5}, {0, 127, 0, 127}, {80, 127, 0, 127}};
    t &= 7;
    fx.chorus_fb = m[t][0] * (0.9f / 127);
    fx.chorus_delay_ms = cho_ms(m[t][1]);
    fx.chorus_rate = m[t][2] * 0.122f;
    fx.chorus_depth_ms = t >= 6 ? 0 : (m[t][3] + 1) * 0.12f;
    fx.chorus_to_rev = 0;
    fx.chorus_level = 1;
}

static float dly_ms(int v) { // SC-88 delay time table, piecewise
    static const uint8_t b[] = {1, 20, 35, 45, 55, 70, 80, 90, 100, 115};
    static const float t[] = {0.1f, 2, 5, 10, 20, 50, 100, 200, 500, 1000}, s[] = {.1f, .2f, .5f, 1, 2, 5, 10, 30, 33, 0};
    int i = 9;
    while (i > 0 && v < b[i]) i--;
    return clampf(t[i] + (float)(v - b[i]) * s[i], 0.1f, 960);
}

static void delay_macro(int t) {
    static const uint8_t m[10][3] = {{97, 80, 0}, {106, 80, 0}, {115, 72, 0}, {83, 72, 0}, {105, 64, 1}, {109, 64, 1}, {115, 64, 1}, {93, 64, 1}, {109, 60, 2}, {109, 80, 1}};
    if (t > 9) t = 0;
    fx.delay_ms = dly_ms(m[t][0]);
    fx.delay_fb = clampf((m[t][1] - 64) * (1 / 64.0f) + (t >= 4 ? 0.3f : 0.15f), 0, .9f);
    fx.delay_ratio_l = m[t][2] ? 0.5f : 1;
    fx.delay_ratio_r = 1;
    fx.delay_lev_c = m[t][2] ? 0 : 1;
    fx.delay_lev_l = fx.delay_lev_r = m[t][2] ? 1 : 0;
    fx.delay_level = 0.5f;
    fx.delay_to_rev = 0.0f;
}

void synth_reset(int md) {
    mode = md;
    synth_all_off();
    for (int i = 0; i < NUM_CH; i++) {
        channel_t *c = &channels[i];
        memset(c, 0, sizeof *c);
        c->vol = 100; c->pan = 64; c->rev = 40; c->cho = 0;
        c->cutoff = c->reso = c->attack = c->decay = c->release = c->vib_rate = c->vib_depth = c->vib_delay = 64;
        c->bend_range = 2; c->mod_range = 50;
        c->cp_vib = 0;
        c->rx_ch = (uint8_t)i; c->key_hi = 127; c->vel_depth = c->vel_offset = 64;
        c->drum = i == 9;
        c->last_key = 255;
        reset_controllers(c);
        select_preset(c);
    }
    for (int m = 0; m < 2; m++)
        for (int k = 0; k < 128; k++) drum_edit[m][k] = (drum_edit_t){0, 127, 255, 127, 0, 255};
    m_vol = 1; m_fine = m_coarse = 0;
    refresh_master();
    reverb_macro(4);
    chorus_macro(2);
    delay_macro(0);
    fx.eq_low_db = fx.eq_high_db = 0; fx.eq_low_freq = fx.eq_high_freq = 0;
    fx_update();
}

void synth_init(void) {
    memset(drum_index, -1, sizeof drum_index);
    for (int i = 0; i < num_drums; i++) drum_index[drums[i].kit][drums[i].key] = (int16_t)i;
    synth_engine_init();
    fx_init();
    synth_reset(0);
    synth_stats.limit = (uint32_t)voice_limit;
}

// ---------------------------------------------------------------- voices

static void release_voice(voice_t *v) {
    v->released = true;
    v->sustained = false;
    if (v->stage == ENV_DELAY) { v->active = 3; synth_active--; return; }
    if (v->stage == ENV_ATTACK && v->amp < 1) {
        v->db = v->amp > 1e-4f ? -6.0206f * log2f(v->amp) : 90;
        v->amp = 1;
    }
    v->stage = ENV_RELEASE;
}

static void note_off_voice(voice_t *v) {
    if (v->released || v->active != 1) return;
    if (v->part.oneshot) return;
    if (channels[v->ch].hold >= 64 || v->sostenuto) { v->sustained = true; return; }
    release_voice(v);
}

static void kill(voice_t *v) { if (v->active == 1) { v->active = 2; synth_active--; } }

void synth_all_off(void) { for (int i = 0; i < VOICE_POOL; i++) kill(&voices[i]); }

// Lower the limit when the CPU cannot keep up, let it recover later (called by the platform).

static void steal_one(void) {
    voice_t *best = 0;
    float bs = 1e30f;
    for (int i = 0; i < VOICE_POOL; i++) {
        voice_t *v = &voices[i];
        if (v->active != 1) continue;
        float s = v->level * (v->released ? 0.25f : v->sustained ? 0.6f : 1.0f) * (v->drum ? 2.0f : 1.0f);
        uint32_t a = age - v->age;
        if (a < 8) s = s * 4 + 1; // notes of the current chord have no level yet
        else if (a > 200) s *= 0.7f;
        if (s < bs) { bs = s; best = v; }
    }
    if (best) { kill(best); synth_stats.steals++; }
}

void synth_set_voice_limit(int n) {
    voice_limit = clampi(n, 16, MAX_VOICES);
    synth_stats.limit = (uint32_t)voice_limit;
    for (int a = synth_active; a > voice_limit; a--) steal_one();
}

static voice_t *alloc_voice(void) {
    if (synth_active >= voice_limit) steal_one();
    static int next;
    for (int i = 0; i < VOICE_POOL; i++) {
        if (++next >= VOICE_POOL) next = 0;
        if (!voices[next].active) return &voices[next];
    }
    return 0; // more than 32 steals within one block: drop the note
}

static float decay_factor(float t) { return t > 0 ? exp2_fast(-1.4427f * (BLOCK / FS) / t) : 1; }

static void start_voice(int chn, channel_t *c, const part_t *z, float trim, int key, int vel, float glide) {
    voice_t *v = alloc_voice();
    if (!v) return;
    const drum_edit_t *de = c->drum ? &drum_edit[c->drum - 1][key] : 0;
    memset(v, 0, sizeof *v);
    v->part = *z;
    v->ch = (uint8_t)chn; v->key = (uint8_t)key; v->vel = (uint8_t)vel;
    v->drum = c->drum != 0;
    v->age = age;
    v->bus = (uint8_t)chn;
    if (de && de->rev < 24) v->bus = NUM_CH;
    v->fresh = true;
    rnd = rnd * 1103515245u + 12345;
    v->rnd = z->w == NO2 ? 1 : rnd | 1;
    v->nval = z->w == NO2 ? 0x0C000000 : (int32_t)rnd >> 4;
    if (z->cents != 0 && !c->drum) v->p1 = rnd; // detuned layers must not start in phase
    // level: 40 log10 velocity curve, a little flatter than the standard so quiet notes keep their edge
    float vl = log2f(vel * (1 / 127.0f));
    v->base_db = trim + z->db - 10.5f * vl;
    if (de) v->base_db -= 12.0412f * log2f((float)(de->level ? de->level : 1) * (1 / 127.0f));
    v->base_cents = (z->fix > 0 ? z->fix : (float)key) * 100 + z->semi * 100 + z->cents + (de ? de->pitch * 100.0f : 0);
    v->bright = z->vs > 0 ? exp2_fast(vl * z->vs * 1.5f) : 1;
    if (z->fc > 0) v->fc_oct = log2f(z->fc * (1 / 8.1757989f)) + (z->fix > 0 ? 0 : (float)(key - 60) * z->fk * (1 / 12.0f)) + vl * z->vs * 1.5f;
    v->me = v->fe = 1;
    v->pe = z->pe;
    v->km = decay_factor(z->md); v->kf = decay_factor(z->fd); v->kp = decay_factor(z->pt);
    v->pan = z->pan;
    if (de && de->pan != 255) {
        if (de->pan == 0) v->pan = (float)((rnd >> 16) & 127) - 64;
        else v->pan = (float)(de->pan - 64);
    }
    // envelope speeds, scaled by the key and the part's attack/decay/release edits
    float ka = exp2_fast(((int)c->attack - 64) * (1 / 12.0f)), kd = exp2_fast(-((int)c->decay - 64) * (1 / 14.0f)), kr = exp2_fast(-((int)c->release - 64) * (1 / 14.0f));
    if (z->ks != 0) kd *= exp2_fast((float)(key - 60) * z->ks * (1 / 24.0f));
    float at = z->a;
    if (c->attack > 64 && at < 0.01f) at = 0.01f;
    at *= ka;
    v->k_attack = 1 / (at < 1e-4f ? 1e-4f : at);
    v->k_decay = z->d > 0 ? z->s / z->d * kd : 1e6f;
    v->k_sustain = z->sr * kd;
    v->k_release = 60 / (z->r > 0 ? z->r : 0.04f) * kr;
    v->stage = z->dl > 0 ? ENV_DELAY : ENV_ATTACK;
    v->delay = z->dl;
    v->vwait = z->vdel * exp2_fast(((int)c->vib_delay - 64) * (1 / 16.0f));
    if (c->vib_delay > 64) v->vwait += (float)(c->vib_delay - 64) * 0.02f;
    if (glide != 0) {
        v->porta = glide * 100;
        // CC5 maps to 5 ms .. 5 s per octave
        v->porta_rate = 1200 / (0.005f * exp2_fast(c->porta_time * (10 / 127.0f)));
    }
    v->level = 1e-3f;
    v->active = 1;
    synth_active++;
}

static void note_on(int chn, int key, int vel) {
    channel_t *c = &channels[chn];
    if (key < c->key_lo || key > c->key_hi) return;
    synth_stats.notes++;
    age++;
    if (c->vel_depth != 64 || c->vel_offset != 64) vel = clampi((vel * c->vel_depth) / 64 + ((int)c->vel_offset - 64), 1, 127);
    int pk = c->drum ? key : clampi(key + c->key_shift, 0, 127);
    float glide = 0;
    if (!c->drum && (c->porta_on >= 64 || c->porta_src < 128)) {
        int from = c->porta_src < 128 ? c->porta_src : c->last_key;
        if (from < 128) glide = (float)(from - key);
    }
    c->porta_src = 255;
    c->last_key = (uint8_t)key;

    int same = 0;
    for (int i = 0; i < VOICE_POOL; i++) {
        voice_t *v = &voices[i];
        if (v->active != 1 || v->ch != chn || v->age == age) continue;
        if (c->mono && !c->drum) { release_voice(v); kill(v); continue; }
        if (v->key == pk) {
            if (c->drum) { if (age - v->age > 6 && v->level < 0.02f) kill(v); same++; }
            else { if (!v->released) release_voice(v); same++; }
        }
    }
    if (same > 8) { // repeated strikes under the pedal: only the newest matter
        voice_t *o = 0;
        for (int i = 0; i < VOICE_POOL; i++) {
            voice_t *v = &voices[i];
            if (v->active == 1 && v->ch == chn && v->key == pk && (!o || v->age < o->age)) o = v;
        }
        uint32_t a = o ? o->age : 0; // none left when the strikes counted above were all killed as faint
        for (int i = 0; i < VOICE_POOL; i++)
            if (voices[i].active == 1 && voices[i].ch == chn && voices[i].key == pk && voices[i].age == a) kill(&voices[i]);
    }

    if (c->drum) { // a kit without this key borrows it from the standard kit
        int di = drum_index[c->kit][pk];
        if (di < 0) di = drum_index[0][pk];
        if (di < 0) return;
        const drum_t *d = &drums[di];
        int ex = drum_edit[c->drum - 1][pk].excl != 255 ? drum_edit[c->drum - 1][pk].excl : d->p[0].excl;
        if (ex)
            for (int j = 0; j < VOICE_POOL; j++) {
                voice_t *v = &voices[j];
                if (v->active == 1 && v->ch == chn && v->age != age && v->part.excl == ex) kill(v);
            }
        for (int i = 0; i < 3 && d->p[i].w; i++) start_voice(chn, c, &d->p[i], drum_trim[di], pk, vel, 0);
        return;
    }
    for (int i = 0; i < 3 && c->tone->p[i].w; i++) start_voice(chn, c, &c->tone->p[i], tone_trim[c->tone - tones], pk, vel, glide);
}

static void note_off(int chn, int key) {
    channel_t *c = &channels[chn];
    int pk = c->drum ? key : clampi(key + c->key_shift, 0, 127);
    for (int i = 0; i < VOICE_POOL; i++) {
        voice_t *v = &voices[i];
        if (v->active == 1 && v->ch == chn && v->key == pk && !v->sustained) note_off_voice(v);
    }
}

static void pedal_up(int chn) {
    for (int i = 0; i < VOICE_POOL; i++) {
        voice_t *v = &voices[i];
        if (v->active == 1 && v->ch == chn && v->sustained && !v->sostenuto) release_voice(v);
    }
}

// ---------------------------------------------------------------- parameters

static void data_entry(channel_t *c, bool lsb) {
    int m = c->data_msb, l = c->data_lsb;
    if (!c->nrpn) {
        if (c->rpn_msb != 0) return;
        switch (c->rpn_lsb) {
        case 0: c->bend_range = clampf((float)m + (lsb ? l * 0.01f : 0), 0, 24); break;
        case 1: c->fine = (float)((m << 7 | l) - 8192) * (100 / 8192.0f); break;
        case 2: if (!lsb) c->coarse = (float)(m - 64); break;
        case 5: c->mod_range = (float)m * 100 + (lsb ? l * (100 / 128.0f) : 0); break;
        }
        refresh(c);
        return;
    }
    if (lsb) return;
    int p = c->nrpn_lsb;
    if (c->nrpn_msb == 1) {
        switch (p) {
        case 0x08: c->vib_rate = (uint8_t)m; break;
        case 0x09: c->vib_depth = (uint8_t)m; break;
        case 0x0A: c->vib_delay = (uint8_t)m; break;
        case 0x20: c->cutoff = (uint8_t)m; break;
        case 0x21: c->reso = (uint8_t)m; break;
        case 0x63: c->attack = (uint8_t)m; break;
        case 0x64: c->decay = (uint8_t)m; break;
        case 0x66: c->release = (uint8_t)m; break;
        }
    } else if (c->drum) {
        drum_edit_t *d = &drum_edit[c->drum - 1][p];
        switch (c->nrpn_msb) {
        case 0x18: d->pitch = (int8_t)(m - 64); break;
        case 0x1A: d->level = (uint8_t)m; break;
        case 0x1C: d->pan = (uint8_t)m; break;
        case 0x1D: d->rev = (uint8_t)m; break;
        case 0x1E: d->cho = (uint8_t)m; break;
        }
    }
}

static void control_change(int chn, int cc, int v) {
    channel_t *c = &channels[chn];
    switch (cc) {
    case 0: c->bank_msb = (uint8_t)v; return;
    case 32: c->bank_lsb = (uint8_t)v; return;
    case 1: c->mod = (uint8_t)v; return;
    case 5: c->porta_time = (uint8_t)v; return;
    case 6: c->data_msb = (uint8_t)v; if (!c->nrpn) c->data_lsb = 0; data_entry(c, false); return;
    case 38: c->data_lsb = (uint8_t)v; data_entry(c, true); return;
    case 96: case 97:
        c->data_msb = (uint8_t)clampi(c->data_msb + (cc == 96 ? 1 : -1), 0, 127);
        data_entry(c, false);
        return;
    case 7: c->vol = (uint8_t)v; break;
    case 10: c->pan = (uint8_t)(v ? v : 1); return;
    case 11: c->expr = (uint8_t)v; break;
    case 64: c->hold = (uint8_t)v; if (v < 64) pedal_up(chn); return;
    case 65: c->porta_on = (uint8_t)v; return;
    case 66:
        for (int i = 0; i < VOICE_POOL; i++) {
            voice_t *q = &voices[i];
            if (q->active != 1 || q->ch != chn) continue;
            if (v >= 64) { if (c->sost < 64 && !q->released && !q->sustained) q->sostenuto = true; }
            else if (q->sostenuto) {
                q->sostenuto = false;
                if (q->sustained && c->hold < 64) release_voice(q);
            }
        }
        c->sost = (uint8_t)v;
        return;
    case 67: c->soft = v >= 64; break;
    case 71: c->reso = (uint8_t)v; return;
    case 72: c->release = (uint8_t)v; return;
    case 73: c->attack = (uint8_t)v; return;
    case 74: c->cutoff = (uint8_t)v; return;
    case 75: c->decay = (uint8_t)v; return;
    case 76: c->vib_rate = (uint8_t)v; return;
    case 77: c->vib_depth = (uint8_t)v; return;
    case 78: c->vib_delay = (uint8_t)v; return;
    case 84: c->porta_src = (uint8_t)v; return;
    case 91: c->rev = (uint8_t)v; return;
    case 93: c->cho = (uint8_t)v; return;
    case 94: c->dly = (uint8_t)v; return;
    case 98: c->nrpn_lsb = (uint8_t)v; c->nrpn = true; return;
    case 99: c->nrpn_msb = (uint8_t)v; c->nrpn = true; return;
    case 100: c->rpn_lsb = (uint8_t)v; c->nrpn = false; return;
    case 101: c->rpn_msb = (uint8_t)v; c->nrpn = false; return;
    case 120:
        for (int i = 0; i < VOICE_POOL; i++) if (voices[i].ch == chn) kill(&voices[i]);
        return;
    case 121: reset_controllers(c); pedal_up(chn); return;
    case 126: case 127: c->mono = cc == 126; // fall through
    case 123: case 124: case 125:
        for (int i = 0; i < VOICE_POOL; i++) if (voices[i].active == 1 && voices[i].ch == chn) note_off_voice(&voices[i]);
        return;
    default: return;
    }
    refresh(c);
}

static void program_change(channel_t *c, int p) {
    c->prog = (uint8_t)p;
    if (mode == 1 || mode == 3) { // GM2 and XG pick rhythm channels by bank select
        if (c->bank_msb == 120 || (mode == 3 && c->bank_msb >= 126)) { if (!c->drum) c->drum = 1; }
        else if (c->bank_msb == 121 || (mode == 3 && c != &channels[9])) c->drum = 0;
    }
    select_preset(c);
}

static void dispatch(int chn, uint8_t st, uint8_t a, uint8_t b) {
    channel_t *c = &channels[chn];
    switch (st & 0xF0) {
    case 0x80: note_off(chn, a); break;
    case 0x90: if (b) note_on(chn, a, b); else note_off(chn, a); break;
    case 0xA0: c->poly_press[a] = b; break;
    case 0xB0: control_change(chn, a, b); break;
    case 0xC0: program_change(c, a); break;
    case 0xD0: c->cpress = a; break;
    case 0xE0: c->bend = (int16_t)((b << 7 | a) - 8192); refresh(c); break;
    }
}

void synth_midi(uint8_t st, uint8_t a, uint8_t b) {
    synth_stats.events++;
    if (st == 0xFF) { synth_reset(0); return; }
    if (st < 0x80 || st >= 0xF0) return;
    a &= 127; b &= 127;
    int rx = st & 15;
    if (channels[rx].rx_ch == rx) dispatch(rx, st, a, b);
    for (int i = 0; i < NUM_CH; i++)
        if (i != rx && channels[i].rx_ch == rx) dispatch(i, st, a, b);
}

// ---------------------------------------------------------------- system exclusive

static void gs_write(uint32_t ad, const uint8_t *d, int n) {
    if (ad == 0x40007F || ad == 0x00007F) { synth_reset(2); return; }
    int hi = (int)(ad >> 16), mid = (int)(ad >> 8 & 0xFF), lo = (int)(ad & 0xFF);
    if (hi == 0x41) { // drum setup
        for (int i = 0; i < n && lo + i < 128; i++) {
            drum_edit_t *e = &drum_edit[mid >> 4 & 1][lo + i];
            switch (mid & 15) {
            case 1: e->pitch = (int8_t)(d[i] - (lo + i)); break;
            case 2: e->level = d[i]; break;
            case 3: e->excl = d[i]; break;
            case 4: e->pan = d[i]; break;
            case 5: e->rev = d[i]; break;
            case 6: e->cho = d[i]; break;
            }
        }
        return;
    }
    if (hi != 0x40) return;
    if (mid == 0 && lo == 0 && n >= 4) {
        m_fine = (float)((d[0] << 12 | d[1] << 8 | d[2] << 4 | d[3]) - 0x400) * 0.1f;
        refresh_master();
        return;
    }
    if ((mid & 0xF0) == 0x10 && lo >= 0x40 && lo < 0x4C) {
        static const uint8_t p2c[16] = {9, 0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 11, 12, 13, 14, 15};
        for (int i = 0; i < n && lo + i < 0x4C; i++) channels[p2c[mid & 15]].scale[lo + i - 0x40] = (int8_t)(d[i] - 64);
        return;
    }
    for (int i = 0; i < n; i++, lo++) {
        int v = d[i];
        if (mid == 0) {
            if (lo == 4) m_vol = v * (1 / 127.0f);
            if (lo == 5) m_coarse = (float)(v - 64);
            refresh_master();
        } else if (mid == 1) {
            switch (lo) {
            case 0x30: reverb_macro(v); break;
            case 0x31: { float l = fx.reverb_level; reverb_macro(v); fx.reverb_level = l; break; }
            case 0x32: fx.reverb_damp = clampf(fx.reverb_damp + v * 0.05f, 0, .9f); break;
            case 0x33: fx.reverb_level = v * (1 / 64.0f); break;
            case 0x34:
                if (fx.reverb_type >= 6) fx.reverb_time = clampf(v * (0.42f / 64), 0.02f, 0.95f);
                else { float l = fx.reverb_level; reverb_macro(fx.reverb_type); fx.reverb_level = l; fx.reverb_time *= exp2_fast((float)(v - 64) * (1 / 32.0f)); }
                break;
            case 0x37: fx.reverb_predelay_ms = (float)v; break;
            case 0x38: chorus_macro(v); break;
            case 0x3A: fx.chorus_level = v * (1 / 64.0f); break;
            case 0x3B: fx.chorus_fb = v * (0.9f / 127); break;
            case 0x3C: fx.chorus_delay_ms = cho_ms(v); break;
            case 0x3D: fx.chorus_rate = v * 0.122f; break;
            case 0x3E: fx.chorus_depth_ms = (float)(v + 1) * 0.12f; break;
            case 0x3F: fx.chorus_to_rev = v * (1 / 127.0f); break;
            case 0x50: delay_macro(v); break;
            case 0x52: fx.delay_ms = dly_ms(v); break;
            case 0x53: fx.delay_ratio_l = v * 0.04167f; break;
            case 0x54: fx.delay_ratio_r = v * 0.04167f; break;
            case 0x55: fx.delay_lev_c = v * (1 / 127.0f); break;
            case 0x56: fx.delay_lev_l = v * (1 / 127.0f); break;
            case 0x57: fx.delay_lev_r = v * (1 / 127.0f); break;
            case 0x58: fx.delay_level = v * (1 / 127.0f); break;
            case 0x59: fx.delay_fb = clampf((float)(v - 64) * (1 / 64.0f), -.95f, .95f); break;
            case 0x5A: fx.delay_to_rev = v * (1 / 127.0f); break;
            }
        } else if (mid == 2) {
            if (lo == 0) fx.eq_low_freq = (uint8_t)v;
            if (lo == 1) fx.eq_low_db = clampf((float)(v - 64), -12, 12);
            if (lo == 2) fx.eq_high_freq = (uint8_t)v;
            if (lo == 3) fx.eq_high_db = clampf((float)(v - 64), -12, 12);
        } else if ((mid & 0xF0) == 0x10 || (mid & 0xF0) == 0x20) {
            static const uint8_t p2c[16] = {9, 0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 11, 12, 13, 14, 15};
            int ci = p2c[mid & 15];
            channel_t *c = &channels[ci];
            switch ((mid & 0xF0) << 4 | lo) {
            case 0x100: c->bank_msb = (uint8_t)v; break;
            case 0x101: c->prog = (uint8_t)v; select_preset(c); break;
            case 0x102: c->rx_ch = (uint8_t)v; break; // 0x10 = off
            case 0x113: c->mono = v == 0; break;
            case 0x115: if (c->drum != v && v < 3) { c->drum = (uint8_t)v; select_preset(c); } break;
            case 0x116: c->key_shift = (int8_t)clampi(v - 64, -24, 24); break;
            case 0x119: control_change(ci, 7, v); break;
            case 0x11A: c->vel_depth = (uint8_t)v; break;
            case 0x11B: c->vel_offset = (uint8_t)v; break;
            case 0x11C: control_change(ci, 10, v ? v : 64); break;
            case 0x11D: c->key_lo = (uint8_t)v; break;
            case 0x11E: c->key_hi = (uint8_t)v; break;
            case 0x121: c->cho = (uint8_t)v; break;
            case 0x122: c->rev = (uint8_t)v; break;
            case 0x12C: c->dly = (uint8_t)v; break;
            case 0x130: c->vib_rate = (uint8_t)v; break;
            case 0x131: c->vib_depth = (uint8_t)v; break;
            case 0x132: c->cutoff = (uint8_t)v; break;
            case 0x133: c->reso = (uint8_t)v; break;
            case 0x134: c->attack = (uint8_t)v; break;
            case 0x135: c->decay = (uint8_t)v; break;
            case 0x136: c->release = (uint8_t)v; break;
            case 0x137: c->vib_delay = (uint8_t)v; break;
            case 0x204: c->mod_range = v * (600 / 127.0f); break;
            case 0x210: c->bend_range = clampf((float)(v - 64), 0, 24); refresh(c); break;
            case 0x220: c->cp_pitch = (float)(v - 64) * 100; break;
            case 0x221: c->cp_fc = (float)(v - 64) * 150; break;
            case 0x224: c->cp_vib = v * (600 / 127.0f); break;
            }
        }
    }
    fx_update();
}

static void xg_write(int hi, int mid, int lo, const uint8_t *d, int n) {
    if (hi == 0 && mid == 0) {
        if (lo == 0x7E || lo == 0x7F) { synth_reset(3); return; }
        if (lo == 4) { m_vol = d[0] * (1 / 127.0f); refresh_master(); }
        if (lo == 6) { m_coarse = (float)(d[0] - 64); refresh_master(); }
    } else if (hi == 2 && mid == 1 && lo == 0) {
        static const uint8_t t[17] = {4, 4, 0, 4, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5};
        reverb_macro(d[0] == 1 ? 3 + (n > 1 && d[1] ? 1 : 0) : d[0] == 2 ? (n > 1 ? clampi(d[1], 0, 2) : 0) : d[0] == 3 ? 2 : t[d[0] & 15]);
        fx_update();
    } else if (hi == 8 && mid < NUM_CH) {
        channel_t *c = &channels[mid];
        for (int i = 0; i < n; i++) {
            int v = d[i];
            switch (lo + i) {
            case 1: c->bank_msb = (uint8_t)v; break;
            case 2: c->bank_lsb = (uint8_t)v; break;
            case 3: program_change(c, v); break;
            case 5: c->mono = v == 0; break;
            case 7: c->drum = (uint8_t)(v == 0 ? 0 : v >= 3 ? 2 : 1); select_preset(c); break;
            case 8: c->key_shift = (int8_t)(v - 64); break;
            case 0x0B: control_change(mid, 7, v); break;
            case 0x0E: control_change(mid, 10, v ? v : 64); break;
            case 0x12: c->cho = (uint8_t)v; break;
            case 0x13: c->rev = (uint8_t)v; break;
            }
        }
    }
}

void synth_sysex(const uint8_t *m, int n) {
    if (n < 5 || m[0] != 0xF0) return;
    if (m[n - 1] == 0xF7) n--;
    if (m[1] == 0x7E && n >= 5 && m[3] == 0x09) { // GM system on / off / GM2
        synth_reset(m[4] == 3 ? 1 : 0);
    } else if (m[1] == 0x7F && n >= 7 && m[3] == 0x04) { // master volume, balance, tuning, global parameters
        float v14 = (float)(m[6] << 7 | m[5]);
        if (m[4] == 1) m_vol = v14 / 16383;
        if (m[4] == 3) m_fine = (v14 - 8192) * (100 / 8192.0f);
        if (m[4] == 4) m_coarse = (float)(m[6] - 64);
        refresh_master();
        if (m[4] == 5 && n >= 12 && m[8] == 1) { // slot path length 1, param id width, value width, slot msb, lsb, pp vv
            int slot = m[9], w = m[6] + m[7];
            for (int i = 10; i + w <= n; i += w) {
                int p = m[i], v = m[i + m[6]];
                if (slot == 1 && p == 0) reverb_macro(v == 8 ? 5 : clampi(v, 0, 4));
                if (slot == 1 && p == 1) fx.reverb_time = exp2_fast((float)(v - 40) * 0.025f * 1.4427f);
                if (slot == 2 && p == 0) chorus_macro(v);
                if (slot == 2 && p == 1) fx.chorus_rate = v * 0.122f;
                if (slot == 2 && p == 2) fx.chorus_depth_ms = (float)(v + 1) / 6.4f;
                if (slot == 2 && p == 3) fx.chorus_fb = v * 0.00763f;
                if (slot == 2 && p == 4) fx.chorus_to_rev = v * 0.00787f;
            }
            fx_update();
        }
    } else if ((m[1] == 0x7F || m[1] == 0x7E) && n >= 20 && m[3] == 0x08 && m[4] == 0x08) { // scale/octave tuning, 1 byte
        int mask = m[5] << 14 | m[6] << 7 | m[7];
        for (int c = 0; c < NUM_CH; c++)
            if (mask >> c & 1)
                for (int k = 0; k < 12; k++) channels[c].scale[k] = (int8_t)(m[8 + k] - 64);
    } else if (m[1] == 0x41 && n >= 10 && m[3] == 0x42 && m[4] == 0x12) {
        int sum = 0;
        for (int i = 5; i < n; i++) sum += m[i];
        if (sum & 0x7F) return;
        gs_write((uint32_t)(m[5] << 16 | m[6] << 8 | m[7]), m + 8, n - 9);
    } else if (m[1] == 0x43 && n >= 8 && (m[2] & 0xF0) == 0x10 && m[3] == 0x4C) {
        xg_write(m[4], m[5], m[6], m + 7, n - 7);
    }
}
