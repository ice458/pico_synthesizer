using System.Diagnostics;
using PicoStudio;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

public class SmfTests
{
    static string Data => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../data"));
    public static TheoryData<string> Songs => new(Directory.GetFiles(Data, "*.mid").Select(f => Path.GetFileName(f)!));

    /// <summary>What the synth knows at every note: sound, controllers, RPNs, SysEx; plus the note offs</summary>
    static (List<string> on, List<string> off) Trace(byte[] file)
    {
        var (div, raw) = Smf.Read(file); var on = new List<string>(); var off = new List<string>();
        var cc = new SortedDictionary<int, int>[16]; var par = new SortedDictionary<int, int>[16]; var sel = new (bool n, int m, int l)[16]; var tone = new string[16]; var bank = new int[16, 2]; var bend = new int[16]; var press = new int[16];
        var gs = new SortedDictionary<int, int>(); var open = new int[16, 128]; // offs without a note (rain.mid has two) do nothing
        void Reset() { gs.Clear(); for (int c = 0; c < 16; c++) { cc[c] = []; par[c] = []; sel[c] = (false, 127, 127); tone[c] = "0/0/0"; bank[c, 0] = bank[c, 1] = 0; bend[c] = 8192; press[c] = 0; } }
        Reset();
        // controllers of a tick count for its notes, whatever the order inside the file
        foreach (var e in raw.OrderBy(e => e.Tick).ThenBy(e => (e.St & 0xF0) == 0x90 && e.St < 0xF0 && e.B > 0 ? 1 : 0))
        {
            long t = (e.Tick * 960 * 2 + div) / (div * 2); int c = e.St & 15;
            if (e.St == 0xFF) continue;
            if (e.St == 0xF0) { if (SysEx.IsReset(e.Data!) != null) Reset(); else if (SysEx.GsWrite(e.Data!) is (int a, int v)) { if ((a & 0xFFF0FF) == 0x401015 && v == (SysEx.ChannelOfPart(a >> 8 & 15) == 9 ? 1 : 0)) gs.Remove(a); else gs[a] = v; } else gs[e.Data!.Aggregate(17, (h, b) => h * 31 + b)] = 1; continue; }
            switch (e.St & 0xF0)
            {
                case 0x90 when e.B > 0:
                    open[c, e.A]++;
                    on.Add($"{t} c{c} k{e.A} v{e.B} {tone[c]} b{bend[c]} p{press[c]} " + string.Join(",", cc[c].Where(x => x.Value != (Track.Default(x.Key) is var d and >= 0 ? d : x.Key == 11 ? 127 : 0))) + " " + string.Join(",", par[c].Where(x => !(x.Key == 0 && x.Value == 2))) + " " + string.Join(",", gs)); break;
                case 0x80 or 0x90: if (open[c, e.A] > 0 && open[c, e.A]-- > 0) off.Add($"{t} c{c} k{e.A}"); break;
                case 0xC0: tone[c] = $"{bank[c, 0]}/{bank[c, 1]}/{e.A}"; break;
                case 0xD0: press[c] = e.A; break;
                case 0xE0: bend[c] = e.B << 7 | e.A; break;
                case 0xB0:
                    switch (e.A)
                    {
                        case 0: bank[c, 0] = e.B; break; case 32: bank[c, 1] = e.B; break;
                        case 98: sel[c] = (true, sel[c].m, e.B); break; case 99: sel[c] = (true, e.B, sel[c].l); break;
                        case 100: sel[c] = (false, sel[c].m, e.B); break; case 101: sel[c] = (false, e.B, sel[c].l); break;
                        case 6: if (sel[c].m != 127) par[c][(sel[c].n ? 1 << 14 : 0) | sel[c].m << 7 | sel[c].l] = e.B; break;
                        case 38: if (sel[c].m != 127 && e.B != 0) par[c][1 << 15 | sel[c].m << 7 | sel[c].l] = e.B; break;
                        case 121: foreach (int k in new[] { 1, 11, 64, 66, 67 }) cc[c].Remove(k); bend[c] = 8192; press[c] = 0; break;
                        default: cc[c][e.A] = e.B; break;
                    }
                    break;
            }
        }
        on.Sort(StringComparer.Ordinal); off.Sort(StringComparer.Ordinal); return (on, off);
    }

    [Theory, MemberData(nameof(Songs))]
    public void ImportAndExportKeepThePerformance(string name)
    {
        var a = File.ReadAllBytes(Path.Combine(Data, name)); var p = Smf.Import(a); var b = Smf.Export(p);
        var (on0, off0) = Trace(a); var (on1, off1) = Trace(b);
        Assert.True(on0.Count > 500);
        var bad = on0.Except(on1).Take(3).Concat(["---"]).Concat(on1.Except(on0).Take(3));
        Assert.True(on0.SequenceEqual(on1), $"{on0.Except(on1).Count()} of {on0.Count} differ\n" + string.Join("\n", bad));
        Assert.Equal(off0, off1);
        // tempo
        double End(byte[] f) { var q = Smf.Import(f); var m = new TimeMap(q); return m.Sec(q.Tracks.SelectMany(t => t.Clips.SelectMany(c => c.Notes.Select(n => c.Start + n.Tick))).Max()); }
        Assert.Equal(End(a), End(b), 3);
    }

    [Theory, MemberData(nameof(Songs))]
    public void SavedSongIsTheSame(string name)
    {
        var p = Smf.Import(File.ReadAllBytes(Path.Combine(Data, name))); string f = Path.GetTempFileName();
        try { p.Save(f); Assert.Equal(Smf.Export(p), Smf.Export(Project.Load(f))); } finally { File.Delete(f); }
    }

    [Fact]
    public void DamagedFilesAreRefusedOrReadWithoutHanging()
    {
        var a = File.ReadAllBytes(Path.Combine(Data, "demo.mid")); var r = new Random(1);
        Assert.Throws<InvalidDataException>(() => Smf.Import([1, 2, 3]));
        for (int i = 0; i < 60; i++)
        {
            var b = a[..r.Next(20, a.Length / 4)]; for (int k = 0; k < 20; k++) b[r.Next(14, b.Length)] = (byte)r.Next(256);
            try { Smf.Export(Smf.Import(b)); } catch (InvalidDataException) { }
        }
    }
}

public class TimeTests
{
    [Fact]
    public void BarsAndSeconds()
    {
        var p = new Project(); p.Tempos.Add(new() { Tick = 3840, Bpm = 60 }); p.Sigs.Add(new() { Tick = 7680, Num = 3, Den = 4 });
        var m = new TimeMap(p);
        Assert.Equal(2.0, m.Sec(3840), 9); Assert.Equal(3.0, m.Sec(4800), 9); Assert.Equal(4800, m.Tick(3.0), 6);
        Assert.Equal((2, 0, 0), m.Bar(7680)); Assert.Equal((3, 1, 5), m.Bar(7680 + 2880 + 965)); Assert.Equal(7680 + 2880, m.TickOfBar(3));
        Assert.Equal(7680, m.NextBar(7679)); Assert.Equal((7680, true), m.NextBeat(7000)); Assert.Equal((8640, false), m.NextBeat(7681));
    }
}

public class EditTests
{
    static Editor New() => new(a => a());
    const int Q = Project.Ppq;

    [Fact]
    public void WritingNotesMakesAndGrowsClips()
    {
        using var e = New(); var t = e.Sel!;
        e.AddNote(t, 0, Q, 60, 100); e.AddNote(t, Q * 4, Q, 62, 100);
        Assert.Single(t.Clips); Assert.Equal(Q * 8, t.Clips[0].Len);
        e.AddNote(t, Q * 20, Q, 64, 100); Assert.Equal(2, t.Clips.Count);
        e.AddNote(t, Q * 14, Q * 9, 65, 100); // starts in the gap and reaches into the next clip
        Assert.All(t.Clips, c => Assert.DoesNotContain(t.Clips, d => d != c && d.Start < c.End && c.Start < d.End));
    }
    [Fact]
    public void UndoRestoresEverythingStepByStep()
    {
        using var e = New(); var states = new List<byte[]>(); var r = new Random(3);
        for (int i = 0; i < 40; i++)
        {
            states.Add(Smf.Export(e.P));
            switch (r.Next(6))
            {
                case 0: e.AddTrack(false); break;
                case 1 when e.P.Tracks.Count > 1: e.Select(e.P.Tracks[r.Next(e.P.Tracks.Count)]); e.AddNote(e.Sel!, r.Next(60) * Q, Q, 50 + i, 90); break;
                case 2: e.Notes.UnionWith(e.Target().Select(x => x.n)); e.Transpose(1); break;
                case 3: e.P.Tempos[0].Bpm = 60 + i; break;
                case 4: e.SetCc(e.Sel!, 74, 30 + i); break;
                default: e.AddNote(e.Sel!, r.Next(60) * Q, Q / 2, 60 + r.Next(12), 80); break;
            }
            e.Commit();
        }
        var last = Smf.Export(e.P); int n = 0; states.Add(last);
        var distinct = new List<byte[]>(); foreach (var s in states) if (distinct.Count == 0 || !distinct[^1].SequenceEqual(s)) distinct.Add(s);
        for (int k = distinct.Count - 2; k >= 0; n++) { Assert.True(e.CanUndo); e.Undo(); if (Smf.Export(e.P).SequenceEqual(distinct[k])) k--; }
        while (e.CanRedo) e.Redo();
        Assert.Equal(last, Smf.Export(e.P));
    }
    [Fact]
    public void MovedNotesCutTheirNeighbours()
    {
        using var e = New(); var t = e.Sel!; e.AddNote(t, 0, Q * 2, 60, 100); var b = e.AddNote(t, Q * 2, Q, 62, 100);
        e.Notes.Add(b); b.Tick = Q; b.Key = 60; e.Settle(e.Notes); Assert.Equal(Q, t.Clips[0].Notes.First(n => n != b).Len);
        b.Tick = -50; e.Settle(e.Notes); Assert.Equal(0, b.Tick);
    }
    [Fact]
    public void ClipsAreCarvedSplitAndTrimmedWithoutMovingNotes()
    {
        using var e = New(); var t = e.Sel!; for (int i = 0; i < 16; i++) e.AddNote(t, i * Q, Q / 2, 60 + i, 100);
        List<int> At() => t.Clips.SelectMany(c => c.Notes.Where(c.Sounds).Select(n => c.Start + n.Tick)).Order().ToList();
        e.Carve(t, Q * 5, Q * 7); Assert.Equal(Enumerable.Range(0, 16).Where(i => i is < 5 or > 6).Select(i => i * Q), At());
        var c0 = t.Clips.MinBy(c => c.Start)!; Editor.TrimLeft(c0, Q * 2); Assert.Equal(12, At().Count); Editor.TrimLeft(c0, 0); Assert.Equal(14, At().Count);
        e.Clips.Add(c0); e.DuplicateClips(); Assert.Equal(c0.End, e.Clips.Single().Start);
    }
    [Fact]
    public void RecordingLandsWhereItWasPlayed()
    {
        using var e = New(); e.CountIn = false; e.P.Tracks[0].Clips.Clear(); e.Record();
        e.Input(0x90, 60, 90, 0, 1000); e.Input(0xE0, 0, 80, 0, 1100); e.Input(0x90, 60, 0, 0, 2000); e.Stop();
        var c = Assert.Single(e.Sel!.Clips); var n = Assert.Single(c.Notes); Assert.Equal((1000, 1000, 60, 90), (n.Tick + c.Start, n.Len, n.Key, n.Vel)); Assert.Contains(c.Evs, x => x.St == 0xE0);
        e.Undo(); Assert.Empty(e.Sel!.Clips);
    }
    [Fact]
    public void WhatWasPlayedBeforeCanBeCaptured()
    {
        using var e = New(); long f = Stopwatch.Frequency;
        void K(double s, int k, bool on) => e.Input(on ? 0x90 : 0x80, k, 80, (long)(s * f) + 1, -1);
        K(0, 40, true); K(.5, 40, false); K(10, 60, true); K(10.5, 60, false); K(10.5, 64, true); K(11, 64, false);
        Assert.True(e.Capture());
        Assert.Equal([(0, 60), (Q, 64)], e.Sel!.Clips.SelectMany(c => c.Notes.Select(n => (c.Start + n.Tick, n.Key))).OrderBy(x => x.Item1).Select(x => ((x.Item1 + 5) / 10 * 10, x.Key)));
        Assert.False(e.Capture());
    }
    [Fact]
    public void StepInputAdvances()
    {
        using var e = New(); e.Step = true; e.Grid = Q / 2;
        foreach (int k in new[] { 60, 62 }) { e.Input(0x90, k, 80, 1, -1); e.Input(0x90, k + 4, 80, 1, -1); e.Input(0x80, k, 0, 1, -1); e.Input(0x80, k + 4, 0, 1, -1); }
        Assert.Equal([(0, 60), (0, 64), (480, 62), (480, 66)], e.Sel!.Clips[0].Notes.OrderBy(n => n.Tick).ThenBy(n => n.Key).Select(n => (n.Tick, n.Key))); Assert.Equal(960, e.Seq.Position);
    }
    [Fact]
    public void PhraseIsRepeatedOnTheBar()
    {
        using var e = New(); var t = e.Sel!; foreach (int i in new[] { 0, 1, 2, 6 }) e.Notes.Add(e.AddNote(t, i * Q, Q, 60, 100));
        e.DuplicateNotes(); Assert.Equal([8, 9, 10, 14], e.Selected().Select(x => (x.c.Start + x.n.Tick) / Q).Order());
    }
}

public class ExpressionTests
{
    const int Q = Project.Ppq;
    static Track T(params Note[] n) => new() { Clips = [new() { Len = Q * 16, Notes = [.. n] }] };
    static List<Ev> Of(Track t, int st, int cc = -1) => Sequence.Flatten(t).Where(e => e.St == st && (cc < 0 || e.A == cc)).ToList();

    [Fact]
    public void NoNuanceAddsNothing() => Assert.Equal(2, Sequence.Flatten(T(new Note(0, Q, 60, 100))).Count);
    [Fact]
    public void VibratoRisesAndEnds()
    {
        var l = Of(T(new Note(0, Q * 4, 60, 100) { X = new() { Vib = 60 } }), 0xB0, 1);
        Assert.Equal(76, l.Max(e => e.B)); Assert.Equal(0, l[^1].B); Assert.Equal(Q * 4, l[^1].Tick); Assert.True(l.First(e => e.B > 5).Tick > Q / 4);
    }
    [Fact]
    public void ScoopStartsBelowAndArrives()
    {
        var l = Of(T(new Note(Q, Q, 60, 100) { X = new() { In = 50 } }), 0xE0);
        Assert.Equal(Q, l[0].Tick); Assert.Equal(-4096, l[0].Bend); Assert.Equal(0, l[^1].Bend); Assert.True(l[^1].Tick < Q * 1.5);
        var all = Sequence.Flatten(T(new Note(Q, Q, 60, 100) { X = new() { In = 50 } })); Assert.True(all.FindIndex(e => e.St == 0xE0) < all.FindIndex(e => e.St == 0x90));
    }
    [Fact]
    public void GeneratedAndDrawnCurvesJoin()
    {
        var t = T(new Note(0, Q * 2, 60, 100) { X = new() { Dyn = -100 } }); t.Clips[0].Evs.Add(new(0, 0xB0, 11, 100)); t.Clips[0].Evs.Add(new(Q * 6, 0xB0, 11, 50));
        var l = Of(t, 0xB0, 11); Assert.Equal(100, l[0].B); Assert.InRange(l.Where(e => e.Tick <= Q * 2).Min(e => e.B), 24, 27); Assert.Equal(50, l[^1].B); Assert.Contains(l, e => e.Tick > Q * 2 && e.Tick < Q * 6 && e.B == 100);
    }
    [Fact]
    public void FallIsUndoneBeforeTheNextNote()
    {
        var l = Sequence.Flatten(T(new Note(0, Q, 60, 100) { X = new() { Fall = 100 } }, new Note(Q, Q, 62, 100)));
        int bend = 0, at = 1; foreach (var e in l) { if (e.St == 0xE0) bend = e.Bend; if (e.St == 0x90 && e.A == 62) at = bend; }
        Assert.Equal(0, at);
    }
    [Fact]
    public void GlideStartsFromTheNoteBefore() => Assert.Contains(Of(T(new Note(0, Q, 60, 100), new Note(Q, Q, 67, 100) { X = new() { Glide = 50 } }), 0xB0, 84), e => e.Tick == Q && e.B == 60);
    [Fact]
    public void AutomaticExpressionIsRepeatableAndLeavesNoStuckNotes()
    {
        var t = T(Enumerable.Range(0, 12).Select(i => new Note(i * Q, i % 3 == 0 ? Q : Q / 3, 60 + i, 90)).ToArray()); t.Auto = 80; t.Human = 100;
        var a = Sequence.Flatten(t); Assert.Equal(a.Select(e => (e.Tick, e.St, e.A, e.B)), Sequence.Flatten(t).Select(e => (e.Tick, e.St, e.A, e.B)));
        Assert.Equal(12, a.Count(e => e.St == 0x90)); Assert.Equal(12, a.Count(e => e.St == 0x80)); Assert.Contains(a, e => e.St == 0xB0 && e.A == 1);
    }
}

public class SoundTests
{
    [Fact]
    public void EngineListsItsSounds() { Assert.Equal(316, Tones.All.Count); Assert.DoesNotContain(Tones.All, t => t.Name.Contains('[')); Assert.True(Tones.Own(25, 36)); }

    [Fact]
    public void ChaseBringsBackTheState()
    {
        var p = new Project(); var t = p.AddTrack(false); t.Clips.Add(new() { Len = 9600, Notes = [new(0, 100, 60, 1), new(5000, 100, 61, 1)], Evs = [new(0, 0xB0, 11, 10), new(100, 0xC0, 5, 0), new(200, 0xB0, 11, 90), new(6000, 0xB0, 11, 5)] });
        var c = Sequence.Compile(p).Chase(5000); Assert.Equal([(0xC0, 5), (0xB0, 11)], c.Select(e => (e.St & 0xF0, (int)e.A))); Assert.Equal(90, c[1].B);
    }

    [Fact]
    public void PlaybackSoundsAndStops()
    {
        using var e = new Editor(a => a()); var t = e.Sel!; for (int i = 0; i < 8; i++) e.AddNote(t, i * 480, 400, 60 + i, 100); e.Commit();
        e.Play(); int max = 0; var w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < 700) { max = Math.Max(max, e.Hub.Builtin.State.Voices); Thread.Sleep(5); }
        Assert.InRange(e.Seq.Position, 1050, 1500); // 0.7 s at 120 bpm = 1344 less the start delay
        Assert.True(max > 0); e.Stop(); Thread.Sleep(1500); Assert.Equal(0, e.Hub.Builtin.State.Voices);
    }

    [Fact]
    public void LoopRepeats()
    {
        using var e = new Editor(a => a()); e.AddNote(e.Sel!, 0, 200, 60, 100); e.P.Loop = true; e.P.LoopEnd = 480; e.Commit(); // 0.25 s
        e.Play(); Thread.Sleep(1150); Assert.InRange(e.Seq.LoopCount, 3, 5); Assert.InRange(e.Seq.Position, 0, 480); e.Stop();
    }

    [Fact]
    public void WavExportHasTheRightLengthAndLevel()
    {
        var p = Smf.Import(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "../../../../../../data/rain.mid"))); string f = Path.GetTempFileName();
        try
        {
            WavExport.Write(p, f); var b = File.ReadAllBytes(f); double sec = (b.Length - 44) / 6.0 / 48000, end = new TimeMap(p).Sec(p.End); Assert.InRange(sec, end - 4, end + 12);
            double s = 0; int n = 0; for (int i = 44; i + 2 < b.Length; i += 3) { int v = (b[i] | b[i + 1] << 8 | (sbyte)b[i + 2] << 16); s += (v / 8388608.0) * (v / 8388608.0); n++; }
            Assert.InRange(Math.Sqrt(s / n), 0.02, 0.4);
        }
        finally { File.Delete(f); }
    }

    [Fact]
    public void ResamplerKeepsATone()
    {
        double ph = 0; var r = new Resampler(47883, 48000, b => { for (int i = 0; i < b.Length; i += 2) { b[i] = b[i + 1] = (float)Math.Sin(ph); ph += 2 * Math.PI * 5000 / 47883; } });
        var o = new float[96400]; r.Read(o); double re = 0, im = 0, e = 0; int k0 = 100; for (int i = k0; i < 48100; i++) { double x = o[i * 2]; re += x * Math.Cos(2 * Math.PI * 5000 * i / 48000.0); im += x * Math.Sin(2 * Math.PI * 5000 * i / 48000.0); e += x * x; }
        double n = 48000, sig = 2 * (re * re + im * im) / n; Assert.True((e - sig) / e < 1e-6, $"noise {10 * Math.Log10((e - sig) / e):0.0} dB"); Assert.InRange(e / n, 0.49, 0.51);
    }
}

public class SampleTests
{
    [Fact]
    public void The_sample_song_opens_and_exports_with_its_nuances()
    {
        string dir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../samples"));
        foreach (var f in Directory.GetFiles(dir, "*.pstudio"))
        {
            var p = Project.Load(f); Assert.Contains(p.Tracks, t => t.Auto > 0); Assert.Contains(p.Tracks, t => t.Clips.Exists(c => c.Notes.Exists(n => n.X.Any)));
            var q = Smf.Import(Smf.Export(p)); Assert.Equal(p.Tracks.Count, q.Tracks.Count);
            Assert.Equal(p.Tracks.Sum(t => t.Clips.Sum(c => c.Notes.Count(c.Sounds))), q.Tracks.Sum(t => t.Clips.Sum(c => c.Notes.Count(c.Sounds))));
            Assert.Contains(q.Tracks, t => t.Clips.Exists(c => c.Evs.Exists(e => e.St == 0xE0)) && t.Clips.Exists(c => c.Evs.Exists(e => e.St == 0xB0 && e.A == 1)));
        }
    }
}

public class PatternTests
{
    static Editor Make() => new(a => a());
    [Fact]
    public void Every_pattern_fills_its_bars_with_valid_notes()
    {
        using var e = Make(); var chords = Patterns.Progression(e.P, e.Map, 0, 0); int bar = Project.Ppq * 4;
        foreach (var p in Patterns.All)
        {
            if (p.Drum) foreach (var line in p.Text.Split('\n')) foreach (var s in line[3..].Split('|')) Assert.True(s.Length == p.Steps * p.Beats / 4 && s.All(c => "Xxosg.".Contains(c)), $"{p.Name}: {line}");
            else Assert.True(p.Text.Split(' ').Length == p.Steps, p.Name);
            var l = p.Drum ? Patterns.Drums(p, e.Map, bar, bar * 5) : Patterns.Tonal(p, e.Map, bar, bar * 5, chords);
            for (int b = 1; b < 5; b++) Assert.Contains(l, n => n.Tick / bar == b);
            Assert.All(l, n => Assert.True(n.Tick >= bar && n.Tick < bar * 5 && n.Len > 0 && n.Key is >= 24 and <= 96 && n.Vel is > 0 and < 128, p.Name));
            Assert.Equal(l.Count, l.DistinctBy(n => (n.Tick, n.Key)).Count());
            Assert.Equal(l.Count, l.Count(n => p.Drum || n.End <= (n.Tick / bar + 1) * bar));
        }
        Assert.Equal(Patterns.All.Length, Patterns.All.DistinctBy(p => (p.Group, p.Name)).Count());
    }
    [Fact]
    public void Hears_the_chords_of_the_sample_song()
    {
        var p = Project.Load(Directory.GetFiles(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../samples")), "*.pstudio")[0]); var map = new TimeMap(p);
        int[] roots = [7, 9, 6, 11, 7, 9, 6, 11, 4, 9, 2, 2, 7, 7, 6, 11, 4, 9, 2, 2, 7, 9, 6, 11, 4, 9, 7, 2]; int bar = Project.Ppq * 4;
        var f = Patterns.FromSong(p, map, p.Tracks.First(t => t.Drum > 0), 0, 28 * bar)!; var got = Enumerable.Range(0, 28).Select(b => f(b * bar)).ToArray();
        int ok = Enumerable.Range(0, 28).Count(b => got[b].Root == roots[b]); Assert.True(ok >= 26, $"{ok}: " + string.Join(" ", got.Select(h => h.Name)));
    }
    [Fact]
    public void Trying_and_leaving_changes_nothing_and_keeping_is_one_step()
    {
        using var e = Make(); var t = e.P.Tracks[0]; e.AddNote(t, 0, 480, 60, 100); e.AddNote(t, 40000, 480, 61, 100); e.Commit(); string Now() => Convert.ToHexString(Project.TrackBytes(e.P.Tracks[0])); string a = Now(); bool loop = e.P.Loop;
        var x = new PatternTry(e); foreach (var p in Patterns.All.Where(p => !p.Drum)) x.Use(p, false); x.Finish(false); Assert.Equal(a, Now()); Assert.Equal(loop, e.P.Loop);
        x = new PatternTry(e); x.Use(Patterns.All.First(p => p.Group == "アルペジオ"), false); x.Use(Patterns.All.First(p => p.Group == "ベース"), false); x.Finish(true); Assert.NotEqual(a, Now()); Assert.Contains(e.Sel!.Clips, c => c.Notes.Exists(n => c.Start + n.Tick == 40000)); e.Undo(); Assert.Equal(a, Now());
    }
    [Fact]
    public void Arpeggio_uses_the_selected_chord()
    {
        using var e = Make(); var t = e.P.Tracks[0]; foreach (int k in new[] { 50, 57, 65 }) e.Notes.Add(e.AddNote(t, 0, 3840, k, 100)); foreach (int k in new[] { 48, 55, 64 }) e.Notes.Add(e.AddNote(t, 3840, 3840, k, 100)); e.Commit();
        var x = new PatternTry(e); Assert.Equal(2, x.Bars); Assert.True(x.HasSelection); x.Use(Patterns.All.First(p => p.Name == "上り"), false); x.Finish(true);
        var l = e.Sel!.Clips.SelectMany(c => c.Notes.Select(n => (t: c.Start + n.Tick, n.Key))).OrderBy(n => n.t).ToList(); Assert.Equal(32, l.Count); Assert.Equal([50, 57, 65, 62], l.Take(4).Select(n => n.Key)); Assert.Equal([48, 55, 64, 60], l.Skip(16).Take(4).Select(n => n.Key));
    }
    [Fact]
    public void Every_pattern_is_heard_without_clipping()
    {
        string f = Path.GetTempFileName();
        try
        {
            foreach (var p in Patterns.All)
            {
                using var e = Make(); e.Select(e.P.Tracks.First(t => t.Drum > 0 == p.Drum)); var x = new PatternTry(e) { Bars = 1 }; x.Use(p, false); x.Finish(true); WavExport.Write(e.P, f, 24000);
                var b = File.ReadAllBytes(f); int peak = 0; for (int i = 80; i + 2 < b.Length; i += 3) peak = Math.Max(peak, Math.Abs((b[i] << 8 | b[i + 1] << 16 | b[i + 2] << 24) >> 8));
                Assert.True(peak is > 400_000 and < 8_380_000, $"{p.Name}: {peak / 8388608.0:f3}");
            }
        }
        finally { File.Delete(f); }
    }
}

public class BarsTests
{
    const int Bar = Project.Ppq * 4;
    static readonly string Sample = Directory.GetFiles(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../samples")), "*.pstudio")[0];
    static string Json(Editor e) => Convert.ToHexString(e.P.HeadBytes()) + string.Join("|", e.P.Tracks.Select(t => Convert.ToHexString(Project.TrackBytes(t))));
    /// <summary>What sounds: each note with the time, tempo and controllers it starts with, before nuances are worked out</summary>
    static List<string> Music(Editor e, int from, int to, int shift)
    {
        var r = new List<string>();
        foreach (var t in e.P.Tracks)
        {
            var ev = t.Clips.SelectMany(c => c.Evs.Where(x => x.Tick >= 0 && x.Tick < c.Len).Select(x => (t: c.Start + x.Tick, x))).OrderBy(x => x.t).ToList();
            string State(int at) { var s = new SortedDictionary<int, int>(); foreach (var (k, x) in ev) if (k <= at) s[(x.St & 0xF0) is 0xB0 or 0xA0 ? x.St << 8 | x.A : x.St << 8] = x.A << 8 | x.B; return string.Join(",", s.Where(x => x.Value != Rest(t, x.Key)).Select(x => $"{x.Key:x}={x.Value:x}")); }
            foreach (var n in t.Clips.SelectMany(c => c.Notes.Where(c.Sounds).Select(n => (k: c.Start + n.Tick, l: Math.Min(n.Len, c.Len - n.Tick), n))).Where(n => n.k >= from && n.k < to))
                r.Add($"{t.Id} {n.k - shift} {n.l} {n.n.Key} {n.n.Vel} {n.n.X.Vib} {e.Map.Bpm(n.k)} {e.Map.Signature(n.k)} {e.Map.Bar(n.k).beat} {State(n.k)}");
        }
        r.Sort(StringComparer.Ordinal); return r;
    }
    static int Rest(Track t, int key) => (key >> 8 & 0xF0) switch { 0xE0 => 64, 0xD0 => 0, 0xC0 => t.Prog << 8, _ => (key & 127) << 8 | Editor.LaneRest(t, key & 127) };
    static Editor Song()
    {
        var e = new Editor(a => a()); e.Open(Sample); var t = e.P.Tracks[0];
        for (int b = 1; b < 24; b += 3) { e.DrawLane(t, 1, b * Bar + 500, 10 + b, b * Bar + 3000, 90 - b); e.DrawLane(t, 200, b * Bar + 900, 8192 + b * 50, b * Bar + 1900, 3000 + b * 80); }
        e.P.Tempos.Add(new() { Tick = 6 * Bar, Bpm = 140 }); e.P.Tempos.Add(new() { Tick = 9 * Bar + 960, Bpm = 90 }); e.P.Tempos.Sort((a, b) => a.Tick - b.Tick); e.P.Markers.Add(new() { Tick = 8 * Bar, Text = "x" }); e.Commit(); return e;
    }
    [Theory, InlineData(0, 4), InlineData(5, 9), InlineData(8, 10), InlineData(9, 10), InlineData(12, 20)]
    public void Repeating_sounds_the_same_twice_and_removing_it_gives_the_song_back(int a, int b)
    {
        using var e = Song(); int A = a * Bar, B = b * Bar, d = B - A; string json = Json(e); var part = Music(e, A, B, 0); var rest = Music(e, B, int.MaxValue, 0); var before = Music(e, 0, A, 0); Assert.NotEmpty(part);
        e.RepeatBars(A, B); Assert.Equal(before, Music(e, 0, A, 0)); Assert.Equal(part, Music(e, A, B, 0)); Assert.Equal(part, Music(e, B, B + d, d)); Assert.Equal(rest, Music(e, B + d, int.MaxValue, d));
        foreach (var t in e.P.Tracks) { var l = t.Clips.OrderBy(c => c.Start).ToList(); for (int i = 1; i < l.Count; i++) Assert.True(l[i].Start >= l[i - 1].End); }
        e.DeleteBars(B, B + d); Assert.Equal(before, Music(e, 0, A, 0)); Assert.Equal(part, Music(e, A, B, 0)); Assert.Equal(rest, Music(e, B, int.MaxValue, 0));
        e.Undo(); e.Undo(); Assert.Equal(json, Json(e));
    }
    [Theory, InlineData(0, 3), InlineData(7, 11), InlineData(20, 40)]
    public void Deleting_keeps_the_rest_as_it_was(int a, int b)
    {
        using var e = Song(); string json = Json(e); int A = a * Bar, B = b * Bar; var x = Music(e, 0, A, 0); var y = Music(e, B, int.MaxValue, B - A); e.DeleteBars(A, B);
        Assert.Equal(x, Music(e, 0, A, 0)); Assert.Equal(y, Music(e, A, int.MaxValue, 0)); Assert.Contains(e.P.Tempos, t => t.Tick == 0); Assert.Contains(e.P.Sigs, t => t.Tick == 0); e.Undo(); Assert.Equal(json, Json(e));
    }
    [Theory, InlineData(0), InlineData(6), InlineData(9)]
    public void Inserting_moves_everything_behind(int a)
    {
        using var e = Song(); string json = Json(e); int A = a * Bar; var x = Music(e, 0, A, 0); var y = Music(e, A, int.MaxValue, 0); e.InsertBars(A, 4);
        Assert.Equal(x, Music(e, 0, A, 0)); Assert.Empty(Music(e, A, A + 4 * Bar, 0)); Assert.Equal(y, Music(e, A + 4 * Bar, int.MaxValue, 4 * Bar)); Assert.Equal(e.P.Markers.First(m => m.Text == "x").Tick, a <= 8 ? 12 * Bar : 8 * Bar); e.Undo(); Assert.Equal(json, Json(e));
    }
    [Fact]
    public void Signatures_move_too_and_an_early_note_goes_with_its_bar()
    {
        using var e = new Editor(a => a()); var t = e.Sel!; e.P.Sigs.Add(new() { Tick = 2 * Bar, Num = 3, Den = 4 }); e.Commit(); int three = Project.Ppq * 3;
        e.AddNote(t, 0, 7680 + 5000, 60, 100); e.AddNote(t, Bar - 20, 900, 64, 100); e.Commit(); e.InsertBars(Bar, 1); Assert.Equal((3, 4), e.Map.Signature(3 * Bar)); Assert.Equal((4, 4), e.Map.Signature(3 * Bar - 1));
        Assert.Contains(t.Clips, c => c.Start == 2 * Bar && c.Notes.Exists(n => n.Key == 64 && n.Tick == 0 && n.Len == 880)); e.RepeatBars(3 * Bar, 3 * Bar + three); Assert.Equal(3 * Bar + three * 2, e.Map.BarStart(3 * Bar + three * 2 + 5));
        e.DeleteBars(0, 3 * Bar); Assert.Equal((3, 4), e.Map.Signature(0)); Assert.Equal(three, e.Map.NextBar(0));
    }
}

public class MyPatternTests
{
    const int Bar = Project.Ppq * 4;
    static MyPattern Make(int[] keys, string name = "a")
    {
        using var e = new Editor(a => a()); foreach (var (k, i) in keys.Select((k, i) => (k, i))) e.AddNote(e.Sel!, i * 480, 480, k, 90 + i, new() { Vib = i }); e.Commit(); var m = MyPattern.From(e.P, e.Map, e.Sel!, e.Sel!.Clips.SelectMany(c => c.Notes))!; m.Name = name; return m;
    }
    [Fact]
    public void A_phrase_follows_other_chords()
    {
        var m = Make([48, 52, 55, 60, 62, 55, 52, 55]); Assert.Equal(1, m.Bars); Assert.Equal(0, m.Chords[0].Root); using var e = new Editor(a => a());
        int[] On(Harmony h) => m.Play(e.P, e.Map, 0, Bar, _ => h).Select(n => n.Key).ToArray();
        Assert.Equal([48, 52, 55, 60, 62, 55, 52, 55], On(new(0, ""))); Assert.Equal([45, 48, 52, 57, 59, 52, 48, 52], On(new(9, "m"))); Assert.Equal([53, 57, 60, 65, 67, 60, 57, 60], On(new(5, "")));
        var l = m.Play(e.P, e.Map, Bar, Bar * 4, t => t < Bar * 2 ? new(0, "") : new(5, "")); Assert.Equal(24, l.Count); Assert.Equal(48, l[0].Key); Assert.Equal(53, l[8].Key); Assert.Equal(Bar * 2, l[8].Tick); Assert.Equal(3, l[11].X.Vib);
    }
    [Fact]
    public void Every_part_of_the_sample_song_comes_back_as_it_was_in_its_place()
    {
        var p = Project.Load(Directory.GetFiles(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../samples")), "*.pstudio")[0]); var map = new TimeMap(p);
        foreach (var t in p.Tracks) foreach (var c in t.Clips.Where(c => c.Start % Bar == 0 && c.Notes.Exists(c.Sounds)))
        {
            var l = c.Notes.Where(c.Sounds).Select(n => { var x = n.Copy(); x.Tick += c.Start; return x; }).ToList(); var m = MyPattern.From(p, map, t, l)!; int a = map.BarStart(l.Min(n => n.Tick)), end = a + m.Bars * Bar;
            var r = m.Play(p, map, a, end, t.Drum > 0 ? null : Patterns.FromSong(p, map, t, a, end)); Assert.Equal(l.Select(n => (n.Tick, n.Key, n.Vel)).Order(), r.Select(n => (n.Tick, n.Key, n.Vel)).Order());
        }
    }
    [Fact]
    public void Kept_in_a_file_and_used_like_the_others()
    {
        string old = MyPatterns.File, f = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json"); MyPatterns.File = f;
        try
        {
            MyPatterns.Load(); Assert.Empty(MyPatterns.All); MyPatterns.Add(Make([60, 64, 67], "うた")); MyPatterns.Add(Make([60, 64, 67], "うた")); MyPatterns.Load(); Assert.Equal(["うた", "うた 2"], MyPatterns.All.Select(m => m.Name)); Assert.Equal(2, MyPatterns.All[0].Notes[2].X.Vib);
            using var e = new Editor(a => a()); e.Commit(); var x = new PatternTry(e) { Source = 2, Bars = 2 }; x.Use(MyPatterns.All[0].Row, false); x.Finish(true); Assert.Equal(6, e.Sel!.Clips.Sum(c => c.Notes.Count)); e.Undo(); Assert.Equal(0, e.Sel!.Clips.Sum(c => c.Notes.Count));
            MyPatterns.Remove(MyPatterns.All[0]); MyPatterns.Load(); Assert.Equal("うた 2", Assert.Single(MyPatterns.All).Name);
            File.WriteAllText(f, "{broken"); Assert.ThrowsAny<Exception>(() => MyPatterns.Add(Make([60]))); Assert.Equal("{broken", File.ReadAllText(f));
        }
        finally { MyPatterns.File = old; File.Delete(f); }
    }
}

public class StemTests
{
    static float[] Read(string f) { var b = File.ReadAllBytes(f); Assert.Equal(b.Length - 44, BitConverter.ToInt32(b, 40)); var r = new float[(b.Length - 44) / 3]; for (int i = 0; i < r.Length; i++) r[i] = ((b[44 + i * 3] << 8 | b[45 + i * 3] << 16 | b[46 + i * 3] << 24) >> 8) / 8388608f; return r; }
    [Fact]
    public void Tracks_add_up_to_the_song()
    {
        string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            var p = Project.Load(Directory.GetFiles(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../samples")), "*.pstudio")[0]); int end = 8 * Project.Ppq * 4; foreach (var t in p.Tracks) { t.Clips.RemoveAll(c => c.Start >= end); foreach (var c in t.Clips) c.Len = Math.Min(c.Len, end - c.Start); }
            p.Fx.Volume = 50; p.Tracks[0].Name = "a/b:c"; p.Tracks[^1].Mute = true; // quiet enough for the limiter to rest
            var l = WavExport.WriteTracks(p, Path.Combine(dir, "t"), 32000); Assert.Equal(p.Tracks.Count(t => !t.Mute && t.Clips.Exists(c => c.Notes.Exists(c.Sounds))), l.Count); Assert.Equal("01 a_b_c.wav", l[0]);
            WavExport.Write(p, Path.Combine(dir, "all.wav"), 32000); var all = Read(Path.Combine(dir, "all.wav")); var parts = l.Select(f => Read(Path.Combine(dir, "t", f))).ToList(); Assert.Single(parts.Select(x => x.Length).Distinct());
            double e = 0, d = 0; for (int i = 0; i < Math.Min(all.Length, parts[0].Length); i++) { double s = parts.Sum(x => x[i]) - all[i]; d += s * s; e += all[i] * all[i]; }
            double db = 10 * Math.Log10(d / e); Assert.True(db < -40, $"difference {db:f1} dB");
        }
        finally { Directory.Delete(dir, true); }
    }
}
