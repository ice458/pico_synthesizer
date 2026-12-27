namespace PicoStudio;

/// <summary>One thing to send. St 90 carries its length in Dur; St F0 has the message in Data.</summary>
public struct SeqEv
{
    public int Tick, Dur, Port, Track; public byte St, A, B; public byte[]? Data;
}

/// <summary>What a synth is told before the music starts.</summary>
public static class Setup
{
    public static IEnumerable<byte[]> Global(Project p)
    {
        yield return SysEx.Reset(p.Reset);
        foreach (var m in p.Fx.Messages()) yield return m;
    }

    /// <summary>all: also what is at its default, for a synth in an unknown state</summary>
    public static IEnumerable<byte[]> Of(Track t, bool all)
    {
        int c = t.Channel;
        byte[] Cc(int n, int v) => [(byte)(0xB0 | c), (byte)n, (byte)v];
        if (all || t.Drum != (c == 9 ? 1 : 0)) yield return SysEx.DrumPart(c, t.Drum);
        yield return Cc(0, t.Bank); yield return Cc(32, t.BankLsb); yield return [(byte)(0xC0 | c), (byte)t.Prog];
        foreach (var (cc, def) in Track.Settings) if (all || t.Get(cc) != def) yield return Cc(cc, t.Get(cc));
        if (all || t.BendRange != 2) { yield return Cc(101, 0); yield return Cc(100, 0); yield return Cc(6, t.BendRange); yield return Cc(101, 127); yield return Cc(100, 127); }
        if (all) { yield return Cc(1, 0); yield return Cc(11, 127); yield return Cc(64, 0); yield return Cc(66, 0); yield return Cc(67, 0); yield return [(byte)(0xE0 | c), 0, 64]; yield return [(byte)(0xD0 | c), 0]; }
    }
}

/// <summary>The song as a sorted, immutable list that the playback thread can read while the user keeps editing.</summary>
public sealed class Sequence
{
    public SeqEv[] Evs = [];
    public string?[] Ports = [null];
    public TimeMap Map;
    public int End;
    public bool Loop; public int LoopStart, LoopEnd;
    /// <summary>SysEx, RPN or NRPN in the song: a restart needs a full reset to undo them</summary>
    public bool Special;
    public (int port, byte[] msg)[] SetupAll = [];
    public (int track, int port, int ch)[] Audible = [];

    Sequence(Project p) => Map = new(p);

    public static byte[] Bytes(int st, int a, int b) => (st & 0xE0) == 0xC0 ? [(byte)st, (byte)a] : [(byte)st, (byte)a, (byte)b];

    public static Sequence Compile(Project p, Predicate<Track>? only = null)
    {
        var s = new Sequence(p) { End = p.End, Loop = p.Loop && p.LoopEnd > p.LoopStart, LoopStart = p.LoopStart, LoopEnd = p.LoopEnd };
        var ports = new List<string?> { null }; var l = new List<SeqEv>(); var setup = new List<(int, byte[])>(); var aud = new List<(int, int, int)>();
        bool solo = p.Tracks.Exists(t => t.Solo);
        foreach (var t in p.Tracks) if (!ports.Contains(t.Port)) ports.Add(t.Port);
        for (int i = 0; i < ports.Count; i++) foreach (var m in Setup.Global(p)) setup.Add((i, m));
        foreach (var e in p.Sys) l.Add(new() { Tick = e.Tick, St = 0xF0, Data = e.Data });
        s.Special = p.Sys.Count > 0;
        foreach (var t in p.Tracks)
        {
            int port = ports.IndexOf(t.Port);
            foreach (var m in Setup.Of(t, true)) setup.Add((port, m));
            if (t.Mute || solo && !t.Solo || only != null && !only(t)) continue;
            aud.Add((t.Id, port, t.Channel));
            foreach (var e in Notes(t))
            {
                var x = e; x.Port = port; x.Track = t.Id; if (x.St != 0xF0) x.St |= (byte)t.Channel;
                if ((x.St & 0xF0) == 0xB0 && x.A is >= 96 and <= 101) s.Special = true;
                l.Add(x);
            }
        }
        int n = 0;
        s.Evs = l.Select(e => (e, n: n++)).OrderBy(x => x.e.Tick).ThenBy(x => (x.e.St & 0xF0) == 0x90 ? 1 : 0).ThenBy(x => x.n).Select(x => x.e).ToArray();
        s.Ports = ports.ToArray(); s.SetupAll = setup.ToArray(); s.Audible = aud.ToArray();
        return s;
    }

    /// <summary>Index of the first event after the tick (or at it)</summary>
    public int Find(int tick, bool after)
    {
        int a = 0, b = Evs.Length; if (after) tick++;
        while (a < b) { int m = (a + b) / 2; if (Evs[m].Tick < tick) a = m + 1; else b = m; }
        return a;
    }

    /// <summary>Everything before the tick that still matters there: controllers with their last value, the rest in full.</summary>
    public List<SeqEv> Chase(int tick)
    {
        int n = Find(tick, false); var last = new Dictionary<int, int>(); var r = new List<SeqEv>();
        static int KeyOf(in SeqEv e) => (e.St & 0xF0) switch
        {
            0xB0 when e.A is not (0 or 32 or 6 or 38 or 84 or (>= 96 and <= 101) or >= 120) => e.Port << 16 | e.St << 8 | e.A,
            0xA0 => e.Port << 16 | e.St << 8 | e.A,
            0xD0 or 0xE0 => e.Port << 16 | e.St << 8,
            _ => -1,
        };
        for (int i = 0; i < n; i++) { int k = KeyOf(Evs[i]); if (k >= 0) last[k] = i; }
        for (int i = 0; i < n; i++)
        {
            if ((Evs[i].St & 0xF0) == 0x90 || (Evs[i].St & 0xF0) == 0xB0 && Evs[i].A is 84 or 120 or >= 123) continue;
            int k = KeyOf(Evs[i]); if (k < 0 || last[k] == i) r.Add(Evs[i]);
        }
        return r;
    }

    /// <summary>A track with separate note ons and offs, in playing order (for files and rendering)</summary>
    public static List<Ev> Flatten(Track t)
    {
        var l = new List<(int t, int o, Ev e)>();
        foreach (var e in Notes(t))
            if (e.St == 0x90) { l.Add((e.Tick, 2, new(e.Tick, 0x90, e.A, e.B))); l.Add((e.Tick + e.Dur, 0, new(e.Tick + e.Dur, 0x80, e.A, 64))); }
            else l.Add((e.Tick, 1, new(e.Tick, e.St, e.A, e.B, e.Data)));
        return l.OrderBy(x => x.t).ThenBy(x => x.o).Select(x => x.e).ToList(); // stable
    }

    // ---------------------------------------------------------------- expression
    const int Step = 20; // ticks between generated values, about 10 ms at 120 bpm
    delegate double Shape(double u, double tick); // u: 0..1 through the span; ticks since its start
    readonly record struct Span(int A, int B, Shape F);

    static int Hash(int a, int b) { uint h = (uint)a * 2654435761u ^ (uint)b * 2246822519u; h ^= h >> 15; h *= 3266489917u; h ^= h >> 13; return (int)(h & 0x7FFFFFFF); }
    static double Smooth(double x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }

    static IEnumerable<SeqEv> Notes(Track t)
    {
        var evs = new List<Ev>(); var notes = new List<Note>(); // absolute ticks
        foreach (var c in t.Clips.OrderBy(c => c.Start))
        {
            foreach (var e in c.Evs) if (e.Tick >= 0 && e.Tick < c.Len) { var x = e.Copy(); x.Tick += c.Start; evs.Add(x); }
            foreach (var n in c.Notes) if (c.Sounds(n)) { var x = n.Copy(); x.Len = Math.Max(1, Math.Min(n.Len, c.Len - n.Tick)); x.Tick += c.Start; notes.Add(x); }
        }
        if (notes.Count > 0 && (t.Human > 0 || t.Drum == 0 && (t.Auto > 0 || notes.Exists(n => n.X.Any)))) Express(t, notes, evs);
        foreach (var e in evs) yield return new() { Tick = e.Tick, St = e.St, A = e.A, B = e.B, Data = e.Data };
        foreach (var n in notes) yield return new() { Tick = n.Tick, Dur = n.Len, St = 0x90, A = (byte)n.Key, B = (byte)n.Vel };
    }

    static void Express(Track t, List<Note> notes, List<Ev> evs)
    {
        notes.Sort((a, b) => a.Tick != b.Tick ? a.Tick - b.Tick : a.Key - b.Key);
        const int P = Project.Ppq;
        List<Span> bend = [], mod = [], expr = [];
        if (t.Drum == 0)
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i]; var x = n.X;
                int j = i + 1; while (j < notes.Count && notes[j].Tick == n.Tick) j++;
                int next = j < notes.Count ? notes[j].Tick : int.MaxValue / 2;
                bool chord = i > 0 && notes[i - 1].Tick == n.Tick || i + 1 < notes.Count && notes[i + 1].Tick == n.Tick;
                if (t.Auto > 0 && !chord)
                {
                    // a player's habits: long notes start to sing, the line leans towards its high notes
                    double a = t.Auto / 100.0;
                    if (n.Len >= P * 3 / 4) { if (x.Vib == 0) x.Vib = (int)(a * Math.Min(1, n.Len / (P * 2.0)) * 75); if (x.Swell == 0 && x.Dyn == 0) x.Swell = (int)(a * 45); }
                    int near = 0, cnt = 0; for (int k = Math.Max(0, i - 4); k < Math.Min(notes.Count, i + 5); k++) { near += notes[k].Key; cnt++; }
                    n.Vel = Math.Clamp((int)Math.Round(n.Vel + a * (Math.Clamp(n.Key - near / (double)cnt, -8, 8) * 1.2 + (n.Tick % (P * 4) == 0 ? 4 : 0))), 1, 127);
                }
                if (!x.Any) continue;
                int end = Math.Min(n.End, next), len = Math.Max(1, end - n.Tick);
                if (x.Glide > 0 && i > 0)
                {
                    int k = i - 1; while (k > 0 && notes[k].Tick == n.Tick) k--;
                    int d = Math.Abs(notes[k].Key - n.Key);
                    if (notes[k].Tick < n.Tick && d > 0 && n.Tick - notes[k].End < P)
                    {
                        double sec = 0.03 + x.Glide * 0.0025; // whole way; CC5 counts per octave
                        int cc = Math.Clamp((int)Math.Round(Math.Log2(sec * 12 / d / 0.005) * 12.7), 0, 127);
                        evs.Add(new(n.Tick, 0xB0, 5, cc)); evs.Add(new(n.Tick, 0xB0, 84, notes[k].Key)); evs.Add(new(n.Tick + 1, 0xB0, 5, t.Get(5)));
                    }
                }
                int tin = Math.Min(180 + x.In, len * 2 / 3), tf = Math.Min(P / 2, len / 2), hold = Math.Min(next, n.End + P / 4);
                if (x.In > 0 || x.Fall > 0)
                {
                    double din = -Math.Min(2, t.BendRange) * x.In / 100.0, df = -t.BendRange * x.Fall / 100.0; // semitones
                    bend.Add(new(n.Tick, x.Fall > 0 ? hold : n.Tick + tin, (u, k) => ((x.In > 0 ? din * (1 - Smooth(k / tin)) : 0) + (x.Fall > 0 ? df * Math.Pow(Math.Clamp((k - (len - tf)) / tf, 0, 1), 1.6) : 0)) / Math.Max(1, t.BendRange) * 8192));
                }
                if (x.Vib > 0)
                {
                    double wait = Math.Min(len * 0.3, P * 0.5), rise = Math.Min(len * 0.4, P);
                    mod.Add(new(n.Tick, end, (u, k) => x.Vib * 1.27 * Smooth((k - wait) / rise)));
                }
                if (x.Dyn != 0 || x.Swell > 0)
                {
                    double d = Math.Abs(x.Dyn) / 100.0 * 0.75, w = x.Swell / 100.0 * 0.5;
                    expr.Add(new(n.Tick, hold, (u, k) =>
                    {
                        double v = Math.Clamp(k / len, 0, 1);
                        return (1 - d * (x.Dyn > 0 ? 1 - v : v)) * (1 - w * (1 - Math.Sin(Math.PI * Math.Min(1, 0.12 + v * 0.95))));
                    }));
                }
            }
        Merge(evs, 0xE0, 0, bend, (b, g) => b + g, 8192, 16383, 8);
        Merge(evs, 0xB0, 1, mod, Math.Max, 0, 127, 1);
        Merge(evs, 0xB0, 11, expr, (b, g) => b * g, 127, 127, 1);
        if (t.Human > 0)
            foreach (var n in notes)
            {
                double a = t.Human / 100.0; int h = Hash(n.Tick, n.Key), g = Hash(n.Tick, 200); // notes of a chord mostly move together
                int d = (int)Math.Round(a * ((g % 1000 / 499.5 - 1) * 18 + (h % 1000 / 499.5 - 1) * 8));
                n.Tick = Math.Max(0, n.Tick + d); n.Vel = Math.Clamp(n.Vel + (int)Math.Round(a * ((h / 1000 % 1000 / 499.5 - 1) * 14)), 1, 127);
            }
    }

    /// <summary>Joins generated curves with what is drawn in the same lane.</summary>
    static void Merge(List<Ev> evs, int st, int cc, List<Span> spans, Func<double, double, double> join, int def, int max, int min)
    {
        if (spans.Count == 0) return;
        bool Mine(Ev e) => e.St == st && (st == 0xE0 || e.A == cc);
        var own = evs.Where(Mine).OrderBy(e => e.Tick).ToList(); var gen = new List<Ev>(); int o = 0, cur = def, last = -1;
        int Val(Ev e) => st == 0xE0 ? e.B << 7 | e.A : e.B;
        void Put(int tick, double v, bool force)
        {
            int q = Math.Clamp((int)Math.Round(v), 0, max);
            if (q == last || !force && last >= 0 && Math.Abs(q - last) < min) return;
            gen.Add(st == 0xE0 ? new(tick, st, q & 127, q >> 7) : new(tick, st, cc, q)); last = q;
        }
        void Drawn(int to) { while (o < own.Count && own[o].Tick < to) { cur = Val(own[o]); Put(own[o].Tick, cur, true); o++; } }
        for (int i = 0; i < spans.Count; i++)
        {
            var s = spans[i]; int b = i + 1 < spans.Count ? Math.Min(s.B, spans[i + 1].A) : s.B;
            Drawn(s.A);
            for (int k = s.A; k < b; k += Step)
            {
                while (o < own.Count && own[o].Tick <= k) cur = Val(own[o++]);
                Put(k, join(cur, s.F((k - s.A) / (double)(s.B - s.A), k - s.A)), k == s.A);
            }
            while (o < own.Count && own[o].Tick < b) cur = Val(own[o++]);
            if (i + 1 >= spans.Count || spans[i + 1].A > b) Put(b, cur, true);
        }
        Drawn(int.MaxValue);
        int first = evs.FindIndex(Mine); evs.RemoveAll(Mine);
        evs.AddRange(gen);
    }
}
