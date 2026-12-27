using System.Runtime.InteropServices;

namespace PicoStudio;

/// <summary>The synth engine (native/pico_engine.dll). It keeps its state in globals, so a second instance needs a second copy of the DLL.</summary>
public sealed unsafe class Engine : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    public struct State { public int Voices, Peak, Steals; public fixed int ChVoices[16]; public fixed float ChLevel[16]; public fixed byte Keys[256]; }

    public const int Block = 64;
    readonly nint lib; readonly string? copy;
    readonly delegate* unmanaged[Cdecl]<void> init; readonly delegate* unmanaged[Cdecl]<int, int, int, void> midi, ghost;
    readonly delegate* unmanaged[Cdecl]<byte*, int, void> sysex; readonly delegate* unmanaged[Cdecl]<float*, void> render; readonly delegate* unmanaged[Cdecl]<State*, void> state;
    readonly delegate* unmanaged[Cdecl]<int, int> tone, drum;
    public readonly double Rate; public readonly int ToneCount, DrumCount;

    static readonly Lazy<Engine> main = new(() => new(false));
    public static Engine Main => main.Value;
    public static Engine Second() => new(true);

    Engine(bool second)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "pico_engine.dll");
        if (second) { copy = Path.Combine(Path.GetTempPath(), $"pico_engine_{Guid.NewGuid():N}.dll"); File.Copy(path, copy); path = copy; }
        lib = NativeLibrary.Load(path);
        nint F(string n) => NativeLibrary.GetExport(lib, n);
        init = (delegate* unmanaged[Cdecl]<void>)F("pe_init"); midi = (delegate* unmanaged[Cdecl]<int, int, int, void>)F("pe_midi"); ghost = (delegate* unmanaged[Cdecl]<int, int, int, void>)F("pe_ghost");
        sysex = (delegate* unmanaged[Cdecl]<byte*, int, void>)F("pe_sysex"); render = (delegate* unmanaged[Cdecl]<float*, void>)F("pe_render"); state = (delegate* unmanaged[Cdecl]<State*, void>)F("pe_state");
        tone = (delegate* unmanaged[Cdecl]<int, int>)F("pe_tone"); drum = (delegate* unmanaged[Cdecl]<int, int>)F("pe_drum");
        Rate = ((delegate* unmanaged[Cdecl]<float>)F("pe_rate"))(); ToneCount = ((delegate* unmanaged[Cdecl]<int>)F("pe_tones"))(); DrumCount = ((delegate* unmanaged[Cdecl]<int>)F("pe_drums"))();
        init();
    }
    public int Tone(int i) => tone(i);
    public int Drum(int i) => drum(i);
    public void Reset() => init();
    public void Send(int st, int a, int b) => midi(st, a, b);
    /// <summary>A note that has all its effects on the others but makes no sound</summary>
    public void Ghost(int ch, int key, int vel) => ghost(ch, key, vel);
    public void Send(byte[] m)
    {
        if (m[0] == 0xF0) { fixed (byte* p = m) sysex(p, m.Length); }
        else midi(m[0], m.Length > 1 ? m[1] : 0, m.Length > 2 ? m[2] : 0);
    }
    public void Render(Span<float> stereo) { fixed (float* p = stereo) render(p); }
    public State Read() { State s; state(&s); return s; }
    public void Dispose() { if (copy == null) return; NativeLibrary.Free(lib); try { File.Delete(copy); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
}

/// <summary>Windowed-sinc rate conversion of a stereo stream that is pulled block by block.</summary>
public sealed class Resampler(double from, double to, Action<float[]> pull)
{
    const int Taps = 32, Phases = 512;
    static readonly float[] table = Make();
    readonly float[] block = new float[Engine.Block * 2], hist = new float[(Taps + Engine.Block) * 2];
    int have = 0; double pos; readonly double step = from / to;

    static float[] Make()
    {
        var t = new float[(Phases + 1) * Taps];
        for (int p = 0; p <= Phases; p++)
        {
            double sum = 0; var w = new double[Taps];
            for (int i = 0; i < Taps; i++)
            {
                double x = i - (Taps / 2 - 1) - p / (double)Phases, c = 0.95 * x, a = x / (Taps / 2.0);
                w[i] = (Math.Abs(c) < 1e-9 ? 1 : Math.Sin(Math.PI * c) / (Math.PI * c)) * (Math.Abs(a) >= 1 ? 0 : 0.42 + 0.5 * Math.Cos(Math.PI * a) + 0.08 * Math.Cos(2 * Math.PI * a)); sum += w[i];
            }
            for (int i = 0; i < Taps; i++) t[p * Taps + i] = (float)(w[i] / sum);
        }
        return t;
    }
    public void Read(Span<float> o)
    {
        for (int f = 0; f < o.Length; f += 2)
        {
            while ((int)pos + Taps > have)
            {
                int drop = Math.Min((int)pos, have);
                if (drop > 0) { Array.Copy(hist, drop * 2, hist, 0, (have - drop) * 2); have -= drop; pos -= drop; }
                pull(block); Array.Copy(block, 0, hist, have * 2, block.Length); have += Engine.Block;
            }
            int n = (int)pos; double fr = (pos - n) * Phases; int p = (int)fr; float m = (float)(fr - p), l = 0, r = 0; int a = p * Taps, h = n * 2;
            for (int i = 0; i < Taps; i++, h += 2) { float c = table[a + i] + (table[a + i + Taps] - table[a + i]) * m; l += hist[h] * c; r += hist[h + 1] * c; }
            o[f] = l; o[f + 1] = r; pos += step;
        }
    }
}

public static class WavExport
{
    /// <summary>The tracks that have a part in the exported song</summary>
    public static List<Track> Parts(Project p) { var s = Sequence.Compile(p, t => t.Port == null); var sound = s.Evs.Where(x => (x.St & 0xF0) == 0x90).Select(x => x.Track).ToHashSet(); return p.Tracks.Where(t => sound.Contains(t.Id)).ToList(); }
    public static string FileName(int number, Track t) { string n = t.Name.Trim() != "" ? t.Name.Trim() : Tones.Name(t); foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_'); return $"{number:00} {n.TrimEnd('.', ' ')}.wav"; }
    /// <summary>One file for every track that is heard, each with the effects of the song and all of the same length. Returns the names.</summary>
    public static List<string> WriteTracks(Project p, string dir, int rate = 48000, IProgress<double>? progress = null, CancellationToken stop = default)
    {
        Directory.CreateDirectory(dir); var l = Parts(p); var files = l.Select((t, i) => Path.Combine(dir, FileName(i + 1, t))).ToList(); var done = new double[l.Count];
        Parallel.For(0, l.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 6), CancellationToken = stop }, i => Write(p, files[i], rate, progress == null ? null : new Direct(v => { done[i] = v; progress.Report(done.Average()); }), stop, l[i]));
        long max = files.Count == 0 ? 0 : files.Max(f => new FileInfo(f).Length); // the tails die away at different times
        foreach (var f in files) { using var s = File.Open(f, FileMode.Open, FileAccess.Write); s.SetLength(max); using var w = new BinaryWriter(s); s.Position = 4; w.Write((uint)(max - 8)); s.Position = 40; w.Write((uint)(max - 44)); }
        return files.ConvertAll(f => Path.GetFileName(f)!);
    }
    sealed class Direct(Action<double> a) : IProgress<double> { public void Report(double v) => a(v); }

    /// <summary>just: only this track is heard, exactly as it sounds in the whole song: the others play without a sound.
    /// Renders the song with the built-in engine to 24-bit stereo. Only tracks on the default output are heard.</summary>
    public static void Write(Project p, string path, int rate = 48000, IProgress<double>? progress = null, CancellationToken stop = default, Track? just = null)
    {
        using var e = Engine.Second();
        var s = Sequence.Compile(p, t => t.Port == null);
        foreach (var (port, m) in s.SetupAll) if (port == 0) e.Send(m);
        var ev = new List<(double t, byte[] m)>(); int k = 0; const byte Unheard = 0x10; // status 1n: a note of another track
        foreach (var x in s.Evs)
        {
            if ((x.St & 0xF0) == 0x90) { ev.Add((s.Map.Sec(x.Tick), [just != null && x.Track != just.Id ? (byte)(Unheard | x.St & 15) : x.St, x.A, x.B])); ev.Add((s.Map.Sec(x.Tick + x.Dur) - 1e-7, [(byte)(x.St & 15 | 0x80), x.A, 64])); }
            else ev.Add((s.Map.Sec(x.Tick), x.Data ?? [x.St, x.A, x.B]));
        }
        ev = ev.Select((x, i) => (x, i)).OrderBy(x => x.x.t).ThenBy(x => x.i).Select(x => x.x).ToList();
        double end = Math.Max(s.Map.Sec(s.End), ev.Count > 0 ? ev[^1].t : 0), now = 0;
        var rs = new Resampler(e.Rate, rate, b =>
        {
            while (k < ev.Count && ev[k].t <= now) { var m = ev[k++].m; if ((m[0] & 0xF0) == Unheard) e.Ghost(m[0] & 15, m[1], m[2]); else e.Send(m); }
            e.Render(b); now += Engine.Block / e.Rate;
        });
        using var f = new BinaryWriter(File.Create(path)); var buf = new float[4096]; long bytes = 0; double quiet = 0;
        void Head(uint n) { f.Write("RIFF"u8); f.Write(36 + n); f.Write("WAVEfmt "u8); f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(rate); f.Write(rate * 6); f.Write((short)6); f.Write((short)24); f.Write("data"u8); f.Write(n); }
        Head(0);
        for (double t = 0; t < end + 12 && quiet < 0.5; t += buf.Length / 2.0 / rate) // the tail lasts until it has died away
        {
            stop.ThrowIfCancellationRequested();
            rs.Read(buf); float pk = 0; var o = new byte[buf.Length * 3];
            for (int i = 0; i < buf.Length; i++)
            {
                pk = Math.Max(pk, Math.Abs(buf[i])); int v = (int)Math.Clamp(Math.Round(buf[i] * 8388607.0), -8388608, 8388607);
                o[i * 3] = (byte)v; o[i * 3 + 1] = (byte)(v >> 8); o[i * 3 + 2] = (byte)(v >> 16);
            }
            f.Write(o); bytes += o.Length;
            quiet = t > end && pk < 1e-4f ? quiet + buf.Length / 2.0 / rate : 0;
            progress?.Report(Math.Min(1, t / Math.Max(1, end)));
        }
        f.Seek(0, SeekOrigin.Begin); Head((uint)bytes);
    }
}
