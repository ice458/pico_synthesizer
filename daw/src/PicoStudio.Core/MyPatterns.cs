using System.Text.Json;
using System.Text.Json.Serialization;

namespace PicoStudio;

public sealed class ChordAt { public int Tick { get; set; } public int Root { get; set; } public string Kind { get; set; } = ""; }

/// <summary>A phrase the user keeps for other songs, with the chords it was played over so that it can follow others.</summary>
public sealed class MyPattern
{
    public string Name { get; set; } = "";
    public bool Drum { get; set; }
    public int BarLen { get; set; } = Project.Ppq * 4;
    public int Bars { get; set; } = 1;
    public List<ChordAt> Chords { get; set; } = [];
    [JsonConverter(typeof(NotesJson))] public List<Note> Notes { get; set; } = [];

    Pattern? row;
    [JsonIgnore] public Pattern Row => row ??= new(Patterns.MyGroup, Name, 0, 16, "", Math.Max(1, Bars * BarLen / Project.Ppq)) { Mine = this };
    Harmony ChordOf(int tick) { var r = Chords[0]; foreach (var c in Chords) if (c.Tick <= tick) r = c; return new(r.Root, r.Kind); }

    /// <summary>From notes at song ticks. null: nothing there</summary>
    public static MyPattern? From(Project p, TimeMap map, Track t, IEnumerable<Note> notes)
    {
        const int early = 40; var l = notes.Select(n => n.Copy()).OrderBy(n => n.Tick).ThenBy(n => n.Key).ToList(); if (l.Count == 0) return null;
        int a = map.BarStart(l[0].Tick + early), bar = map.BarLenAt(a), last = l[^1].Tick; var r = new MyPattern { Drum = t.Drum > 0, BarLen = bar, Bars = Math.Max(1, (last - a + early) / bar + 1) };
        foreach (var n in l) { int k = n.Tick - a, d = (bar - k % bar) % bar; if (k < 0) d = -k; if (d is > 0 and <= early) { n.Len = Math.Max(1, n.Len - d); k += d; } n.Tick = k; }
        r.Notes = l; if (r.Drum) return r;
        int end = a + r.Bars * bar; var f = Patterns.FromSong(p, map, t, a, end) ?? Patterns.HarmonyOf(l.Select(n => (n.Tick + a, n.End + a, n.Key, n.Vel)), map)!;
        for (int k = 0; k < end - a; k += Math.Max(1, bar / 2)) { var h = f(a + k); if (r.Chords.Count == 0 || (r.Chords[^1].Root, r.Chords[^1].Kind) != (h.Root, h.Kind)) r.Chords.Add(new() { Tick = k, Root = h.Root, Kind = h.Kind }); }
        return r;
    }

    /// <summary>The same place in another chord, as near as possible</summary>
    static int Move(Project p, int key, Harmony from, Harmony to)
    {
        if (from == to) return key;
        int pc = ((key - from.Root) % 12 + 12) % 12, tone = 0, up = 0, off = 99; var st = from.Steps;
        for (int i = 0; i <= st.Length; i++) { int s = i < st.Length ? st[i] : 12, d = pc - s; if (Math.Abs(d) < Math.Abs(off) || Math.Abs(d) == Math.Abs(off) && d > 0) { off = d; tone = i % st.Length; up = i / st.Length; } }
        var q = to.Steps; if (tone >= q.Length) { tone = 0; up++; }
        int k = key - pc + ((to.Root - from.Root + 6) % 12 + 12) % 12 - 6 + q[tone] + 12 * up + off;
        if (off != 0 && !Tones.InScale(p, k)) k -= Math.Sign(off);
        while (k > 127) k -= 12; while (k < 0) k += 12; return k;
    }
    /// <summary>Its bars over and over from start to end, in song ticks</summary>
    public List<Note> Play(Project p, TimeMap map, int start, int end, Func<int, Harmony>? chords)
    {
        var r = new List<Note>(); int i = 0;
        for (int t = start; t < end; t = map.NextBar(t), i++)
        {
            int from = i % Math.Max(1, Bars) * BarLen, len = Math.Min(BarLen, Math.Min(end, map.NextBar(t)) - t);
            foreach (var n in Notes)
            {
                if (n.Tick < from || n.Tick >= from + len) continue; int at = t + n.Tick - from, k = Drum || chords == null || Chords.Count == 0 ? n.Key : Move(p, n.Key, ChordOf(n.Tick), chords(at));
                if (!r.Exists(x => x.Tick == at && x.Key == k)) r.Add(new(at, Math.Min(n.Len, end - at), k, n.Vel) { X = n.X });
            }
        }
        return r;
    }
}

/// <summary>The user's patterns, in one file for all songs</summary>
public static class MyPatterns
{
    public static string File = ""; static readonly JsonSerializerOptions Json = new() { WriteIndented = false, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    public static List<MyPattern> All { get; private set; } = [];
    /// <summary>Reads the file. A file that cannot be read is an error, so that it is never written over.</summary>
    public static void Load() => All = System.IO.File.Exists(File) ? (JsonSerializer.Deserialize<List<MyPattern>>(System.IO.File.ReadAllBytes(File), Json) ?? []).Where(m => m.Notes.Count > 0 && m.Bars > 0 && m.BarLen > 0).ToList() : [];
    static void Save() { string tmp = File + ".tmp"; System.IO.File.WriteAllBytes(tmp, JsonSerializer.SerializeToUtf8Bytes(All, Json)); System.IO.File.Move(tmp, File, true); }
    /// <summary>Adds it under its name, with a number if there is one already</summary>
    public static void Add(MyPattern m) { Load(); string n = m.Name; for (int i = 2; All.Exists(x => x.Name == m.Name && x.Drum == m.Drum); i++) m.Name = $"{n} {i}"; All.Add(m); Save(); }
    public static void Remove(MyPattern m) { Load(); All.RemoveAll(x => x.Name == m.Name && x.Drum == m.Drum); Save(); }
}
