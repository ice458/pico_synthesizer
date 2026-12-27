using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace PicoStudio;

public interface IMidiOut : IDisposable
{
    /// <summary>qpc: when the event is due (Stopwatch ticks); 0 = as soon as possible</summary>
    void Send(int st, int a, int b, long qpc);
    void Send(byte[] sysex, long qpc);
    bool Alive { get; }
    double LatencySec { get; }
}

static partial class WinMm
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct OutCaps { public ushort Mid, Pid; public uint Ver; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; public ushort Tech, Voices, Notes, Mask; public uint Support; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct InCaps { public ushort Mid, Pid; public uint Ver; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; public uint Support; }
    [StructLayout(LayoutKind.Sequential)]
    public struct Hdr { public nint Data; public int Len, Rec; public nint User; public int Flags; public nint Next, Res; public int Off; public nint R0, R1, R2, R3, R4, R5, R6, R7; }
    public delegate void InProc(nint h, uint msg, nint inst, nint p1, nint p2);
    [DllImport("winmm")] public static extern int midiOutGetNumDevs();
    [DllImport("winmm", CharSet = CharSet.Unicode)] public static extern int midiOutGetDevCapsW(nint i, out OutCaps c, int n);
    [DllImport("winmm")] public static extern int midiOutOpen(out nint h, int i, nint cb, nint inst, int flags);
    [DllImport("winmm")] public static extern int midiOutShortMsg(nint h, int m);
    [DllImport("winmm")] public static extern int midiOutPrepareHeader(nint h, nint hdr, int n);
    [DllImport("winmm")] public static extern int midiOutUnprepareHeader(nint h, nint hdr, int n);
    [DllImport("winmm")] public static extern int midiOutLongMsg(nint h, nint hdr, int n);
    [DllImport("winmm")] public static extern int midiOutReset(nint h);
    [DllImport("winmm")] public static extern int midiOutClose(nint h);
    [DllImport("winmm")] public static extern int midiInGetNumDevs();
    [DllImport("winmm", CharSet = CharSet.Unicode)] public static extern int midiInGetDevCapsW(nint i, out InCaps c, int n);
    [DllImport("winmm")] public static extern int midiInOpen(out nint h, int i, InProc cb, nint inst, int flags);
    [DllImport("winmm")] public static extern int midiInStart(nint h);
    [DllImport("winmm")] public static extern int midiInStop(nint h);
    [DllImport("winmm")] public static extern int midiInClose(nint h);
    [DllImport("winmm")] public static extern int timeBeginPeriod(int ms);
    [DllImport("winmm")] public static extern int timeEndPeriod(int ms);
}

public sealed class WinMidiOut : IMidiOut
{
    readonly nint h; readonly object gate = new(); bool closed;
    public bool Alive { get; private set; } = true;
    public double LatencySec => 0.002;
    WinMidiOut(nint h) => this.h = h;

    public static List<string> Names()
    {
        var l = new List<string>();
        for (int i = 0; i < WinMm.midiOutGetNumDevs(); i++) l.Add(WinMm.midiOutGetDevCapsW(i, out var c, Marshal.SizeOf<WinMm.OutCaps>()) == 0 ? c.Name : "");
        return l;
    }
    public static WinMidiOut? Open(string name)
    {
        int i = Names().IndexOf(name);
        return i >= 0 && WinMm.midiOutOpen(out nint h, i, 0, 0, 0) == 0 ? new(h) : null;
    }
    public void Send(int st, int a, int b, long qpc) { lock (gate) if (!closed && WinMm.midiOutShortMsg(h, st | a << 8 | b << 16) != 0) Alive = false; }
    public void Send(byte[] m, long qpc)
    {
        if (m[0] != 0xF0) { Send(m[0], m.Length > 1 ? m[1] : 0, m.Length > 2 ? m[2] : 0, qpc); return; }
        int n = Marshal.SizeOf<WinMm.Hdr>(); nint p = Marshal.AllocHGlobal(n + m.Length);
        Marshal.Copy(m, 0, p + n, m.Length); Marshal.StructureToPtr(new WinMm.Hdr { Data = p + n, Len = m.Length, Rec = m.Length }, p, false);
        bool free = true;
        lock (gate)
            if (!closed && WinMm.midiOutPrepareHeader(h, p, n) == 0)
            {
                if (WinMm.midiOutLongMsg(h, p, n) != 0) Alive = false;
                long t = Stopwatch.GetTimestamp(); int flags = (int)Marshal.OffsetOf<WinMm.Hdr>(nameof(WinMm.Hdr.Flags));
                while ((Marshal.ReadInt32(p, flags) & 1) == 0 && Alive && Stopwatch.GetElapsedTime(t).TotalSeconds < 1) Thread.Sleep(0);
                free = WinMm.midiOutUnprepareHeader(h, p, n) == 0; // still queued: the driver owns the memory
            }
        if (free) Marshal.FreeHGlobal(p);
    }
    public void Dispose() { lock (gate) { if (closed) return; closed = true; WinMm.midiOutReset(h); WinMm.midiOutClose(h); } }
}

/// <summary>All MIDI inputs at once; plugging in a keyboard is enough.</summary>
public sealed class MidiInputs : IDisposable
{
    readonly Dictionary<string, nint> open = []; readonly WinMm.InProc proc; List<string> seen = [];
    /// <summary>Called on a driver thread: status, data 1, data 2, time stamp</summary>
    public Action<int, int, int, long>? Received;
    public IReadOnlyCollection<string> Open => open.Keys;
    public HashSet<string> Disabled { get; } = [];
    public List<string> Names { get; private set; } = [];

    public MidiInputs() => proc = (_, msg, _, p1, _) =>
    {
        if (msg != 0x3C3) return;
        int m = (int)p1, st = m & 255;
        if (st < 0xF0) try { Received?.Invoke(st, m >> 8 & 127, m >> 16 & 127, Stopwatch.GetTimestamp()); } catch { } // nothing may escape into the driver
    };
    /// <summary>Opens what is new and forgets what is gone. True when something changed.</summary>
    public bool Refresh(bool force = false)
    {
        var now = new List<string>();
        for (int i = 0; i < WinMm.midiInGetNumDevs(); i++) now.Add(WinMm.midiInGetDevCapsW(i, out var c, Marshal.SizeOf<WinMm.InCaps>()) == 0 ? c.Name : "");
        if (!force && now.SequenceEqual(seen)) return false;
        seen = now; Names = now.Where(n => n != "" && !Hub.IsPico(n)).Distinct().ToList();
        foreach (var n in open.Keys.ToList()) if (!Names.Contains(n) || Disabled.Contains(n)) { WinMm.midiInStop(open[n]); WinMm.midiInClose(open[n]); open.Remove(n); }
        foreach (var n in Names)
            if (!open.ContainsKey(n) && !Disabled.Contains(n) && WinMm.midiInOpen(out nint h, now.IndexOf(n), proc, 0, 0x30000) == 0) { WinMm.midiInStart(h); open[n] = h; }
        return true;
    }
    public void Dispose() { foreach (var h in open.Values) { WinMm.midiInStop(h); WinMm.midiInClose(h); } open.Clear(); }
}

/// <summary>The synth engine running in real time: heard through the sound card, or silent beside the real board to feed the displays.</summary>
public sealed class BuiltinSynth : IMidiOut, IWaveProvider
{
    readonly Engine e = Engine.Main;
    readonly ConcurrentQueue<(long t, byte[] m)> timed = new(), now = new();
    readonly object gate = new(); WasapiOut? wasapi; Resampler rs; double clock; // qpc of the next block
    readonly double blockTicks; Thread? silent; volatile bool quit; volatile bool audible; int tick; long retry;
    public WaveFormat WaveFormat { get; private set; } = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);
    public Engine.State State; public readonly float[] Scope = new float[4096]; public int ScopePos;
    public string? Error { get; private set; }
    public bool Alive => true;
    public double LatencySec => audible ? 0.035 : 0;
    public float Volume = 1;

    public BuiltinSynth()
    {
        rs = new(e.Rate, 48000, Block); blockTicks = Engine.Block / e.Rate * Stopwatch.Frequency;
        silent = new Thread(SilentLoop) { IsBackground = true, Name = "meter engine" }; silent.Start();
    }
    public void Send(int st, int a, int b, long qpc) => Send([(byte)st, (byte)a, (byte)b], qpc);
    public void Send(byte[] m, long qpc) { if (qpc == 0) now.Enqueue((0, m)); else timed.Enqueue((qpc, m)); }

    public bool Audible
    {
        get => audible;
        set
        {
            if (value == audible) return;
            if (value) Start(); else { audible = false; var w = wasapi; wasapi = null; w?.Dispose(); }
        }
    }
    void Start()
    {
        try
        {
            using var en = new MMDeviceEnumerator(); var dev = en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            int rate = dev.AudioClient.MixFormat.SampleRate;
            lock (gate) { WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(rate, 2); rs = new(e.Rate, rate, Block); }
            var w = new WasapiOut(dev, AudioClientShareMode.Shared, true, 20);
            w.PlaybackStopped += (_, a) => { if (wasapi == w) { wasapi = null; if (audible) { audible = false; Error = a.Exception?.Message ?? "音声出力が止まりました"; retry = Environment.TickCount64 + 1000; } w.Dispose(); } };
            w.Init(this); wasapi = w; audible = true; w.Play(); Error = null;
        }
        catch (Exception x) { audible = false; wasapi = null; Error = "音声出力を開けません：" + x.Message; retry = Environment.TickCount64 + 2000; }
    }
    /// <summary>Follow a changed or lost sound device; called now and then from the UI</summary>
    public void Poll() { if (!audible && Error != null && Environment.TickCount64 > retry) Start(); }
    public void Silence() { Error = null; Audible = false; }

    void Block(float[] b)
    {
        while (now.TryDequeue(out var x)) e.Send(x.m);
        while (timed.TryPeek(out var x) && x.t <= clock) { timed.TryDequeue(out x); e.Send(x.m); }
        e.Render(b); clock += blockTicks;
        int p = ScopePos; for (int i = 0; i < b.Length; i += 2) { Scope[p] = (b[i] + b[i + 1]) / 2; p = p + 1 & 4095; } ScopePos = p;
        if ((++tick & 7) == 0) State = e.Read();
    }
    void Steer(double span) // keep the block clock one buffer behind the present, so that every due event has arrived
    {
        double want = Stopwatch.GetTimestamp() - span, d = want - clock;
        if (Math.Abs(d) > Stopwatch.Frequency * 0.04) clock = want; else clock += d * 0.02;
    }
    public int Read(byte[] bytes, int off, int count)
    {
        var o = MemoryMarshal.Cast<byte, float>(bytes.AsSpan(off, count));
        lock (gate) { Steer(o.Length / 2 / (double)WaveFormat.SampleRate * Stopwatch.Frequency); rs.Read(o); }
        float v = Volume; if (v != 1) foreach (ref float x in o) x *= v;
        return count;
    }
    void SilentLoop()
    {
        var b = new float[Engine.Block * 2];
        while (!quit)
        {
            Thread.Sleep(10); if (audible) continue;
            lock (gate)
            {
                double end = Stopwatch.GetTimestamp(); if (end - clock > Stopwatch.Frequency * 0.2) clock = end - Stopwatch.Frequency * 0.02;
                while (clock + blockTicks < end) Block(b);
            }
        }
    }
    public void Dispose() { quit = true; Audible = false; silent?.Join(500); }
}

/// <summary>Finds the synths and passes events on. The default output is the board when it is there, else the built-in engine.</summary>
public sealed class Hub : IDisposable
{
    public const string BuiltinName = "内蔵音源";
    public readonly BuiltinSynth Builtin = new();
    readonly Dictionary<string, WinMidiOut> open = []; readonly object gate = new();
    volatile IMidiOut def; List<string> seen = [];
    /// <summary>What the user chose; null = automatic</summary>
    public string? Wanted { get; private set; }
    public string DefaultName { get; private set; } = BuiltinName;
    public List<string> Names { get; private set; } = [];
    public static bool IsPico(string n) => n.Contains("Pico GM Synthesizer") || n.Contains("TinyUSB MIDI");
    public Hub() => def = Builtin;
    public bool Hardware => def != Builtin;
    public double Latency => def.LatencySec;

    /// <summary>True when the default output has changed and needs its settings again.</summary>
    public bool Refresh()
    {
        var names = WinMidiOut.Names(); bool same = names.SequenceEqual(seen);
        lock (gate)
        {
            bool dead = false;
            foreach (var (n, o) in open.ToList()) if (!o.Alive || !same && !names.Contains(n)) { o.Dispose(); open.Remove(n); dead = true; }
            if (same && !dead) { if (!Hardware) Builtin.Poll(); return false; }
            seen = names; Names = names.Where(n => n != "" && !n.Contains("Wavetable Synth")).Distinct().ToList();
        }
        return Choose(Wanted) || true;
    }
    public bool Choose(string? wanted)
    {
        Wanted = wanted;
        string pick = wanted == BuiltinName ? BuiltinName : wanted != null && Names.Contains(wanted) ? wanted : wanted == null ? Names.Find(IsPico) ?? BuiltinName : BuiltinName;
        IMidiOut o = Builtin;
        if (pick != BuiltinName && Get(pick) is { } w) o = w; else pick = BuiltinName;
        bool changed = pick != DefaultName || o != def;
        def = o; DefaultName = pick;
        if (o == Builtin) Builtin.Audible = true; else Builtin.Silence();
        return changed;
    }
    WinMidiOut? Get(string name)
    {
        lock (gate)
        {
            if (open.TryGetValue(name, out var o)) return o;
            o = WinMidiOut.Open(name); if (o != null) open[name] = o;
            return o;
        }
    }
    public void Send(string? port, byte[] m, long qpc)
    {
        if (port == null) { var d = def; d.Send(m, qpc); if (d != Builtin) Builtin.Send(m, qpc); }
        else if (port == BuiltinName) Builtin.Send(m, qpc);
        else Get(port)?.Send(m, qpc);
    }
    public void Send(string? port, int st, int a, int b, long qpc = 0)
    {
        if (port == null) { var d = def; d.Send(st, a, b, qpc); if (d != Builtin) Builtin.Send(st, a, b, qpc); }
        else if (port == BuiltinName) Builtin.Send(st, a, b, qpc);
        else Get(port)?.Send(st, a, b, qpc);
    }
    public void Dispose() { lock (gate) { foreach (var o in open.Values) o.Dispose(); open.Clear(); } Builtin.Dispose(); }
}
