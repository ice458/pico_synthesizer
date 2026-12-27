namespace PicoStudio;

/// <summary>Ticks to seconds and bars. Immutable, so the playback thread may keep one.</summary>
public sealed class TimeMap
{
    readonly int[] tt; readonly double[] ts, bpm;
    readonly (int tick, int bar, int num, int den)[] sig;

    public TimeMap(Project p)
    {
        var t = p.Tempos.OrderBy(x => x.Tick).ToList();
        if (t.Count == 0 || t[0].Tick > 0) t.Insert(0, new() { Tick = 0, Bpm = t.Count > 0 ? t[0].Bpm : 120 });
        tt = t.Select(x => x.Tick).ToArray(); bpm = t.Select(x => Math.Clamp(x.Bpm, 5, 1000)).ToArray(); ts = new double[tt.Length];
        for (int i = 1; i < tt.Length; i++) ts[i] = ts[i - 1] + (tt[i] - tt[i - 1]) * 60.0 / bpm[i - 1] / Project.Ppq;
        var s = p.Sigs.OrderBy(x => x.Tick).ToList();
        if (s.Count == 0 || s[0].Tick > 0) s.Insert(0, new());
        sig = new (int, int, int, int)[s.Count];
        sig[0] = (0, 0, s[0].Num, s[0].Den);
        for (int i = 1; i < s.Count; i++)
        {
            var q = sig[i - 1]; int bl = BarLen(q.num, q.den);
            sig[i] = (s[i].Tick, q.bar + (s[i].Tick - q.tick + bl - 1) / bl, s[i].Num, s[i].Den);
        }
    }
    static int BarLen(int num, int den) => Math.Max(1, num * Project.Ppq * 4 / den);
    int TempoAt(double tick) { int i = Array.BinarySearch(tt, (int)Math.Floor(tick)); return i >= 0 ? i : Math.Max(0, ~i - 1); }
    public double Bpm(int tick) => bpm[TempoAt(tick)];
    public double Sec(double tick) { int i = TempoAt(tick); return ts[i] + (tick - tt[i]) * 60.0 / bpm[i] / Project.Ppq; }
    public double Tick(double sec)
    {
        int i = Array.BinarySearch(ts, sec); if (i < 0) i = Math.Max(0, ~i - 1);
        return tt[i] + (sec - ts[i]) * bpm[i] / 60 * Project.Ppq;
    }
    (int tick, int bar, int num, int den) SigAt(int tick) { int i = sig.Length - 1; while (i > 0 && sig[i].tick > tick) i--; return sig[i]; }
    public (int num, int den) Signature(int tick) { var s = SigAt(tick); return (s.num, s.den); }
    public int BeatLen(int tick) { var s = SigAt(tick); return Project.Ppq * 4 / s.den; }
    public int BarLenAt(int tick) { var s = SigAt(tick); return BarLen(s.num, s.den); }
    /// <summary>Zero-based bar and beat, and the rest in ticks</summary>
    public (int bar, int beat, int tick) Bar(int tick)
    {
        tick = Math.Max(0, tick); var s = SigAt(tick); int bl = BarLen(s.num, s.den), r = tick - s.tick, b = Project.Ppq * 4 / s.den;
        return (s.bar + r / bl, r % bl / b, r % bl % b);
    }
    public int BarStart(int tick) { tick = Math.Max(0, tick); var s = SigAt(tick); int bl = BarLen(s.num, s.den); return s.tick + (tick - s.tick) / bl * bl; }
    /// <summary>The start of the following bar (a signature change may cut a bar short)</summary>
    public int NextBar(int tick)
    {
        int n = BarStart(tick) + BarLenAt(tick);
        foreach (var s in sig) if (s.tick > tick && s.tick < n) return s.tick;
        return n;
    }
    public int BarCeil(int tick) { int b = BarStart(tick); return b == tick ? tick : NextBar(tick); }
    public int TickOfBar(int bar) { int i = sig.Length - 1; while (i > 0 && sig[i].bar > bar) i--; return sig[i].tick + (bar - sig[i].bar) * BarLen(sig[i].num, sig[i].den); }
    /// <summary>First beat at or after the tick; bar tells whether it starts a bar</summary>
    public (int tick, bool bar) NextBeat(int tick)
    {
        int b0 = BarStart(tick), bl = BeatLen(tick), t = b0 + (tick - b0 + bl - 1) / bl * bl, nb = NextBar(tick);
        if (tick == b0) return (b0, true);
        return t >= nb ? (nb, true) : (t, false);
    }
}
