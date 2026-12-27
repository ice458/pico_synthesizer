using System.Text;

namespace PicoStudio;

/// <summary>Standard MIDI Files: raw reading, import into a project, export.</summary>
public static class Smf
{
    public readonly record struct Raw(long Tick, int Track, int Port, byte St, byte A, byte B, byte[]? Data); // St FF: meta, A = type

    static Smf() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static (int div, List<Raw> ev) Read(byte[] d)
    {
        if (d.Length > 20 && d[0] == 'R' && d[1] == 'I' && d[2] == 'F' && d[3] == 'F') d = d[20..]; // RMID
        if (d.Length < 14 || Encoding.ASCII.GetString(d, 0, 4) != "MThd") throw new InvalidDataException("MIDI ファイルではありません。");
        int p = 0;
        int Be(int n) { int v = 0; while (n-- > 0) v = v << 8 | (p < d.Length ? d[p++] : 0); return v; }
        p = 4; int hl = Be(4), fmt = Be(2); Be(2); int div = Be(2);
        if (fmt == 2) throw new InvalidDataException("形式 2 の MIDI ファイルには対応していません。");
        double scale = 1;
        if ((div & 0x8000) != 0) { int fps = 256 - (div >> 8), res = div & 255; div = Math.Max(1, fps * res / 2); scale = 1; } // SMPTE time as ticks at 120 bpm
        if (div == 0) div = 96;
        p = 8 + hl;
        var l = new List<Raw>();
        for (int trk = 0; p + 8 <= d.Length;)
        {
            string id = Encoding.ASCII.GetString(d, p, 4); p += 4; int n = Be(4), end = (int)Math.Min(d.Length, (long)p + (uint)n);
            if (id == "MTrk")
            {
                long t = 0; int run = 0, port = 0; var sx = new List<byte>();
                int Vlq() { int v = 0; while (p < end) { int b = d[p++]; v = v << 7 | b & 127; if (b < 128) break; } return v; }
                while (p < end)
                {
                    t += Vlq(); if (p >= end) break;
                    int s = d[p];
                    if (s >= 0x80) p++; else s = run;
                    if (s < 0x80) break; // damaged
                    if (s == 0xFF || s == 0xF0 || s == 0xF7)
                    {
                        int type = s == 0xFF && p < end ? d[p++] : 0, m = Math.Min(Vlq(), end - p);
                        var b = d.AsSpan(p, m).ToArray(); p += m;
                        if (s == 0xFF) { if (type == 0x2F) break; if (type == 0x21 && m > 0) port = b[0]; l.Add(new(t, trk, port, 0xFF, (byte)type, 0, b)); }
                        else
                        {
                            if (s == 0xF0) { sx.Clear(); sx.Add(0xF0); } else if (sx.Count == 0) continue; // F7 escapes other than continued SysEx are dropped
                            sx.AddRange(b);
                            if (sx[^1] == 0xF7) { l.Add(new((long)(t * scale), trk, port, 0xF0, 0, 0, sx.ToArray())); sx.Clear(); }
                        }
                        continue;
                    }
                    if (s >= 0xF0) continue;
                    run = s;
                    byte a = p < end ? d[p++] : (byte)0, c = (s & 0xE0) != 0xC0 && p < end ? d[p++] : (byte)0;
                    l.Add(new(t, trk, port, (byte)s, (byte)(a & 127), (byte)(c & 127), null));
                }
                trk++;
            }
            p = end;
        }
        return (div, l.Select((e, i) => (e, i)).OrderBy(x => x.e.Tick).ThenBy(x => x.i).Select(x => x.e).ToList());
    }

    static string Text(byte[] b)
    {
        try { return new UTF8Encoding(false, true).GetString(b).Trim('\0', ' '); }
        catch (DecoderFallbackException) { return Encoding.GetEncoding(932).GetString(b).Trim('\0', ' '); }
    }

    public static Project Import(byte[] file, string title = "")
    {
        var (div, raw) = Read(file);
        int T(long t) => (int)Math.Min(int.MaxValue / 4, (t * Project.Ppq * 2 + div) / (div * 2L));
        var p = new Project { Title = title };
        p.Tempos.Clear(); p.Sigs.Clear();
        var chans = raw.Where(e => e.St < 0xF0).GroupBy(e => (e.Port, ch: e.St & 15)).OrderBy(g => g.Key).ToList();
        long firstNote = raw.Where(e => (e.St & 0xF0) == 0x90 && e.B > 0).Select(e => e.Tick).DefaultIfEmpty(long.MaxValue).Min();
        var names = raw.Where(e => e.St == 0xFF && e.A == 3).GroupBy(e => e.Track).ToDictionary(g => g.Key, g => Text(g.First().Data!));
        var drumMap = new Dictionary<int, int>();
        foreach (var e in raw)
        {
            int t = T(e.Tick);
            if (e.St == 0xFF)
            {
                var b = e.Data!;
                if (e.A == 0x51 && b.Length >= 3)
                {
                    int us = b[0] << 16 | b[1] << 8 | b[2];
                    if (us > 0) { p.Tempos.RemoveAll(x => x.Tick == t); p.Tempos.Add(new() { Tick = t, Bpm = 60e6 / us }); }
                }
                else if (e.A == 0x58 && b.Length >= 2 && b[0] > 0 && b[1] < 6) { p.Sigs.RemoveAll(x => x.Tick == t); p.Sigs.Add(new() { Tick = t, Num = b[0], Den = 1 << b[1] }); }
                else if (e.A is 6 && b.Length > 0) p.Markers.Add(new() { Tick = t, Text = Text(b) });
                else if (e.A == 0x59 && b.Length >= 2 && e.Tick <= firstNote) { p.Scale = b[1] == 1 ? 2 : 1; p.ScaleRoot = ((sbyte)b[0] * 7 + (b[1] == 1 ? 9 : 0) + 1200) % 12; }
            }
            else if (e.St == 0xF0)
            {
                if (e.Tick <= firstNote)
                {
                    if (SysEx.IsReset(e.Data!) is ResetMode m) { p.Reset = m; p.Fx = new(); p.Sys.Clear(); drumMap.Clear(); continue; }
                    if (SysEx.GsWrite(e.Data!) is (int adr, int v))
                    {
                        if (p.Fx.Take(adr, v)) continue;
                        if ((adr & 0xFFF0FF) == 0x401015 && v < 3)
                        {
                            int ch = SysEx.ChannelOfPart(adr >> 8 & 15);
                            if (chans.Any(c => c.Key.ch == ch)) { drumMap[ch] = v; continue; }
                        }
                    }
                }
                p.Sys.Add(new(t, 0xF0, 0, 0, e.Data));
            }
        }
        if (p.Tempos.Count == 0 || p.Tempos[0].Tick > 0) p.Tempos.Insert(0, new() { Bpm = 120 });
        if (p.Sigs.Count == 0 || p.Sigs[0].Tick > 0) p.Sigs.Insert(0, new());
        var map = new TimeMap(p);
        if (names.TryGetValue(0, out var n0) && n0 != "" && !chans.Any(c => c.First().Track == 0 && chans.Count(d => d.First().Track == 0) == 1)) p.Title = n0;

        foreach (var g in chans)
        {
            var k = new Track { Id = p.NextId++, Channel = g.Key.ch, Color = g.Key.ch, Drum = drumMap.TryGetValue(g.Key.ch, out int dm) ? dm : g.Key.ch == 9 ? 1 : 0 };
            var notes = new List<Note>(); var evs = new List<Ev>(); var on = new Queue<Note>?[128];
            var pre = new List<Raw>(); bool sounded = false;
            foreach (var e in g)
            {
                int st = e.St & 0xF0, t = T(e.Tick);
                if (st == 0x90 && e.B > 0)
                {
                    if (!sounded) { sounded = true; evs.InsertRange(0, TakeSettings(k, pre, T)); }
                    var n = new Note(t, -1, e.A, e.B); notes.Add(n); (on[e.A] ??= new()).Enqueue(n);
                }
                else if (st is 0x80 or 0x90) { if (on[e.A] is { Count: > 0 } q) { var n = q.Dequeue(); n.Len = Math.Max(1, t - n.Tick); } }
                else if (!sounded) pre.Add(e);
                else evs.Add(new(t, st, e.A, e.B));
            }
            if (!sounded) { if (chans.Count > 1 && pre.All(e => (e.St & 0xF0) is 0xB0 or 0xC0 or 0xE0)) { p.NextId--; continue; } evs.InsertRange(0, TakeSettings(k, pre, T)); }
            int last = notes.Concat([new Note(0, 0, 0, 0)]).Max(n => n.Tick + Math.Max(0, n.Len));
            foreach (var n in notes) if (n.Len < 0) n.Len = Math.Max(Project.Ppq / 4, last - n.Tick);
            k.Name = names.TryGetValue(g.First(e => true).Track, out var nm) && chans.Count(c => c.First().Track == g.First().Track) == 1 ? nm : "";
            k.Clips = MakeClips(notes, evs, map);
            p.Tracks.Add(k);
        }
        p.LoopEnd = map.TickOfBar(4);
        return p;
    }

    /// <summary>What a file sets before the first note becomes the track's own settings; the rest stays as events.</summary>
    static List<Ev> TakeSettings(Track k, List<Raw> pre, Func<long, int> T)
    {
        var rest = new List<Ev>(); int msb = 127, lsb = 127, bend = 2; bool simple = true;
        foreach (var e in pre) if ((e.St & 0xF0) == 0xB0) // are the RPNs nothing but the bend range?
                switch (e.A)
                {
                    case 98 or 99 or 96 or 97: simple = false; break;
                    case 100: lsb = e.B; break;
                    case 101: msb = e.B; break;
                    case 6: if (msb == 0 && lsb == 0 && e.B <= 24) bend = e.B; else if (msb != 127) simple = false; break;
                    case 38: if (e.B != 0) simple = false; break;
                }
        if (simple) k.BendRange = bend;
        foreach (var e in pre)
        {
            int st = e.St & 0xF0;
            if (st == 0xC0) k.Prog = e.A;
            else if (st == 0xB0 && e.A == 0) k.Bank = e.B;
            else if (st == 0xB0 && e.A == 32) k.BankLsb = e.B;
            else if (st == 0xB0 && Track.Default(e.A) >= 0) k.Set(e.A, e.B);
            else if (st == 0xB0 && simple && e.A is 6 or 38 or 100 or 101) { }
            else rest.Add(new(T(e.Tick), st, e.A, e.B));
        }
        return rest;
    }

    /// <summary>One clip for every run of bars that holds something</summary>
    static List<Clip> MakeClips(List<Note> notes, List<Ev> evs, TimeMap map)
    {
        var spans = notes.Select(n => (a: map.BarStart(n.Tick), b: map.BarCeil(n.End))).Concat(evs.Select(e => (a: map.BarStart(e.Tick), b: map.NextBar(e.Tick)))).OrderBy(s => s.a);
        var clips = new List<Clip>();
        foreach (var (a, b) in spans)
            if (clips.Count > 0 && a <= clips[^1].End) clips[^1].Len = Math.Max(clips[^1].Len, b - clips[^1].Start);
            else clips.Add(new() { Start = a, Len = b - a });
        int i = 0;
        foreach (var n in notes.OrderBy(n => n.Tick)) { while (n.Tick >= clips[i].End) i++; n.Tick -= clips[i].Start; clips[i].Notes.Add(n); }
        i = 0;
        foreach (var e in evs) { while (e.Tick >= clips[i].End) i++; e.Tick -= clips[i].Start; clips[i].Evs.Add(e); }
        return clips;
    }

    // ---------------------------------------------------------------- export
    public static byte[] Export(Project p)
    {
        var chunks = new List<byte[]>();
        var c = new List<(int t, int o, byte[] b)>();
        byte[] Meta(int type, byte[] b) => [0xFF, (byte)type, .. Vlq(b.Length), .. b];
        if (p.Title != "") c.Add((0, 0, Meta(3, Encoding.UTF8.GetBytes(p.Title))));
        foreach (var s in p.Sigs) c.Add((s.Tick, 1, Meta(0x58, [(byte)s.Num, (byte)int.Log2(s.Den), 24, 8])));
        foreach (var s in p.Tempos) { int us = (int)Math.Clamp(Math.Round(60e6 / s.Bpm), 1, 0xFFFFFF); c.Add((s.Tick, 2, Meta(0x51, [(byte)(us >> 16), (byte)(us >> 8), (byte)us]))); }
        foreach (var s in p.Markers) c.Add((s.Tick, 3, Meta(6, Encoding.UTF8.GetBytes(s.Text))));
        int k = 4;
        foreach (var m in Setup.Global(p)) c.Add((0, k++, Sx(m)));
        foreach (var e in p.Sys) c.Add((e.Tick, k++, Sx(e.Data!)));
        chunks.Add(Chunk(c, p.End));
        var ports = p.Tracks.Select(t => t.Port ?? "").Distinct().ToList();
        foreach (var t in p.Tracks)
        {
            var l = new List<(int, int, byte[])>(); k = 0;
            if (t.Name != "") l.Add((0, k++, Meta(3, Encoding.UTF8.GetBytes(t.Name))));
            if (ports.Count > 1) l.Add((0, k++, Meta(0x21, [(byte)ports.IndexOf(t.Port ?? "")])));
            foreach (var m in Setup.Of(t, false)) l.Add((0, k++, m[0] == 0xF0 ? Sx(m) : m));
            foreach (var e in Sequence.Flatten(t)) l.Add((e.Tick, k++, e.St == 0xF0 ? Sx(e.Data!) : Sequence.Bytes(e.St | t.Channel, e.A, e.B)));
            chunks.Add(Chunk(l, p.End));
        }
        return [.. "MThd"u8, 0, 0, 0, 6, 0, 1, (byte)(chunks.Count >> 8), (byte)chunks.Count, Project.Ppq >> 8, Project.Ppq & 255, .. chunks.SelectMany(x => x)];
    }
    static byte[] Sx(byte[] m) => [0xF0, .. Vlq(m.Length - 1), .. m[1..]];
    static byte[] Vlq(int v)
    {
        var s = new Stack<byte>(); s.Push((byte)(v & 127));
        while ((v >>= 7) > 0) s.Push((byte)(v & 127 | 128));
        return s.ToArray();
    }
    static byte[] Chunk(List<(int t, int o, byte[] b)> l, int end)
    {
        var b = new List<byte>(); int t = 0;
        foreach (var e in l.OrderBy(e => e.t).ThenBy(e => e.o)) { b.AddRange(Vlq(e.t - t)); b.AddRange(e.b); t = e.t; }
        b.AddRange(Vlq(Math.Max(0, end - t))); b.AddRange([0xFF, 0x2F, 0]);
        return [.. "MTrk"u8, (byte)(b.Count >> 24), (byte)(b.Count >> 16), (byte)(b.Count >> 8), (byte)b.Count, .. b];
    }
}
