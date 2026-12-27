using System.Diagnostics;

namespace PicoStudio;

/// <summary>The open song, the selection, undo, recording: everything the screen shows and changes. Used from one thread.</summary>
public sealed partial class Editor : IDisposable
{
    public Project P { get; private set; } = new();
    public readonly Hub Hub = new();
    public readonly MidiInputs Inputs = new();
    public readonly Sequencer Seq;
    public TimeMap Map { get; private set; }
    public string? FilePath { get; private set; }
    public int SelId { get; private set; }
    public Track? Sel => P.Track(SelId);
    public readonly HashSet<Note> Notes = [];
    public readonly HashSet<Clip> Clips = [];
    /// <summary>Grid in ticks</summary>
    public int Grid = Project.Ppq / 4;
    public bool Snap = true;
    public int LastLen = Project.Ppq / 4, LastVel = 100, ChordSize = 1;
    public bool RecQuantize, Step;
    public bool CountIn = true;
    /// <summary>Something changed: redraw. </summary>
    public event Action? Changed;
    public event Action<string>? Message;
    readonly Action<Action> post;

    public Editor(Action<Action> post)
    {
        this.post = post; Seq = new(Hub, P); Map = new(P);
        Seq.Ended += () => post(() => { if (!Seq.Playing) { if (Seq.Recording) StopRec(); Raise(); } });
        Inputs.Received = OnMidi;
        New();
    }
    public void Raise() { live = Sel; Changed?.Invoke(); }
    public void Say(string s) => Message?.Invoke(s);

    // ---------------------------------------------------------------- file
    void Install(Project p, string? path)
    {
        Seq.Stop(); P = p; FilePath = path; undo.Clear(); redo.Clear(); cur = saved = Take(null); Notes.Clear(); Clips.Clear();
        SelId = P.Tracks.FirstOrDefault()?.Id ?? 0; Seq.Locate(0); capture.Clear();
        Recompile(); Seq.SendSetup(); Raise();
    }
    public void New()
    {
        var p = new Project();
        var a = p.AddTrack(false); a.Prog = 0; p.AddTrack(true);
        Install(p, null);
    }
    public void Open(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext is ".mid" or ".midi" or ".smf" or ".rmi") Install(Smf.Import(File.ReadAllBytes(path), Path.GetFileNameWithoutExtension(path)), null);
        else Install(Project.Load(path), path);
    }
    /// <summary>Opens a copy: saving asks for a new file</summary>
    public void OpenCopy(string path) => Install(Project.Load(path), null);
    public void Recover(string path, string? original) { Install(Project.Load(path), original); saved = default; }
    public void Save(string path) { Commit(); P.Save(path); FilePath = path; saved = cur; Raise(); }
    public bool Dirty => !Same(cur, saved);

    // ---------------------------------------------------------------- undo: snapshots of the head and of every track; unchanged ones are shared
    record struct Snap1(byte[] Head, (int id, byte[] b)[] Tracks);
    readonly Stack<Snap1> undo = new(), redo = new(); Snap1 cur, saved;
    public bool CanUndo => undo.Count > 0;
    public bool CanRedo => redo.Count > 0;
    Snap1 Take(Snap1? old)
    {
        byte[] Share(byte[] b, byte[]? o) => o != null && b.AsSpan().SequenceEqual(o) ? o : b;
        var m = old?.Tracks?.ToDictionary(t => t.id, t => t.b);
        return new(Share(P.HeadBytes(), old?.Head), P.Tracks.Select(t => (t.Id, Share(Project.TrackBytes(t), m?.GetValueOrDefault(t.Id)))).ToArray());
    }
    static bool Same(in Snap1 a, in Snap1 b)
    {
        if (a.Tracks == null || b.Tracks == null || !a.Head.AsSpan().SequenceEqual(b.Head) || a.Tracks.Length != b.Tracks.Length) return false;
        for (int i = 0; i < a.Tracks.Length; i++) if (a.Tracks[i].id != b.Tracks[i].id || !ReferenceEquals(a.Tracks[i].b, b.Tracks[i].b) && !a.Tracks[i].b.AsSpan().SequenceEqual(b.Tracks[i].b)) return false;
        return true;
    }
    /// <summary>An edit is finished: one undo step</summary>
    public void Commit()
    {
        var s = Take(cur);
        if (!Same(s, cur)) { undo.Push(cur); redo.Clear(); cur = s; }
        Recompile(); Raise();
    }
    /// <summary>An edit is under way (dragging): hear and see it, no undo step yet</summary>
    public void Touch() { Recompile(); Raise(); }
    public void Undo() { Commit(); if (undo.Count > 0) { redo.Push(cur); Restore(undo.Pop()); } }
    public void Redo() { if (redo.Count > 0) { undo.Push(cur); Restore(redo.Pop()); } }
    void Restore(Snap1 s)
    {
        var keep = Sel == null ? [] : Notes.Select(n => (n, c: Sel.Clips.Find(c => c.Notes.Contains(n)))).Where(x => x.c != null).Select(x => (x.c!.Start + x.n.Tick, x.n.Key)).ToHashSet();
        var old = cur.Tracks.ToDictionary(t => t.id, t => t.b); var objs = P.Tracks.ToDictionary(t => t.Id);
        bool head = !ReferenceEquals(s.Head, cur.Head);
        var p = head ? Project.HeadFrom(s.Head) : P;
        p.Tracks = s.Tracks.Select(t => old.TryGetValue(t.id, out var b) && ReferenceEquals(b, t.b) ? objs[t.id] : Project.TrackFrom(t.b)).ToList();
        P = p; cur = s; if (Sel == null) SelId = P.Tracks.FirstOrDefault()?.Id ?? 0;
        Notes.Clear(); Clips.RemoveWhere(c => !P.Tracks.Exists(t => t.Clips.Contains(c)));
        if (Sel != null) foreach (var c in Sel.Clips) foreach (var n in c.Notes) if (keep.Contains((c.Start + n.Tick, n.Key))) Notes.Add(n);
        Recompile(); Seq.SendSetup(false); Raise();
    }
    void Recompile() { Map = new(P); Seq.Set(Sequence.Compile(P)); }

    // ---------------------------------------------------------------- tracks
    public void Select(Track? t) { if (t == null || t.Id == SelId) return; SelId = t.Id; Notes.Clear(); held.Clear(); Raise(); }
    public Track AddTrack(bool drum) { int i = P.Tracks.FindIndex(t => t.Id == SelId); var t = P.AddTrack(drum, i < 0 ? -1 : i + 1); SelId = t.Id; Notes.Clear(); Commit(); Seq.SendSetup(false); return t; }
    public void DeleteTrack(Track t)
    {
        int i = P.Tracks.IndexOf(t); P.Tracks.Remove(t); foreach (var c in t.Clips) Clips.Remove(c);
        if (t.Id == SelId) { Notes.Clear(); SelId = P.Tracks.Count > 0 ? P.Tracks[Math.Min(i, P.Tracks.Count - 1)].Id : 0; }
        Commit();
    }
    public void DuplicateTrack(Track t)
    {
        var c = Project.TrackFrom(Project.TrackBytes(t)); c.Id = P.NextId++; c.Solo = false;
        if (t.Drum == 0) { c.Channel = P.FreeChannel(); c.Color = c.Channel; }
        P.Tracks.Insert(P.Tracks.IndexOf(t) + 1, c); SelId = c.Id; Notes.Clear(); Commit(); Seq.SendSetup(false);
    }
    public void SetTone(Track t, int bank, int prog)
    {
        t.Bank = bank; t.BankLsb = 0; t.Prog = prog; int c = t.Channel;
        Hub.Send(t.Port, 0xB0 | c, 0, bank); Hub.Send(t.Port, 0xB0 | c, 32, 0); Hub.Send(t.Port, 0xC0 | c, prog, 0); Touch();
    }
    public void SetCc(Track t, int cc, int v) { t.Set(cc, v); Hub.Send(t.Port, 0xB0 | t.Channel, cc, t.Get(cc)); Touch(); }
    public void ResendTrack(Track t) { foreach (var m in Setup.Of(t, true)) Hub.Send(t.Port, m, 0); }
    public void SendFx() { foreach (var m in P.Fx.Messages()) Hub.Send(null, m, 0); }

    // ---------------------------------------------------------------- listening
    readonly List<(Track t, int key, long until)> preview = [];
    /// <summary>Lets a note sound for a moment</summary>
    public void Audition(Track t, int key, int vel = 100, double sec = 0.25)
    {
        PollPreview(true); Hub.Send(t.Port, 0x90 | t.Channel, key, vel); preview.Add((t, key, Stopwatch.GetTimestamp() + (long)(sec * Stopwatch.Frequency)));
    }
    public void AuditionMore(Track t, int key, int vel = 100, double sec = 0.25) { Hub.Send(t.Port, 0x90 | t.Channel, key, vel); preview.Add((t, key, Stopwatch.GetTimestamp() + (long)(sec * Stopwatch.Frequency))); }
    public void PollPreview(bool all = false)
    {
        long now = Stopwatch.GetTimestamp();
        for (int i = preview.Count - 1; i >= 0; i--) if (all || preview[i].until < now) { Hub.Send(preview[i].t.Port, 0x80 | preview[i].t.Channel, preview[i].key, 64); preview.RemoveAt(i); }
    }
    public IEnumerable<int> Previewed(Track t) => preview.Where(p => p.t == t).Select(p => p.key);

    // ---------------------------------------------------------------- grid
    public int SnapDown(int tick) { if (!Snap) return Math.Max(0, tick); int b = Map.BarStart(tick); return b + (Math.Max(0, tick) - b) / Grid * Grid; }
    public int SnapNear(int tick) => !Snap ? Math.Max(0, tick) : SnapDown(tick + Grid / 2);

    // ---------------------------------------------------------------- notes
    public static int Abs(Clip c, Note n) => c.Start + n.Tick;
    public static Clip? Owner(Track t, Note n) => t.Clips.Find(c => c.Notes.Contains(n));

    /// <summary>The clip that takes something at this tick: the one there, or a neighbour made longer, or a new one, always in whole bars.</summary>
    public Clip ClipFor(Track t, int tick, int len = 1)
    {
        var c = t.ClipAt(tick);
        int want = Map.BarCeil(tick + Math.Max(1, len));
        if (c == null)
        {
            int a = Map.BarStart(tick); var before = t.Clips.Where(x => x.End <= tick).MaxBy(x => x.End);
            if (before != null && before.End >= a) { c = before; c.Len = Map.NextBar(tick) - c.Start; }
            else { c = new() { Start = a, Len = Map.NextBar(tick) - a }; t.Clips.Add(c); }
        }
        int limit = t.Clips.Where(x => x != c && x.Start > c.Start).Select(x => x.Start).DefaultIfEmpty(int.MaxValue).Min();
        c.Len = Math.Min(Math.Max(c.End, want), limit) - c.Start;
        return c;
    }
    public Note AddNote(Track t, int tick, int len, int key, int vel, Nuance x = default)
    {
        var c = ClipFor(t, tick, len); var n = new Note(tick - c.Start, len, key, vel) { X = x }; c.Notes.Add(n); return n;
    }
    public void DeleteNotes(IEnumerable<Note> l) { if (Sel == null) return; var s = l.ToHashSet(); foreach (var c in Sel.Clips) c.Notes.RemoveAll(s.Contains); Notes.RemoveWhere(s.Contains); }

    /// <summary>After moving: puts notes into the clip under them, and cuts others that would sound on the same key.</summary>
    public void Settle(ICollection<Note> moved)
    {
        if (Sel is not { } t || moved.Count == 0) return;
        var set = moved as HashSet<Note> ?? [.. moved];
        foreach (var c in t.Clips.ToList())
            foreach (var n in c.Notes.Where(n => set.Contains(n) && (!c.Sounds(n) || n.End > c.Len)).ToList())
            {
                int abs = Math.Max(0, c.Start + n.Tick); var d = ClipFor(t, abs, n.Len);
                c.Notes.Remove(n); n.Tick = abs - d.Start; d.Notes.Add(n);
            }
        foreach (var c in t.Clips)
        {
            var hit = c.Notes.Where(set.Contains).ToList(); if (hit.Count == 0) continue;
            foreach (var g in c.Notes.GroupBy(n => n.Key).ToList())
            {
                if (!g.Any(set.Contains)) continue;
                var l = g.OrderBy(n => n.Tick).ThenBy(n => set.Contains(n) ? 1 : 0).ToList();
                for (int i = 0; i + 1 < l.Count; i++)
                    if (l[i].Tick == l[i + 1].Tick) { c.Notes.Remove(l[i]); Notes.Remove(l[i]); }
                    else if (l[i].End > l[i + 1].Tick && (set.Contains(l[i]) || set.Contains(l[i + 1]))) l[i].Len = l[i + 1].Tick - l[i].Tick;
            }
        }
    }
    public IEnumerable<(Clip c, Note n)> Selected() { if (Sel != null) foreach (var c in Sel.Clips) foreach (var n in c.Notes) if (Notes.Contains(n)) yield return (c, n); }
    /// <summary>The selected notes, or all of the track when nothing is selected</summary>
    public List<(Clip c, Note n)> Target() { var l = Selected().ToList(); return l.Count > 0 || Sel == null ? l : Sel.Clips.SelectMany(c => c.Notes.Where(c.Sounds).Select(n => (c, n))).ToList(); }

    public void Transpose(int d, bool inScale = false)
    {
        foreach (var (_, n) in Selected().ToList())
        {
            int k = n.Key + d;
            if (inScale && P.Scale > 0 && Math.Abs(d) == 1) while (k is > 0 and < 127 && !Tones.InScale(P, k)) k += d;
            n.Key = Math.Clamp(k, 0, 127);
        }
        Settle(Notes); Commit(); if (Selected().FirstOrDefault().n is { } f && !Seq.Playing) Audition(Sel!, f.Key, f.Vel);
    }
    public void Nudge(int d) { var l = Selected().ToList(); if (l.Count == 0) return; int min = l.Min(x => Abs(x.c, x.n)); d = Math.Max(d, -min); foreach (var (_, n) in l) n.Tick += d; Settle(Notes); Commit(); }
    public void Quantize(int grid, double strength = 1)
    {
        var l = Target(); foreach (var (c, n) in l) { int a = Abs(c, n), b = Map.BarStart(a), q = b + (int)Math.Round((a - b) / (double)grid) * grid; n.Tick += (int)Math.Round((q - a) * strength); }
        Settle(l.Select(x => x.n).ToHashSet()); Commit();
    }
    /// <summary>Joins each note to the next one, or shortens them all: 1 = up to the next note</summary>
    public void Legato()
    {
        var l = Target().OrderBy(x => Abs(x.c, x.n)).ToList();
        for (int i = 0; i < l.Count; i++) { int a = Abs(l[i].c, l[i].n), j = i + 1; while (j < l.Count && Abs(l[j].c, l[j].n) == a) j++; if (j < l.Count) l[i].n.Len = Math.Min(Abs(l[j].c, l[j].n) - a, Project.Ppq * 8); }
        Settle(l.Select(x => x.n).ToHashSet()); Commit();
    }
    public void Staccato() { foreach (var (_, n) in Target()) n.Len = Math.Max(30, n.Len / 2); Commit(); }
    /// <summary>Velocity rises or falls through the notes</summary>
    public void Ramp(int from, int to)
    {
        var l = Target(); if (l.Count == 0) return; int a = l.Min(x => Abs(x.c, x.n)), b = l.Max(x => Abs(x.c, x.n));
        foreach (var (c, n) in l) n.Vel = Math.Clamp((int)Math.Round(from + (to - from) * (Abs(c, n) - a) / (double)Math.Max(1, b - a)), 1, 127);
        Commit();
    }
    /// <summary>Spreads chords like a strummed guitar</summary>
    public void Strum(int ticks)
    {
        var l = Target();
        foreach (var g in l.GroupBy(x => Abs(x.c, x.n)).Where(g => g.Count() > 1)) { int i = 0; foreach (var (_, n) in g.OrderBy(x => x.n.Key)) { int d = Math.Min(i++ * ticks, n.Len - 1); n.Tick += d; n.Len -= d; } }
        Commit();
    }
    public void SetNuance(int kind, int v) { foreach (var (_, n) in Selected()) n.X[kind] = v; }

    List<(int t, Note n)> noteClip = []; List<(int dt, int track, Clip c)> clipClip = [];
    public bool HasNotes => noteClip.Count > 0;
    public void Copy()
    {
        var l = Selected().ToList(); if (l.Count == 0) return; int a = l.Min(x => Abs(x.c, x.n)); a = Snap ? SnapDown(a) : a;
        noteClip = l.Select(x => (Abs(x.c, x.n) - a, x.n.Copy())).ToList();
    }
    public void Paste(int at)
    {
        if (Sel is not { } t || noteClip.Count == 0) return; Notes.Clear();
        foreach (var (dt, n) in noteClip) Notes.Add(AddNote(t, at + dt, n.Len, n.Key, n.Vel, n.X));
        Settle(Notes); Commit();
    }
    /// <summary>Repeats the selected notes right behind themselves</summary>
    public void DuplicateNotes()
    {
        var l = Selected().ToList(); if (l.Count == 0) return; var old = noteClip; Copy();
        int a = SnapDown(l.Min(x => Abs(x.c, x.n))), b = l.Max(x => Abs(x.c, x.n) + x.n.Len), span = b - a, beat = Map.BeatLen(a), bar = Map.BarLenAt(a);
        int unit = span > beat * 2 ? bar : span > beat ? beat * 2 : span > Grid ? beat : Grid; // a phrase of nearly two bars repeats after two bars
        Paste(a + (span + unit - 1) / unit * unit); noteClip = old;
    }

    // ---------------------------------------------------------------- curves (controllers)
    /// <summary>A lane: 1..127 controller, 200 pitch bend, 201 channel pressure</summary>
    public static bool InLane(Ev e, int lane) => lane == 200 ? e.St == 0xE0 : lane == 201 ? e.St == 0xD0 : e.St == 0xB0 && e.A == lane;
    public static int LaneValue(Ev e, int lane) => lane == 200 ? e.B << 7 | e.A : lane == 201 ? e.A : e.B;
    public static int LaneMax(int lane) => lane == 200 ? 16383 : 127;
    public static Ev LaneEv(int tick, int lane, int v) => lane == 200 ? new(tick, 0xE0, v & 127, v >> 7) : lane == 201 ? new(tick, 0xD0, v, 0) : new(tick, 0xB0, lane, v);
    public static int LaneRest(Track t, int lane) => lane == 200 ? 8192 : lane == 11 ? 127 : Track.Default(lane) >= 0 ? t.Get(lane) : 0;

    /// <summary>Draws a straight piece of a curve between two points, replacing what was there</summary>
    public void DrawLane(Track t, int lane, int t0, int v0, int t1, int v1)
    {
        if (t1 < t0) (t0, v0, t1, v1) = (t1, v1, t0, v0);
        const int step = 20; int a = t0 / step * step, b = t1 / step * step, last = -1;
        ClearLane(t, lane, a, b + step);
        for (int k = a; k <= b; k += step)
        {
            int v = Math.Clamp(b == a ? v1 : (int)Math.Round(v0 + (v1 - v0) * (k - a) / (double)(b - a)), 0, LaneMax(lane));
            if (v == last) continue; last = v;
            var c = ClipFor(t, k); c.Evs.Add(LaneEv(k - c.Start, lane, v));
        }
        foreach (var c in t.Clips) SortEvs(c);
    }
    static void SortEvs(Clip c) { for (int i = 1; i < c.Evs.Count; i++) if (c.Evs[i - 1].Tick > c.Evs[i].Tick) { var s = c.Evs.OrderBy(e => e.Tick).ToList(); c.Evs.Clear(); c.Evs.AddRange(s); return; } }
    public void ClearLane(Track t, int lane, int a, int b) { foreach (var c in t.Clips) c.Evs.RemoveAll(e => InLane(e, lane) && c.Start + e.Tick >= a && c.Start + e.Tick < b); }
    public void SmoothLane(Track t, int lane, int a, int b)
    {
        var pts = t.Clips.SelectMany(c => c.Evs.Where(e => InLane(e, lane)).Select(e => (t: c.Start + e.Tick, v: LaneValue(e, lane)))).OrderBy(p => p.t).ToList();
        if (pts.Count < 2) return; a = Math.Max(a, pts[0].t); b = Math.Min(b, pts[^1].t); if (b <= a) return;
        double At(double x) { int i = pts.FindLastIndex(p => p.t <= x); return pts[Math.Max(0, i)].v; }
        int n = (b - a) / 20 + 1; const int w = 12; var o = new int[n];
        for (int i = 0; i < n; i++) { double s = 0, q = 0; for (int k = -w; k <= w; k++) { double g = Math.Exp(-k * k / 40.0), x = Math.Clamp(a + (i + k) * 20, a, b); s += g * At(x); q += g; } o[i] = (int)Math.Round(s / q); }
        for (int i = 0; i + 1 < n; i++) DrawLane(t, lane, a + i * 20, o[i], a + i * 20, o[i]);
    }

    // ---------------------------------------------------------------- clips
    /// <summary>Empties a range of a track, cutting clips where needed</summary>
    public void Carve(Track t, int a, int b, ICollection<Clip>? except = null)
    {
        foreach (var c in t.Clips.ToList())
        {
            if (except != null && except.Contains(c) || c.End <= a || c.Start >= b) continue;
            if (c.Start < a && c.End > b) { var r = SplitClip(t, c, b); c.Len = a - c.Start; _ = r; }
            else if (c.Start < a) c.Len = a - c.Start;
            else if (c.End > b) TrimLeft(c, b);
            else { t.Clips.Remove(c); Clips.Remove(c); }
        }
    }
    public static void TrimLeft(Clip c, int start) { int d = start - c.Start; c.Start = start; c.Len -= d; foreach (var n in c.Notes) n.Tick -= d; foreach (var e in c.Evs) e.Tick -= d; }
    public static Clip SplitClip(Track t, Clip c, int at)
    {
        int d = at - c.Start; var r = new Clip { Start = at, Len = c.End - at };
        r.Notes = c.Notes.Where(n => n.Tick >= d).ToList(); r.Evs = c.Evs.Where(e => e.Tick >= d).ToList();
        c.Notes.RemoveAll(n => n.Tick >= d); c.Evs.RemoveAll(e => e.Tick >= d); c.Len = d;
        foreach (var n in r.Notes) n.Tick -= d; foreach (var e in r.Evs) e.Tick -= d;
        t.Clips.Add(r); return r;
    }
    public Track? TrackOf(Clip c) => P.Tracks.Find(t => t.Clips.Contains(c));
    public void DeleteClips() { foreach (var t in P.Tracks) t.Clips.RemoveAll(Clips.Contains); Clips.Clear(); Notes.Clear(); Commit(); }
    public void SplitClips(int at) { bool any = false; foreach (var c in Clips.Count > 0 ? Clips.ToList() : Sel?.Clips.ToList() ?? []) if (at > c.Start && at < c.End && TrackOf(c) is { } t) { SplitClip(t, c, at); any = true; } if (any) Commit(); }
    public void CopyClips()
    {
        if (Clips.Count == 0) return; int a = Clips.Min(c => c.Start), k = Clips.Min(c => P.Tracks.IndexOf(TrackOf(c)!));
        clipClip = Clips.Select(c => (c.Start - a, P.Tracks.IndexOf(TrackOf(c)!) - k, c.Copy())).ToList();
    }
    public void PasteClips(int at, int track)
    {
        if (clipClip.Count == 0) return; Clips.Clear();
        foreach (var (dt, k, c) in clipClip)
        {
            if (track + k >= P.Tracks.Count) continue; var t = P.Tracks[track + k]; var n = c.Copy(); n.Start = at + dt;
            Carve(t, n.Start, n.End, Clips); t.Clips.Add(n); Clips.Add(n);
        }
        Commit();
    }
    public void DuplicateClips()
    {
        if (Clips.Count == 0) return; var old = clipClip; CopyClips();
        PasteClips(Clips.Max(c => c.End), Clips.Min(c => P.Tracks.IndexOf(TrackOf(c)!))); clipClip = old;
    }

    // ---------------------------------------------------------------- playing in
    readonly record struct Played(long Qpc, int St, int A, int B, double Tick); // Tick: song position when it was playing, else -1
    readonly List<Played> capture = [];
    readonly Dictionary<int, (long qpc, double tick, int vel)> held = [];
    public IReadOnlyDictionary<int, (long qpc, double tick, int vel)> Held => held;
    readonly Dictionary<int, double> lastCc = [];
    volatile Track? live; // for the driver thread
    long recFrom; int stepAt = -1; readonly HashSet<int> stepKeys = [];

    /// <summary>From the keyboard: heard at once on the selected track, then handed to the editor</summary>
    void OnMidi(int st, int a, int b, long qpc)
    {
        if (live is { } t) Hub.Send(t.Port, st & 0xF0 | t.Channel, a, b);
        double tick = Seq.Playing ? Seq.TickAt(qpc - (long)(Hub.Latency * Stopwatch.Frequency)) : -1;
        post(() => Input(st & 0xF0, a, b, qpc, tick));
    }
    /// <summary>A key pressed on the screen or the computer keyboard</summary>
    public void PlayKey(int key, int vel, bool on) => OnMidi(on ? 0x90 : 0x80, key, vel, Stopwatch.GetTimestamp());

    /// <summary>What comes in, on the editor's thread (public for tests)</summary>
    public void Input(int st, int a, int b, long qpc, double tick)
    {
        capture.Add(new(qpc, st, a, b, tick)); if (capture.Count > 20000) capture.RemoveRange(0, 5000);
        if (st == 0x90 && b > 0)
        {
            held[a] = (qpc, tick, b);
            if (Step && !Seq.Playing && Sel is { } t)
            {
                if (stepKeys.Count == 0) { stepAt = SnapDown(Seq.Position); Notes.Clear(); }
                stepKeys.Add(a); Notes.Add(AddNote(t, stepAt, Grid, a, b)); Settle(Notes.ToHashSet()); Touch();
            }
        }
        else if (st is 0x80 or 0x90)
        {
            if (held.Remove(a, out var h) && Seq.Recording && Sel is { } t) RecNote(t, h.tick, tick, a, h.vel);
            if (stepKeys.Remove(a) && stepKeys.Count == 0) { Seq.Locate(stepAt + Grid); Commit(); }
        }
        else if (Seq.Recording && Sel is { } t && tick >= recFrom && st is 0xB0 or 0xD0 or 0xE0 && !(st == 0xB0 && a >= 120)) RecCc(t, st, a, b, (int)tick);
        Raise();
    }
    void RecNote(Track t, double on, double off, int key, int vel)
    {
        if (on < 0 && off < 0) return;
        if (on < recFrom - Project.Ppq / 4) return;              // played during the count-in
        int a = Math.Max((int)recFrom, (int)Math.Round(on)), e = (int)Math.Round(off);
        if (e < a) e = P.Loop ? P.LoopEnd : a + 1;                // held across the end of the loop
        int len = Math.Max(20, e - a); if (RecQuantize) a = SnapNear(a);
        if (P.Loop && a >= P.LoopEnd) a = P.LoopStart;
        var n = AddNote(t, a, len, key, vel); Settle([n]); Touch();
    }
    void RecCc(Track t, int st, int a, int b, int tick)
    {
        int lane = st == 0xE0 ? 200 : st == 0xD0 ? 201 : a;
        if (lastCc.TryGetValue(lane, out double l) && tick > l && tick - l < Project.Ppq) ClearLane(t, lane, (int)l + 1, tick + 1); // a moving wheel replaces what was there
        lastCc[lane] = tick; var c = ClipFor(t, tick); c.Evs.Add(new(tick - c.Start, st, a, b)); SortEvs(c); Recompile();
    }
    public void Play() { Seq.Recording = false; Seq.Play(Seq.Position); Raise(); }
    public void Record()
    {
        if (Sel == null) { Say("録音するトラックを選んでください"); return; }
        if (Seq.Playing) { recFrom = Seq.Position; Seq.Recording = true; lastCc.Clear(); Raise(); return; } // punch in
        int from = P.Loop ? P.LoopStart : Seq.Position; recFrom = from; lastCc.Clear(); Seq.Recording = true;
        var m = Seq.Current.Map; Seq.Play(from, CountIn ? m.Sec(from + m.BarLenAt(from)) - m.Sec(from) : 0); Raise();
    }
    void StopRec()
    {
        double tick = Seq.TickAt(Stopwatch.GetTimestamp()); if (Sel is { } t) foreach (var (k, h) in held.ToList()) RecNote(t, h.tick, tick, k, h.vel);
        Seq.Recording = false; held.Clear(); Commit();
    }
    public void Stop() { if (Seq.Recording) StopRec(); Seq.Stop(); Raise(); }
    public void Toggle() { if (Seq.Playing) Stop(); else Play(); }

    public bool CanCapture => !Seq.Recording && capture.Exists(c => c.St == 0x90 && c.B > 0);
    /// <summary>Turns what was just played, without recording, into notes on the selected track. False: nothing was played.</summary>
    public bool Capture()
    {
        if (Sel is not { } t) return false;
        int end = capture.FindLastIndex(c => c.St is 0x80 or 0x90); if (end < 0) return false;
        // back to the last pause of 3 seconds, or to where playing started or stopped
        int i0 = end; double gap = 3.0 * Stopwatch.Frequency; var down = new HashSet<int>();
        for (int i = end; i >= 0; i--)
        {
            var c = capture[i];
            if (i < end) { if (down.Count == 0 && capture[i + 1].Qpc - c.Qpc > gap || c.Tick >= 0 != capture[end].Tick >= 0) break; }
            if (c.St == 0x80 || c.St == 0x90 && c.B == 0) down.Add(c.A); else if (c.St == 0x90) down.Remove(c.A);
            i0 = i;
        }
        var l = capture.GetRange(i0, end - i0 + 1); int first = l.FindIndex(c => c.St == 0x90 && c.B > 0); if (first < 0) return false;
        int at = SnapDown(Seq.Playing ? 0 : Seq.Position); long q0 = l[first].Qpc; double s0 = Map.Sec(at);
        int T(Played c) => c.Tick >= 0 ? (int)c.Tick : Math.Max(0, (int)Math.Round(Map.Tick(s0 + (c.Qpc - q0) / (double)Stopwatch.Frequency)));
        var on = new Dictionary<int, Played>(); Notes.Clear();
        foreach (var c in l.Skip(first))
            if (c.St == 0x90 && c.B > 0) on[c.A] = c;
            else if (c.St is 0x80 or 0x90) { if (on.Remove(c.A, out var o)) Notes.Add(AddNote(t, T(o), Math.Max(20, T(c) - T(o)), c.A, o.B)); }
            else if (!(c.St == 0xB0 && c.A >= 120)) { var k = ClipFor(t, T(c)); k.Evs.Add(new(T(c) - k.Start, c.St, c.A, c.B)); SortEvs(k); }
        if (Notes.Count == 0) return false;
        if (RecQuantize) foreach (var (c, n) in Selected().ToList()) n.Tick = SnapNear(Abs(c, n)) - c.Start;
        Settle(Notes.ToHashSet()); capture.Clear(); Commit(); return true;
    }
    public void Dispose() { Inputs.Dispose(); Seq.Dispose(); Hub.Dispose(); }
}
