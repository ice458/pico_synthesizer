// RP2350 side: clocks, flash timing, DAC output (PIO + DMA), dual-core rendering, USB MIDI, demo button.
#include <stdio.h>
#include <string.h>
#include "audio_dac.pio.h"
#include "bsp/board.h"
#include "hardware/clocks.h"
#include "hardware/dma.h"
#include "hardware/pio.h"
#include "hardware/resets.h"
#include "hardware/structs/ioqspi.h"
#include "hardware/structs/qmi.h"
#include "hardware/structs/sio.h"
#include "hardware/sync.h"
#include "hardware/vreg.h"
#include "hardware/structs/m33.h"
#include "pico/multicore.h"
#include "pico/stdlib.h"
#include "smf.h"
#include "synth.h"
#include "tusb.h"

#define PIN_DIN 0 // DIN, WS, BCK on GPIO 0..2
#define UART_TX_PIN 12
#define UART_RX_PIN 13
#define PIN_BUSY 15 // high while a block is being rendered

#define SONGS 6
extern const uint8_t *const demo_songs[SONGS][2]; // start, end

// ---------------------------------------------------------------- audio output
// One endless DMA channel walks a power-of-two ring; no interrupts are involved.
#define RING_BLOCKS 4
#define BLOCK_WORDS (BLOCK * OVERSAMPLE)
static uint32_t ring[RING_BLOCKS][BLOCK_WORDS] __attribute__((aligned(sizeof(uint32_t) * RING_BLOCKS * BLOCK_WORDS)));
static int dma_ch;
static uint32_t wr_block;

static void audio_init(void) {
    uint off = pio_add_program(pio0, &LSBJ16bit_program);
    LSBJ16bit_program_init(pio0, 0, off, DAC_CLKDIV, PIN_DIN);
    dma_ch = dma_claim_unused_channel(true);
    dma_channel_config c = dma_channel_get_default_config(dma_ch);
    channel_config_set_transfer_data_size(&c, DMA_SIZE_32);
    channel_config_set_read_increment(&c, true);
    channel_config_set_write_increment(&c, false);
    channel_config_set_ring(&c, false, 31 - __builtin_clz(sizeof ring));
    channel_config_set_dreq(&c, pio_get_dreq(pio0, 0, true));
    channel_config_set_high_priority(&c, true);
    dma_channel_configure(dma_ch, &c, &pio0->txf[0], ring, 0xF0000000u | 1, true); // MODE = ENDLESS
    wr_block = 2;
}
static inline uint32_t playing(void) { return ((dma_hw->ch[dma_ch].read_addr - (uint32_t)ring) / sizeof ring[0]) % RING_BLOCKS; }

// ---------------------------------------------------------------- dual core
static volatile uint32_t go, done;
static void core1_main(void) {
    uint32_t seen = 0;
    for (;;) {
        while (go == seen) __wfe();
        seen = go;
        __dmb();
        synth_block_work(1);
        __dmb();
        done = seen;
    }
}

// The ring absorbs single slow blocks (many notes starting at once), so only a sustained overload costs voices.
// They are given up quickly; the limit creeps back once there is room again.
static void governor(uint32_t load_q10, uint32_t queued) { // queued: finished blocks waiting to be played (3 = on time)
    static int limit = MAX_VOICES, calm;
    static uint32_t avg;
    synth_stats.load_q10 += ((int32_t)load_q10 - (int32_t)synth_stats.load_q10) / 16;
    if (load_q10 > synth_stats.peak_load_q10) synth_stats.peak_load_q10 = load_q10;
    avg = (avg * 3 + load_q10) / 4;
    if (avg > 985 || (queued < 2 && load_q10 > 900)) {
        int v = (int)synth_stats.voices * 940 / (int)(avg > 985 ? avg : 985) - 2;
        limit = v < 32 ? 32 : v;
        synth_set_voice_limit(limit);
        calm = 0;
        avg = 900;
    } else if (avg < 940 && limit < MAX_VOICES && ++calm > 8) {
        synth_set_voice_limit(++limit);
        calm = 0;
    }
}

static void render_block(void) {
    static uint32_t period;
    if (!period) period = (uint32_t)(SYS_CLOCK_HZ * (BLOCK / FS));
    gpio_put(PIN_BUSY, 1);
    uint32_t t0 = m33_hw->dwt_cyccnt;
    synth_block_begin();
    __dmb();
    go++;
    __dsb(); // the store must be visible before the event, or core 1 could go back to sleep
    __sev();
    synth_block_work(0);
    while (done != go) __sev();
    __dmb();
    synth_block_end();
    memcpy(ring[wr_block], synth_out4x, sizeof ring[0]);
    static uint32_t last;
    uint32_t now = m33_hw->dwt_cyccnt;
    if (last && now - last > period * (RING_BLOCKS - 1)) synth_stats.underruns++; // measured in time: a stall of a whole ring looks punctual
    last = now;
    wr_block = (wr_block + 1) % RING_BLOCKS;
    uint32_t queued = (wr_block + RING_BLOCKS - 1 - playing()) % RING_BLOCKS;
    uint32_t t = m33_hw->dwt_cyccnt - t0;
    gpio_put(PIN_BUSY, 0);
    governor((uint32_t)((uint64_t)t * 1024 / period), queued);
}

// ---------------------------------------------------------------- MIDI input
static void usb_midi(void) {
    static uint8_t sx[256];
    static int n;
    uint8_t p[4];
    while (tud_midi_packet_read(p)) {
        int len;
        switch (p[0] & 15) {
        case 0x4: case 0x7: len = 3; break;
        case 0x5: len = 1; break;
        case 0x6: len = 2; break;
        case 0xF: if (p[1] == 0xFF) synth_midi(0xFF, 0, 0); continue;
        case 0x8 ... 0xE: synth_midi(p[1], p[2], p[3]); continue;
        default: continue;
        }
        for (int i = 1; i <= len; i++) {
            if (p[i] == 0xF0) n = 0;
            if (n < (int)sizeof sx) sx[n++] = p[i];
            if (p[i] == 0xF7) { synth_sysex(sx, n); n = 0; }
        }
    }
}

// BOOTSEL shares the flash chip select, so both cores must stay off the flash while it is sampled. Core 1 idles between blocks.
static bool __no_inline_not_in_flash_func(bootsel)(void) {
    uint32_t s = save_and_disable_interrupts();
    hw_write_masked(&ioqspi_hw->io[1].ctrl, 2u << IO_QSPI_GPIO_QSPI_SS_CTRL_OEOVER_LSB, IO_QSPI_GPIO_QSPI_SS_CTRL_OEOVER_BITS);
    for (volatile int i = 0; i < 2000; i++);
    bool b = !(sio_hw->gpio_hi_in & SIO_GPIO_HI_IN_QSPI_CSN_BITS);
    hw_write_masked(&ioqspi_hw->io[1].ctrl, 0, IO_QSPI_GPIO_QSPI_SS_CTRL_OEOVER_BITS);
    for (volatile int i = 0; i < 500; i++);
    restore_interrupts(s);
    return b;
}

static smf_t demo;
volatile uint32_t demo_request; // set to the song number (1-6) by a debugger to start it

// Status line on the UART, sent a few characters at a time: waiting for the UART would stop the audio.
static char log_buf[128];
static int log_pos, log_len;
static void log_task(void) {
    while (log_pos < log_len && uart_is_writable(uart0)) uart_putc_raw(uart0, log_buf[log_pos++]);
}

int main(void) {
    // a debugger reset leaves the USB block attached; stay off the bus long enough for the host to notice
    reset_block(RESETS_RESET_USBCTRL_BITS);
    vreg_set_voltage(VREG_VOLTAGE_1_30);
    sleep_ms(120);
    // the program runs from RAM; keep the flash (demo song) at clk_sys/3 = 126.7 MHz (133 MHz part)
    uint32_t tm = qmi_hw->m[0].timing;
    tm = (tm & ~(QMI_M0_TIMING_CLKDIV_BITS | QMI_M0_TIMING_RXDELAY_BITS)) | 3u << QMI_M0_TIMING_CLKDIV_LSB | 3u << QMI_M0_TIMING_RXDELAY_LSB;
    qmi_hw->m[0].timing = tm;
    set_sys_clock_khz((uint32_t)(SYS_CLOCK_HZ / 1000), true);
    stdio_uart_init_full(uart0, 115200, UART_TX_PIN, UART_RX_PIN);
    m33_hw->demcr |= M33_DEMCR_TRCENA_BITS;
    m33_hw->dwt_ctrl |= M33_DWT_CTRL_CYCCNTENA_BITS;

    gpio_init(PIN_BUSY);
    gpio_set_dir(PIN_BUSY, GPIO_OUT);
    gpio_init(PICO_DEFAULT_LED_PIN);
    gpio_set_dir(PICO_DEFAULT_LED_PIN, GPIO_OUT);

    board_init();
    tusb_init();
    synth_init();
    synth_reset(2); // GS defaults suit files that send no reset
    printf("\nPico GM Synthesizer  fs=%d Hz  %d tones  %d drum sounds\n", (int)FS, num_tones, num_drums);

    multicore_launch_core1(core1_main);
    audio_init();

    bool was = false;
    uint32_t song = 0; // 0: none, the board plays what comes in over USB
    uint32_t n = 0;
    for (;;) {
        while (playing() == wr_block) { // ring full: the slot to fill next is still being played
            tud_task();
            usb_midi();
        }
        tud_task();
        usb_midi();
        log_task();
        if (song && !smf_run(&demo, BLOCK / FS)) song = 0;
        render_block();
        n++;
        if (n % 32 == 0) {
            bool b = bootsel();
            if ((b && !was) || demo_request) {
                song = demo_request ? demo_request : song + 1; // the button steps through the songs, then stops
                demo_request = 0;
                if (song > SONGS || !smf_open(&demo, demo_songs[song - 1][0], (uint32_t)(demo_songs[song - 1][1] - demo_songs[song - 1][0]))) song = 0;
                synth_reset(2);
            }
            was = b;
        }
        gpio_put(PICO_DEFAULT_LED_PIN, synth_stats.voices > 0);
        if (n % 750 == 0 && synth_stats.voices)
            log_pos = 0, log_len = snprintf(log_buf, sizeof log_buf, "voices %3u peak %3u limit %3u load %3u%% peak %3u%% steals %u underruns %u\r\n", (unsigned)synth_stats.voices, (unsigned)synth_stats.peak_voices,
                   (unsigned)synth_stats.limit, (unsigned)(synth_stats.load_q10 * 100 / 1024), (unsigned)(synth_stats.peak_load_q10 * 100 / 1024),
                   (unsigned)synth_stats.steals, (unsigned)synth_stats.underruns);
    }
}
