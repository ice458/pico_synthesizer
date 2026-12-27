namespace PicoStudio;

/// <summary>Whole bars of the song: all tracks, tempos, signatures and marks move together. Every operation is one undo step.</summary>
public sealed partial class Editor
{
    const int Early = 40; // a note played this much before a bar line belongs to the bar after it

    /// <summary>The bar before this tick is cut short by a signature change here</summary>
    bool Uneven(int at) => at > 0 && Map.BarStart(at - 1) + Map.BarLenAt(at - 1) != at;

    /// <summary>Cuts all clips at a bar line</summary>
    void CutAll(int at)
    {
        foreach (var t in P.Tracks) foreach (var c in t.Clips.Where(c => c.Start < at && c.End > at).ToList())
        {
            foreach (var n in c.Notes) { int d = at - c.Start - n.Tick; if (d is > 0 and <= Early && n.Len > d + Early) { n.Tick += d; n.Len -= d; } }
            SplitClip(t, c, at);
        }
    }

    // ---- what is in force at a place: controllers, bends, pressure, tones
    static int StateKey(Ev e) => (e.St & 0xF0) switch { 0xB0 when e.A is 6 or 38 or 84 or (>= 96 and <= 101) or >= 120 => -1, 0xA0 or 0xB0 => e.St << 8 | e.A, 0xC0 or 0xD0 or 0xE0 => e.St << 8, _ => -1 };
    static Dictionary<int, Ev> StateAt(Track t, int tick)
    {
        var r = new Dictionary<int, Ev>();
        foreach (var c in t.Clips.Where(c => c.Start < tick).OrderBy(c => c.Start)) foreach (var e in c.Evs.Where(e => e.Tick >= 0 && e.Tick < c.Len && c.Start + e.Tick < tick).OrderBy(e => e.Tick)) if (StateKey(e) is >= 0 and int k) r[k] = e;
        return r;
    }
    static Ev RestOf(Track t, int key)
    {
        int st = key >> 8, a = key & 127;
        return (st & 0xF0) switch { 0xE0 => new(0, st, 0, 64), 0xD0 => new(0, st, 0, 0), 0xC0 => new(0, st, t.Prog, 0), 0xA0 => new(0, st, a, 0), _ => new(0, st, a, a == 0 ? t.Bank : a == 32 ? t.BankLsb : LaneRest(t, a)) };
    }
    /// <summary>Makes the music from tick on start with the given state, where it would now find another one</summary>
    static void SetState(Track t, int tick, Dictionary<int, Ev> want)
    {
        if (t.Clips.Where(c => c.End > tick).MinBy(c => c.Start) is not { } c) return;
        int at = Math.Max(0, tick - c.Start); var now = StateAt(t, tick); var add = new List<Ev>();
        foreach (int k in want.Keys.Union(now.Keys).Order())
        {
            var w = want.TryGetValue(k, out var x) ? x : RestOf(t, k); var h = now.TryGetValue(k, out var y) ? y : RestOf(t, k);
            if ((w.A, w.B) == (h.A, h.B) || c.Evs.Exists(e => e.Tick == at && StateKey(e) == k)) continue;
            var n = w.Copy(); n.Tick = at; add.Add(n);
        }
        if (add.Count > 0) { c.Evs.InsertRange(0, add); SortEvs(c); }
    }

    void Shift(int from, int d, bool atStart)
    {
        bool Moves(int tick) => tick >= from && (tick > 0 || !atStart);
        foreach (var t in P.Tracks) foreach (var c in t.Clips) if (c.Start >= from) c.Start += d;
        foreach (var x in P.Tempos) if (Moves(x.Tick)) x.Tick += d;
        foreach (var x in P.Sigs) if (Moves(x.Tick)) x.Tick += d;
        foreach (var x in P.Sys) if (Moves(x.Tick)) x.Tick += d;
        foreach (var x in P.Markers) if (x.Tick >= from) x.Tick += d;
    }
    /// <summary>Puts a tempo and a signature here if others are in force; the lists are in order afterwards</summary>
    void SetTime(int at, double bpm, (int num, int den) sig, bool force)
    {
        P.Tempos.Sort((a, b) => a.Tick - b.Tick); P.Sigs.Sort((a, b) => a.Tick - b.Tick);
        if (!P.Tempos.Exists(x => x.Tick == at) && (at == 0 || P.Tempos.LastOrDefault(x => x.Tick < at)?.Bpm != bpm)) P.Tempos.Add(new() { Tick = at, Bpm = bpm });
        var s = P.Sigs.LastOrDefault(x => x.Tick < at);
        if (!P.Sigs.Exists(x => x.Tick == at) && (force || at == 0 || (s?.Num, s?.Den) != (sig.num, sig.den))) P.Sigs.Add(new() { Tick = at, Num = sig.num, Den = sig.den });
        P.Tempos.Sort((a, b) => a.Tick - b.Tick); P.Sigs.Sort((a, b) => a.Tick - b.Tick);
    }
    void BarsDone(Func<int, int> move)
    {
        int pos = Seq.Position; Notes.Clear(); Clips.Clear(); Commit(); if (!Seq.Playing && move(pos) != pos) { Seq.Locate(move(pos)); Raise(); }
    }

    /// <summary>Empty bars before a bar, in the signature of the bar before it</summary>
    public void InsertBars(int at, int bars)
    {
        if (Seq.Recording || bars < 1) return; Commit(); at = Map.BarStart(at); int before = Math.Max(0, at - 1), d = bars * Map.BarLenAt(before); var sig = Map.Signature(before); double bpm = Map.Bpm(before); bool uneven = Uneven(at);
        CutAll(at); Shift(at, d, at == 0); SetTime(at, bpm, sig, uneven);
        if (P.LoopStart >= at) P.LoopStart += d; if (P.LoopEnd > at) P.LoopEnd += d;
        BarsDone(p => p > at ? p + d : p);
    }

    /// <summary>Takes bars out; what follows moves up and sounds as it did</summary>
    public void DeleteBars(int a, int b)
    {
        if (Seq.Recording) return; Commit(); a = Map.BarStart(a); b = Map.BarCeil(b); if (b <= a) return; int d = b - a; bool more = b < P.End, uneven = Uneven(a);
        int src = more ? b : Math.Max(0, a - 1); double bpm = Map.Bpm(src); var sig = Map.Signature(src);
        CutAll(a); CutAll(b); var state = P.Tracks.Select(t => StateAt(t, b)).ToList();
        foreach (var t in P.Tracks) t.Clips.RemoveAll(c => c.Start >= a && c.Start < b);
        P.Tempos.RemoveAll(x => x.Tick >= a && x.Tick < b); P.Sigs.RemoveAll(x => x.Tick >= a && x.Tick < b); P.Markers.RemoveAll(x => x.Tick >= a && x.Tick < b); foreach (var x in P.Sys) if (x.Tick >= a && x.Tick < b) x.Tick = a;
        // from b on, not from a: the SysEx above stays where it is
        foreach (var x in P.Sys) if (x.Tick >= b) x.Tick -= d; foreach (var x in P.Tempos) if (x.Tick >= b) x.Tick -= d; foreach (var x in P.Sigs) if (x.Tick >= b) x.Tick -= d; foreach (var x in P.Markers) if (x.Tick >= b) x.Tick -= d;
        foreach (var t in P.Tracks) foreach (var c in t.Clips) if (c.Start >= b) c.Start -= d;
        SetTime(a, bpm, sig, uneven); for (int i = 0; i < P.Tracks.Count; i++) SetState(P.Tracks[i], a, state[i]);
        int Move(int p) => p <= a ? p : p < b ? a : p - d;
        P.LoopStart = Move(P.LoopStart); P.LoopEnd = Move(P.LoopEnd); if (P.LoopEnd <= P.LoopStart) P.Loop = false;
        BarsDone(Move);
    }

    /// <summary>Plays bars once more right behind themselves; what follows moves back</summary>
    public void RepeatBars(int a, int b)
    {
        if (Seq.Recording) return; Commit(); a = Map.BarStart(a); b = Map.BarCeil(b); if (b <= a) return; int d = b - a; double bpm = Map.Bpm(a), bpmB = Map.Bpm(b); var sig = Map.Signature(a); var sigB = Map.Signature(b); bool uneven = Uneven(b);
        CutAll(a); CutAll(b); var atA = P.Tracks.Select(t => StateAt(t, a)).ToList(); var atB = P.Tracks.Select(t => StateAt(t, b)).ToList();
        Shift(b, d, false);
        foreach (var t in P.Tracks) foreach (var c in t.Clips.Where(c => c.Start >= a && c.Start < b).ToList()) { var n = c.Copy(); n.Start += d; n.Notes.RemoveAll(x => !n.Sounds(x)); n.Evs.RemoveAll(x => x.Tick < 0 || x.Tick >= n.Len); t.Clips.Add(n); }
        P.Tempos.AddRange(P.Tempos.Where(x => x.Tick >= a && x.Tick < b && x.Tick > 0).Select(x => new TempoEv { Tick = x.Tick + d, Bpm = x.Bpm }).ToList());
        P.Sigs.AddRange(P.Sigs.Where(x => x.Tick >= a && x.Tick < b && x.Tick > 0).Select(x => new SigEv { Tick = x.Tick + d, Num = x.Num, Den = x.Den }).ToList());
        P.Markers.AddRange(P.Markers.Where(x => x.Tick >= a && x.Tick < b).Select(x => new Marker { Tick = x.Tick + d, Text = x.Text }).ToList());
        SetTime(b, bpm, sig, uneven); SetTime(b + d, bpmB, sigB, uneven);
        for (int i = 0; i < P.Tracks.Count; i++) { SetState(P.Tracks[i], b, atA[i]); SetState(P.Tracks[i], b + d, atB[i]); }
        if (P.LoopStart >= b) P.LoopStart += d; if (P.LoopEnd > b) P.LoopEnd += d;
        BarsDone(p => p >= b ? p + d : p);
    }
}
