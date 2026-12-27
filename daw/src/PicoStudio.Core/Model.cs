using System.Text.Json;
using System.Text.Json.Serialization;

namespace PicoStudio;

/// <summary>How a note is played, 0..100 each (Dyn -100..100). Turned into bends and controllers when the song is played or exported.</summary>
public struct Nuance : IEquatable<Nuance>
{
    public int Vib, In, Fall, Glide, Dyn, Swell;
    public readonly bool Any => (Vib | In | Fall | Glide | Dyn | Swell) != 0;
    public readonly bool Equals(Nuance o) => (Vib, In, Fall, Glide, Dyn, Swell) == (o.Vib, o.In, o.Fall, o.Glide, o.Dyn, o.Swell);
    public static readonly string[] Names = ["ビブラート", "しゃくり", "フォール", "なめらか", "抑揚", "ふくらみ"];
    public int this[int i]
    {
        readonly get => i switch { 0 => Vib, 1 => In, 2 => Fall, 3 => Glide, 4 => Dyn, _ => Swell };
        set { switch (i) { case 0: Vib = value; break; case 1: In = value; break; case 2: Fall = value; break; case 3: Glide = value; break; case 4: Dyn = value; break; default: Swell = value; break; } }
    }
}

/// <summary>A note inside a clip. Ticks are relative to the clip start; notes outside the clip stay stored but are silent.</summary>
public sealed class Note
{
    public int Tick, Len, Key, Vel;
    public Nuance X;
    public Note(int tick, int len, int key, int vel) { Tick = tick; Len = len; Key = key; Vel = vel; }
    public int End => Tick + Len;
    public Note Copy() => new(Tick, Len, Key, Vel) { X = X };
}

/// <summary>Anything that is not a note: controllers, bends, pressure, program changes, SysEx (status F0, bytes in Data).</summary>
public sealed class Ev
{
    public int Tick; public byte St, A, B; public byte[]? Data;
    public Ev(int tick, int st, int a, int b, byte[]? data = null) { Tick = tick; St = (byte)st; A = (byte)a; B = (byte)b; Data = data; }
    public Ev Copy() => new(Tick, St, A, B, Data);
    public int Bend => (B << 7 | A) - 8192;
}

public sealed class Clip
{
    public int Start { get; set; }
    public int Len { get; set; }
    [JsonConverter(typeof(NotesJson))] public List<Note> Notes { get; set; } = [];
    [JsonConverter(typeof(EvsJson))] public List<Ev> Evs { get; set; } = [];
    [JsonIgnore] public int End => Start + Len;
    public bool Sounds(Note n) => n.Tick >= 0 && n.Tick < Len;
    public Clip Copy() => new() { Start = Start, Len = Len, Notes = Notes.ConvertAll(n => n.Copy()), Evs = Evs.ConvertAll(e => e.Copy()) };
}

public sealed class Track
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Color { get; set; }
    public int Channel { get; set; }
    /// <summary>null: the default output of the app</summary>
    public string? Port { get; set; }
    /// <summary>0 melodic, 1/2 GS drum map</summary>
    public int Drum { get; set; }
    public int Bank { get; set; }
    public int BankLsb { get; set; }
    public int Prog { get; set; }
    public int BendRange { get; set; } = 2;
    /// <summary>Controllers that differ from their default</summary>
    public SortedDictionary<int, int> Cc { get; set; } = [];
    /// <summary>Automatic expression and small irregularities, 0..100</summary>
    public int Auto { get; set; }
    public int Human { get; set; }
    public bool Mute { get; set; }
    public bool Solo { get; set; }
    public List<Clip> Clips { get; set; } = [];

    public static readonly (int cc, int def)[] Settings =
        [(7, 100), (10, 64), (91, 40), (93, 0), (94, 0), (74, 64), (71, 64), (73, 64), (75, 64), (72, 64), (76, 64), (77, 64), (78, 64), (5, 0), (65, 0)];
    public static int Default(int cc) { foreach (var (c, d) in Settings) if (c == cc) return d; return -1; }
    public int Get(int cc) => Cc.TryGetValue(cc, out int v) ? v : Default(cc);
    public void Set(int cc, int v) { v = Math.Clamp(v, 0, 127); if (v == Default(cc)) Cc.Remove(cc); else Cc[cc] = v; }
    public Clip? ClipAt(int tick) => Clips.Find(c => tick >= c.Start && tick < c.End);
    [JsonIgnore] public int End => Clips.Count == 0 ? 0 : Clips.Max(c => c.End);
}

public sealed class TempoEv { public int Tick { get; set; } public double Bpm { get; set; } }
public sealed class SigEv { public int Tick { get; set; } public int Num { get; set; } = 4; public int Den { get; set; } = 4; }
public sealed class Marker { public int Tick { get; set; } public string Text { get; set; } = ""; }

public enum ResetMode { GM, GM2, GS, XG }

/// <summary>Effects shared by all parts, sent as GS SysEx. null: leave the synth's own default.</summary>
public sealed class FxSettings
{
    public int? Reverb { get; set; }
    public int? ReverbLevel { get; set; }
    public int? ReverbTime { get; set; }
    public int? Chorus { get; set; }
    public int? ChorusLevel { get; set; }
    public int? Delay { get; set; }
    public int? DelayLevel { get; set; }
    public int? EqLow { get; set; }
    public int? EqHigh { get; set; }
    public int? Volume { get; set; }

    // address, field; a macro comes before the values it resets
    static readonly (int adr, Func<FxSettings, int?> get, Action<FxSettings, int?> set)[] Map =
    [
        (0x400004, f => f.Volume, (f, v) => f.Volume = v),
        (0x400130, f => f.Reverb, (f, v) => { f.Reverb = v; f.ReverbLevel = f.ReverbTime = null; }),
        (0x400133, f => f.ReverbLevel, (f, v) => f.ReverbLevel = v),
        (0x400134, f => f.ReverbTime, (f, v) => f.ReverbTime = v),
        (0x400138, f => f.Chorus, (f, v) => { f.Chorus = v; f.ChorusLevel = null; }),
        (0x40013A, f => f.ChorusLevel, (f, v) => f.ChorusLevel = v),
        (0x400150, f => f.Delay, (f, v) => { f.Delay = v; f.DelayLevel = null; }),
        (0x400158, f => f.DelayLevel, (f, v) => f.DelayLevel = v),
        (0x400201, f => f.EqLow, (f, v) => f.EqLow = v),
        (0x400203, f => f.EqHigh, (f, v) => f.EqHigh = v),
    ];
    public IEnumerable<byte[]> Messages() { foreach (var (adr, get, _) in Map) if (get(this) is int v) yield return SysEx.Gs(adr, v); }
    public bool Take(int adr, int value) { foreach (var (a, _, set) in Map) if (a == adr) { set(this, value); return true; } return false; }
}

public static class SysEx
{
    public static byte[] Gs(int adr, int v)
    {
        int a = adr >> 16 & 127, b = adr >> 8 & 127, c = adr & 127;
        return [0xF0, 0x41, 0x10, 0x42, 0x12, (byte)a, (byte)b, (byte)c, (byte)v, (byte)(-(a + b + c + v) & 127), 0xF7];
    }
    public static byte[] Reset(ResetMode m) => m switch
    {
        ResetMode.GM => [0xF0, 0x7E, 0x7F, 0x09, 0x01, 0xF7],
        ResetMode.GM2 => [0xF0, 0x7E, 0x7F, 0x09, 0x03, 0xF7],
        ResetMode.XG => [0xF0, 0x43, 0x10, 0x4C, 0, 0, 0x7E, 0, 0xF7],
        _ => Gs(0x40007F, 0),
    };
    public static ResetMode? IsReset(byte[] d)
    {
        if (d.Length >= 6 && d[1] == 0x7E && d[3] == 9) return d[4] == 3 ? ResetMode.GM2 : d[4] == 1 ? ResetMode.GM : null;
        if (GsWrite(d) is (0x40007F or 0x00007F, _)) return ResetMode.GS;
        if (d.Length >= 9 && d[1] == 0x43 && (d[2] & 0xF0) == 0x10 && d[3] == 0x4C && d[4] == 0 && d[5] == 0 && d[6] == 0x7E) return ResetMode.XG;
        return null;
    }
    /// <summary>Address and value of a one-byte GS write</summary>
    public static (int adr, int val)? GsWrite(byte[] d) =>
        d.Length == 11 && d[1] == 0x41 && d[3] == 0x42 && d[4] == 0x12 ? (d[5] << 16 | d[6] << 8 | d[7], d[8]) : null;
    static readonly int[] PartOfChannel = [1, 2, 3, 4, 5, 6, 7, 8, 9, 0, 10, 11, 12, 13, 14, 15];
    public static byte[] DrumPart(int ch, int map) => Gs(0x401015 | PartOfChannel[ch] << 8, map);
    public static int ChannelOfPart(int part) => Array.IndexOf(PartOfChannel, part);
}

public sealed class Project
{
    public const int Ppq = 960;
    public string Title { get; set; } = "";
    public ResetMode Reset { get; set; } = ResetMode.GS;
    public FxSettings Fx { get; set; } = new();
    public List<TempoEv> Tempos { get; set; } = [new() { Bpm = 120 }];
    public List<SigEv> Sigs { get; set; } = [new()];
    public List<Marker> Markers { get; set; } = [];
    /// <summary>SysEx that has no control on the screen, kept from imported files</summary>
    [JsonConverter(typeof(EvsJson))] public List<Ev> Sys { get; set; } = [];
    public bool Loop { get; set; }
    public int LoopStart { get; set; }
    public int LoopEnd { get; set; } = Ppq * 16;
    public int ScaleRoot { get; set; }
    public int Scale { get; set; }
    public int NextId { get; set; } = 1;
    [JsonIgnore] public List<Track> Tracks { get; set; } = [];
    [JsonIgnore] public int End => Tracks.Count == 0 ? 0 : Tracks.Max(t => t.End);
    public Track? Track(int id) => Tracks.Find(t => t.Id == id);

    public int FreeChannel()
    {
        for (int c = 0; c < 16; c++) if (c != 9 && Tracks.All(t => t.Channel != c)) return c;
        return Enumerable.Range(0, 16).Where(c => c != 9).MinBy(c => Tracks.Count(t => t.Channel == c));
    }
    public Track AddTrack(bool drum, int at = -1)
    {
        int ch = drum ? 9 : FreeChannel();
        var t = new Track { Id = NextId++, Channel = ch, Color = ch, Drum = drum ? 1 : 0 };
        if (at < 0) Tracks.Add(t); else Tracks.Insert(at, t);
        return t;
    }

    // ---- storage: the head and every track are separate documents, which undo uses too
    static readonly JsonSerializerOptions Json = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    public byte[] HeadBytes() => JsonSerializer.SerializeToUtf8Bytes(this, Json);
    public static byte[] TrackBytes(Track t) => JsonSerializer.SerializeToUtf8Bytes(t, Json);
    public static Project HeadFrom(byte[] b) => JsonSerializer.Deserialize<Project>(b, Json)!;
    public static Track TrackFrom(byte[] b) => JsonSerializer.Deserialize<Track>(b, Json)!;
    public void Save(string path)
    {
        string tmp = path + ".tmp"; // a crash while writing must not cost the old file
        using (var f = File.Create(tmp))
        using (var w = new Utf8JsonWriter(f))
        {
            w.WriteStartObject();
            w.WriteString("format", "PicoStudio"); w.WriteNumber("version", 1);
            w.WritePropertyName("project"); w.WriteRawValue(HeadBytes());
            w.WriteStartArray("tracks");
            foreach (var t in Tracks) w.WriteRawValue(TrackBytes(t));
            w.WriteEndArray();
            w.WriteEndObject();
        }
        File.Move(tmp, path, true);
    }
    public static Project Load(string path)
    {
        using var d = JsonDocument.Parse(File.ReadAllBytes(path));
        if (!d.RootElement.TryGetProperty("format", out var f) || f.GetString() != "PicoStudio") throw new InvalidDataException("Pico Studio の曲ファイルではありません。");
        if (d.RootElement.GetProperty("version").GetInt32() > 1) throw new InvalidDataException("新しい版の Pico Studio で作られたファイルです。");
        var p = d.RootElement.GetProperty("project").Deserialize<Project>(Json)!;
        foreach (var t in d.RootElement.GetProperty("tracks").EnumerateArray()) p.Tracks.Add(t.Deserialize<Track>(Json)!);
        return p;
    }
}

/// <summary>Notes as one flat list of numbers: numbers per note (4 or 10), then tick, length, key, velocity[, nuances]</summary>
sealed class NotesJson : JsonConverter<List<Note>>
{
    public override List<Note> Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        var a = JsonSerializer.Deserialize<int[]>(ref r)!;
        var l = new List<Note>(a.Length / 4);
        if (a.Length == 0) return l;
        int w = a[0]; if (w < 4) throw new JsonException();
        for (int i = 1; i + w <= a.Length; i += w)
        {
            var n = new Note(a[i], Math.Max(1, a[i + 1]), Math.Clamp(a[i + 2], 0, 127), Math.Clamp(a[i + 3], 1, 127));
            for (int k = 4; k < Math.Min(w, 10); k++) n.X[k - 4] = a[i + k];
            l.Add(n);
        }
        return l;
    }
    public override void Write(Utf8JsonWriter w, List<Note> v, JsonSerializerOptions o)
    {
        bool x = v.Exists(n => n.X.Any);
        w.WriteStartArray();
        if (v.Count > 0) w.WriteNumberValue(x ? 10 : 4);
        foreach (var n in v)
        {
            w.WriteNumberValue(n.Tick); w.WriteNumberValue(n.Len); w.WriteNumberValue(n.Key); w.WriteNumberValue(n.Vel);
            if (x) for (int k = 0; k < 6; k++) w.WriteNumberValue(n.X[k]);
        }
        w.WriteEndArray();
    }
}

/// <summary>Events as "tick:hex bytes"</summary>
sealed class EvsJson : JsonConverter<List<Ev>>
{
    public override List<Ev> Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) => JsonSerializer.Deserialize<string[]>(ref r)!.Select(s =>
    {
        int c = s.IndexOf(':'); var b = Convert.FromHexString(s.AsSpan(c + 1)); int tick = int.Parse(s.AsSpan(0, c));
        return b[0] == 0xF0 ? new Ev(tick, 0xF0, 0, 0, b) : new Ev(tick, b[0], b[1], b[2]);
    }).ToList();
    public override void Write(Utf8JsonWriter w, List<Ev> v, JsonSerializerOptions o)
    {
        w.WriteStartArray();
        foreach (var e in v) w.WriteStringValue(e.Tick + ":" + Convert.ToHexString(e.Data ?? [e.St, e.A, e.B]));
        w.WriteEndArray();
    }
}
