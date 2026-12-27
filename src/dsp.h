#pragma once
#include <math.h>
#include <stdint.h>
#include <string.h>
#if defined(__ARM_FEATURE_DSP)
#include <arm_acle.h>
#define SMUAD(a, b) __smuad(a, b)
#define SMLAD(a, b, c) __smlad(a, b, c)
#else
static inline int32_t SMUAD(uint32_t a, uint32_t b) {
    return (int32_t)((uint32_t)((int16_t)a * (int16_t)b) + (uint32_t)((int16_t)(a >> 16) * (int16_t)(b >> 16)));
}
static inline int32_t SMLAD(uint32_t a, uint32_t b, int32_t c) { return (int32_t)((uint32_t)SMUAD(a, b) + (uint32_t)c); }
#endif

static inline uint32_t ld32(const void *p) { uint32_t v; memcpy(&v, p, 4); return v; }
static inline float clampf(float x, float a, float b) { return x < a ? a : x > b ? b : x; }
static inline int clampi(int x, int a, int b) { return x < a ? a : x > b ? b : x; }

// 2^x, relative error < 2e-6 (0.003 cent)
static inline float exp2_fast(float x) {
    x = clampf(x, -60.0f, 60.0f);
    int32_t i = (int32_t)(x + 256.5f) - 256; // nearest
    float f = x - (float)i;
    float p = 1.0f + f * (0.69314718f + f * (0.24022651f + f * (0.05550411f + f * (0.00961813f + f * 0.00133336f))));
    union { int32_t i; float f; } u = {.i = (i + 127) << 23};
    return p * u.f;
}
static inline float db2lin(float db) { return exp2_fast(db * 0.16609640f); }
