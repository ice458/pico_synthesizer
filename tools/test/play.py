"""Play a MIDI file on the synth, optionally recording the analog output.

  python play.py song.mid [--rec out.wav] [--sec 60] [--start 0] [--dev IXO22]
"""
import argparse
import midifile
import winmidi

a = argparse.ArgumentParser()
a.add_argument("mid")
a.add_argument("--rec")
a.add_argument("--sec", type=float, default=1e9)
a.add_argument("--start", type=float, default=0)
a.add_argument("--dev", default="IXO22 (")
a = a.parse_args()
ev = midifile.load(a.mid)
end = min(ev[-1][0], a.start + a.sec)
out = winmidi.Out()
print(f"{a.mid}: {len(ev)} events, {ev[-1][0]:.1f}s")
if a.rec:
    import numpy as np
    import sounddevice as sd
    from scipy.io import wavfile
    api = next(i for i, h in enumerate(sd.query_hostapis()) if "WASAPI" in h["name"])
    dev = next(i for i, d in enumerate(sd.query_devices()) if a.dev in d["name"] and d["hostapi"] == api and d["max_input_channels"])
    chunks = []
    fs = int(sd.query_devices(dev)["default_samplerate"])
    lost = []

    def cb(d, n, t, status):
        chunks.append(d.copy())
        if status:
            lost.append(sum(map(len, chunks)) / fs)
    with sd.InputStream(device=dev, samplerate=fs, channels=2, dtype="float32", latency=0.5, callback=cb):
        out.play(ev, end, a.start)
        out.panic()
        sd.sleep(1500)
    x = np.concatenate(chunks)
    wavfile.write(a.rec, fs, x)
    print(f"rec fs={fs} rms L/R={np.sqrt((x**2).mean(0))} peak={abs(x).max(0)}" + (f"  RECORDER LOST DATA at {lost}" if lost else ""))
else:
    out.play(ev, end, a.start)
    out.panic()
out.close()
