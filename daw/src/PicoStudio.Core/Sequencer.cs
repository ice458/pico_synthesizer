using System.Diagnostics;

namespace PicoStudio;

/// <summary>Plays a Sequence in real time on its own thread.</summary>
public sealed class Sequencer : IDisposable
{
    readonly Hub hub; readonly object gate = new(); readonly Thread thread; volatile bool quit;
    Sequence seq; int next; bool playing;
    double baseSec; long baseQpc;         // song time baseSec happens at baseQpc
    int from, origin; int click = -1; int lastTick = -1;
    readonly List<(int off, string? port, int ch, int key, int track)> sounding = [];
    double Freq => Stopwatch.Frequency;

    public bool Metronome; public bool Recording;
    public bool Playing => playing;
    public int LoopCount { get; private set; }
    /// <summary>Raised on the playback thread when the song has ended</summary>
    public event Action? Ended;

    public Sequencer(Hub hub, Project p)
    {
        this.hub = hub; seq = Sequence.Compile(p);
        thread = new Thread(Run) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "sequencer" }; thread.Start();
    }
    public Sequence Current => seq;

    /// <summary>Song position in ticks at a moment; negative during the count-in</summary>
    public double TickAt(long qpc) { lock (gate) return playing ? seq.Map.Tick(baseSec + (qpc - baseQpc) / Freq) : from; }
    public int Position { get { lock (gate) return playing ? Math.Max(from, (int)seq.Map.Tick(baseSec + (Stopwatch.GetTimestamp() - baseQpc) / Freq)) : from; } }
    public bool CountingIn { get { lock (gate) return playing && Stopwatch.GetTimestamp() < baseQpc; } }

    public void Set(Sequence s)
    {
        lock (gate)
        {
            if (playing)
            {
                long now = Stopwatch.GetTimestamp();
                if (now >= baseQpc) { double tick = seq.Map.Tick(baseSec + (now - baseQpc) / Freq); baseSec = s.Map.Sec(tick); baseQpc = now; }
                else baseSec = s.Map.Sec(from);
                next = lastTick < from ? s.Find(from, false) : s.Find(lastTick, true);
                for (int i = sounding.Count - 1; i >= 0; i--) // silence what has just been muted
                    if (!Array.Exists(s.Audible, a => a.track == sounding[i].track)) { var x = sounding[i]; hub.Send(x.port, 0x80 | x.ch, x.key, 64); sounding.RemoveAt(i); }
            }
            seq = s;
        }
    }
    /// <summary>Tells the synths everything about the song</summary>
    public void SendSetup(bool reset = true)
    {
        lock (gate)
        {
            var s = seq; long t = Stopwatch.GetTimestamp();
            if (reset) { sounding.Clear(); foreach (var (p, m) in s.SetupAll) if (m[0] == 0xF0 && SysEx.IsReset(m) != null) hub.Send(s.Ports[p], m, t); if (Slow(s)) Thread.Sleep(60); }
            foreach (var (p, m) in s.SetupAll) if (m[0] != 0xF0 || SysEx.IsReset(m) == null) hub.Send(s.Ports[p], m, t);
        }
    }
    bool Slow(Sequence s) => hub.Hardware && !Hub.IsPico(hub.DefaultName) || s.Ports.Any(p => p != null && p != Hub.BuiltinName && !Hub.IsPico(p)); // other synths need a pause after a reset

    public void Play(int tick, double countIn = 0)
    {
        lock (gate)
        {
            AllOff(); SendSetup(seq.Special);
            long now = Stopwatch.GetTimestamp();
            foreach (var e in seq.Chase(tick)) Send(e, now);
            from = origin = tick; lastTick = tick - 1; next = seq.Find(tick, false); LoopCount = 0;
            baseSec = seq.Map.Sec(tick); baseQpc = Stopwatch.GetTimestamp() + (long)((0.03 + countIn) * Freq);
            if (countIn > 0)
            {
                // clicks before the start: whole beats counted back from it
                double beat = seq.Map.Sec(tick + seq.Map.BeatLen(tick)) - baseSec; int n = (int)Math.Round(countIn / beat), num = seq.Map.Signature(tick).num;
                pre.Clear(); for (int i = 0; i < n; i++) pre.Enqueue((baseQpc - (long)((n - i) * beat * Freq), i % num == 0));
            }
            else pre.Clear();
            click = tick; playing = true;
        }
    }
    readonly Queue<(long t, bool bar)> pre = new();
    public void Stop()
    {
        lock (gate)
        {
            if (!playing) return;
            playing = false; from = origin; AllOff(); // back to where it began, ready to listen again
            foreach (var (_, port, ch) in seq.Audible) { hub.Send(seq.Ports[port], 0xB0 | ch, 64, 0); hub.Send(seq.Ports[port], 0xB0 | ch, 1, 0); hub.Send(seq.Ports[port], 0xE0 | ch, 0, 64); hub.Send(seq.Ports[port], 0xB0 | ch, 11, 127); }
        }
    }
    public void Locate(int tick) { tick = Math.Max(0, tick); lock (gate) if (playing) Play(tick); else from = tick; }
    public void Panic()
    {
        lock (gate)
        {
            sounding.Clear();
            foreach (var p in seq.Ports) for (int c = 0; c < 16; c++) { hub.Send(p, 0xB0 | c, 64, 0); hub.Send(p, 0xB0 | c, 123, 0); hub.Send(p, 0xB0 | c, 120, 0); }
            SendSetup();
        }
    }
    void AllOff() { foreach (var x in sounding) hub.Send(x.port, 0x80 | x.ch, x.key, 64, Stopwatch.GetTimestamp()); sounding.Clear(); }
    void Send(in SeqEv e, long t) { if (e.Data != null) hub.Send(seq.Ports[e.Port], e.Data, t); else hub.Send(seq.Ports[e.Port], e.St, e.A, e.B, t); }
    void Click(bool bar, long t) { if (!Metronome && !Recording) return; hub.Send(null, 0x99, bar ? 34 : 33, bar ? 110 : 80, t); hub.Send(null, 0x89, bar ? 34 : 33, 64, t + (long)(Freq * 0.03)); }

    void Run()
    {
        WinMm.timeBeginPeriod(1);
        while (!quit)
        {
            long now = Stopwatch.GetTimestamp(); double wait = 1;
            bool ended = false;
            if (playing) lock (gate) if (playing) ended = Work(now, out wait);
            if (ended) Ended?.Invoke();
            if (wait > 0.002) Thread.Sleep(1);
            else { long t = now + (long)(wait * Freq); while (Stopwatch.GetTimestamp() < t) Thread.SpinWait(20); }
        }
        WinMm.timeEndPeriod(1);
    }
    long Due(int tick) => baseQpc + (long)((seq.Map.Sec(tick) - baseSec) * Freq);

    /// <summary>Sends all that is due; wait = seconds to the next event</summary>
    bool Work(long now, out double wait)
    {
        while (true)
        {
            // the earliest of: count-in click, note off, event, click, loop end
            if (pre.Count > 0) { if (pre.Peek().t <= now) { var c = pre.Dequeue(); hub.Send(null, 0x99, c.bar ? 34 : 33, c.bar ? 110 : 80, c.t); continue; } wait = (pre.Peek().t - now) / Freq; return false; }
            int off = -1; for (int i = 0; i < sounding.Count; i++) if (off < 0 || sounding[i].off < sounding[off].off) off = i;
            int tOff = off >= 0 ? sounding[off].off : int.MaxValue, tEv = next < seq.Evs.Length ? seq.Evs[next].Tick : int.MaxValue;
            var beat = seq.Map.NextBeat(click); int loopEnd = seq.Loop && from < seq.LoopEnd ? seq.LoopEnd : int.MaxValue;
            int t = Math.Min(Math.Min(tOff, tEv), Math.Min(beat.tick, loopEnd)); long due = Due(t);
            if (due > now) { wait = (due - now) / Freq; return !seq.Loop && !Recording && sounding.Count == 0 && next >= seq.Evs.Length && Due(seq.End) < now && Finish(); }
            if (t == loopEnd)
            {
                foreach (var x in sounding) hub.Send(x.port, 0x80 | x.ch, x.key, 64, due); sounding.Clear();
                foreach (var (_, port, ch) in seq.Audible) { hub.Send(seq.Ports[port], 0xB0 | ch, 64, 0, due); hub.Send(seq.Ports[port], 0xB0 | ch, 1, 0, due); hub.Send(seq.Ports[port], 0xE0 | ch, 0, 64, due); hub.Send(seq.Ports[port], 0xB0 | ch, 11, 127, due); }
                foreach (var e in seq.Chase(seq.LoopStart)) if (e.Data == null && !((e.St & 0xF0) == 0xB0 && e.A is 0 or 32 or 6 or 38 or (>= 96 and <= 101)) && (e.St & 0xF0) != 0xC0) Send(e, due);
                baseSec = seq.Map.Sec(seq.LoopStart); baseQpc = due; from = seq.LoopStart; click = from; lastTick = from - 1; next = seq.Find(from, false); LoopCount++;
                continue;
            }
            if (t == tOff) { var x = sounding[off]; hub.Send(x.port, 0x80 | x.ch, x.key, 64, due); sounding.RemoveAt(off); continue; }
            if (t == beat.tick) { Click(beat.bar, due); click = t + 1; continue; }
            var ev = seq.Evs[next++]; lastTick = t;
            // the loop above takes one event at a time, and Set() must not skip the rest of this tick
            Emit(ev, due);
            while (next < seq.Evs.Length && seq.Evs[next].Tick == t) Emit(seq.Evs[next++], due);
        }
    }
    void Emit(in SeqEv e, long due)
    {
        if ((e.St & 0xF0) == 0x90)
        {
            string? port = seq.Ports[e.Port]; int ch = e.St & 15, key = e.A;
            int i = sounding.FindIndex(x => x.key == key && x.ch == ch && x.port == port);
            if (i >= 0) { hub.Send(port, 0x80 | ch, key, 64, due); sounding.RemoveAt(i); }
            sounding.Add((e.Tick + e.Dur, port, ch, key, e.Track));
        }
        Send(e, due);
    }
    bool Finish() { playing = false; from = origin; return true; }
    public (int track, int key)[] Sounding() { lock (gate) return sounding.Select(x => (x.track, x.key)).ToArray(); }
    public void Dispose() { quit = true; thread.Join(500); lock (gate) { playing = false; AllOff(); } }
}
