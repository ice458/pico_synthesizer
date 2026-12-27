namespace PicoStudio;

/// <summary>A chord: root pitch class and the steps above it</summary>
public readonly record struct Harmony(int Root, string Kind)
{
    public static readonly (string kind, int[] steps)[] Kinds = [("", [0, 4, 7]), ("m", [0, 3, 7]), ("7", [0, 4, 7, 10]), ("maj7", [0, 4, 7, 11]), ("m7", [0, 3, 7, 10]), ("m7b5", [0, 3, 6, 10]), ("sus4", [0, 5, 7]), ("m6", [0, 3, 7, 9]), ("dim", [0, 3, 6])];
    public int[] Steps { get { foreach (var (k, s) in Kinds) if (k == Kind) return s; return Kinds[0].steps; } }
    public string Name => Tones.PitchClass(Root) + Kind;
}

/// <summary>
/// A pattern as text. Drums: one line per instrument, a character per step: X x o s g from loud to soft, '.' nothing; '|' between bars.
/// Others: a word per step. A number is a tone of the chord (0 the root; past the top it goes on an octave higher), '*' the whole chord,
/// '=' holds on, '.' rests, '>' leads to the next root. After it: + - octave, ! loud, ' soft, , short, ~ slides in.
/// </summary>
public sealed record Pattern(string Group, string Name, int Bpm, int Steps, string Text, int Beats = 4)
{
    /// <summary>One the user made: its notes are there, not in the text</summary>
    public MyPattern? Mine { get; init; }
    public bool Drum => Mine?.Drum ?? Patterns.DrumGroups.Contains(Group);
    public bool Bass => Group == "ベース";
}

public static class Patterns
{
    public const string MyGroup = "自分の型";
    public static readonly string[] DrumGroups = ["ロック・ポップス", "ダンス", "ヒップホップ・ファンク", "ラテン・ジャズ", "フィル"], ToneGroups = ["アルペジオ", "和音の刻み", "ベース"];
    static readonly Dictionary<string, int> Keys = new() { ["BD"] = 36, ["SD"] = 38, ["RS"] = 37, ["CP"] = 39, ["HH"] = 42, ["HO"] = 46, ["HP"] = 44, ["RD"] = 51, ["CR"] = 49, ["FT"] = 43, ["LT"] = 45, ["MT"] = 47, ["HT"] = 50, ["TB"] = 54, ["CB"] = 56, ["SH"] = 70, ["CO"] = 63, ["CM"] = 62, ["CL"] = 64, ["AH"] = 67, ["AL"] = 68 };

    public static readonly Pattern[] All =
    [
        new("ロック・ポップス", "8ビート", 120, 16, "HH x.o.x.o.x.o.x.o.\nSD ....X.......X...\nBD X.......X.......|X.......X.x....."),
        new("ロック・ポップス", "8ビート 前のめり", 132, 16, "HH x.o.x.o.x.o.x.o.\nSD ....X.......X...\nBD X.....x...x.....|X.....x.x.x...x."),
        new("ロック・ポップス", "16ビート", 104, 16, "HH xgogxgogxgogxgog\nSD ....X..g.g..X..g\nBD X..x..x...x....."),
        new("ロック・ポップス", "シティポップ", 108, 16, "HH xgsgxgsgxgsgxg..|xgsgxgsgxgsgx...\nHO ..............o.\nSD ....X.......X...|....X..g....X..g\nBD X......x..x.....|X..x...x..x.....\nTB ..s...s...s...s."),
        new("ロック・ポップス", "バラード", 72, 16, "HH x.s.o.s.x.s.o.s.\nRS ....x.......x...\nBD X.........o.....|X......o..o....."),
        new("ロック・ポップス", "ハーフタイム", 140, 16, "RD x...o...x...o...\nSD ........X.......\nBD X.....x.......x.|X.x...x.....x..."),
        new("ロック・ポップス", "モータウン", 124, 16, "HH x.o.x.o.x.o.x.o.\nTB ....x.......x...\nSD x...x...x...x...\nBD X..x..x...x....."),
        new("ロック・ポップス", "ツーバス", 160, 16, "RD x...x...x...x...\nSD ....X.......X...\nBD XoxoXoxoXoxoXoxo"),
        new("ロック・ポップス", "ワルツ", 96, 16, "HH ....o...o...\nRS ........s...|....s...s...\nBD X...........", 3),
        new("ロック・ポップス", "ワルツ 8分", 120, 16, "RD x...o.s.o...\nSD ........o...\nBD X...........|X.....o.....", 3),
        new("ダンス", "ディスコ", 118, 16, "HO ..x...x...x...x.\nHH x...x...x...x...\nSD ....X.......X...\nBD X...X...X...X..."),
        new("ダンス", "ハウス", 124, 16, "HO ..x...x...x...x.\nSH ogsgogsgogsgogsg\nCP ....X.......X...\nBD X...X...X...X...|X...X...X...X..o"),
        new("ダンス", "テクノ", 134, 16, "HH s.xss.xss.xss.xs\nRS ...o..o....o..o.\nCP ....x.......x...\nBD X...X...X...X..."),
        new("ダンス", "トランス", 138, 16, "HO ..X...X...X...X.\nHH ogsgogsgogsgogsg\nCP ....X.......X...\nBD X...X...X...X...\nCR X...............|................|................|................"),
        new("ダンス", "ドラムンベース", 172, 16, "HH x.o.x.o.x.o.x.o.\nSD ....X..g.g..X..g\nBD X.x.......xx....|X.x.......x....."),
        new("ダンス", "レゲトン", 94, 16, "HH x.o.x.o.x.o.x.o.\nSD ...x..x....x..x.\nBD X...X...X...X..."),
        new("ヒップホップ・ファンク", "ブーンバップ", 90, 16, "HH x.o.x.o.x.o.x.o.\nSD ....X.......X...\nBD X......o..x.....|X.x....o..x..o.."),
        new("ヒップホップ・ファンク", "トラップ", 140, 32, "HH x...o...x...o...x.o.o.o.x...o...|x...o...x...oooox...o...x.o.xooo\nCP ................X...............\nBD X...........x.......x...........|X.....x.............x.....x....."),
        new("ヒップホップ・ファンク", "ローファイ", 78, 16, "HH o.s.o.sgo.s.o.s.\nRS ....x.......x..g\nBD X..o......x.....|X..o...o..x....."),
        new("ヒップホップ・ファンク", "ファンク", 106, 16, "HH xgxgxgxgxgxgxg..\nHO ..............o.\nSD ....X..g.g.gX..g\nBD X.x...x...x..x..|X.x....x..x....."),
        new("ヒップホップ・ファンク", "スロー R&B", 68, 32, "HH x...s...o...s...x...s...o.s.s.s.\nCP ........x...............x.......\nBD X.........o.....x...........o...|X.........o...o.x..............."),
        new("ラテン・ジャズ", "ボサノバ", 132, 16, "HH osososososososos\nRS x..x..x...x..x..\nBD X..ox..oX..ox..o"),
        new("ラテン・ジャズ", "サンバ", 104, 16, "SH xsoxxsoxxsoxxsox\nSD o.go.o.go.o.go.o\nBD o..oX..oo..oX..o\nAH x.x.....x.x.....\nAL ....xx.x....xx.x"),
        new("ラテン・ジャズ", "ラテン", 116, 16, "CB x.x.x.x.x.x.x.x.\nCM ..o...o...o...o.\nCO ......x.........\nCL ............x.x.\nRS x..x..x...x.x...\nBD X.....x.X.....x."),
        new("ラテン・ジャズ", "レゲエ", 76, 16, "HH x.o.x.o.x.o.x.o.\nRS ........X.......\nBD ........X.......\nHO ..............s."),
        new("ラテン・ジャズ", "シャッフル", 118, 12, "HH x.ox.ox.ox.o\nSD ...X.....X..\nBD X....oX.....|X....oX....o"),
        new("ラテン・ジャズ", "ジャズ 4ビート", 150, 12, "RD x..x.ox..x.o\nHP ...x.....x..\nBD g..g..g..g..\nSD ............|........g..."),
        new("ラテン・ジャズ", "ジャズワルツ", 150, 12, "RD x..x.ox..\nHP ...o..o..\nBD o........", 3),
        new("フィル", "スネア 16分", 0, 16, "SD ........osxsoxxX\nBD X...X...X...X...\nHH x.o.x.o........."),
        new("フィル", "タム回し", 0, 16, "SD ....X...xx......\nHT ..........xx....\nMT ............xx..\nFT ..............Xx\nBD X.......X...X...\nHH x.o.x.o........."),
        new("フィル", "スカした抜き", 0, 16, "SD ....X.....x..X..\nFT ...............x\nBD X.....x.X......."),
        new("フィル", "3連で落とす", 0, 12, "HT x..xxx......\nMT ......xxx...\nFT .........XXX\nBD X..x..x..x.."),
        new("フィル", "だんだん強く", 0, 16, "SD ggggssssooooxxXX\nBD X...X...X...X..."),

        new("アルペジオ", "上り", 0, 16, "0! 1 2 3 0 1 2 3 0! 1 2 3 0 1 2 3"),
        new("アルペジオ", "下り", 0, 16, "4! 3 2 1 4 3 2 1 4! 3 2 1 4 3 2 1"),
        new("アルペジオ", "上り下り 8分", 0, 8, "0! 1 2 3 4! 3 2 1"),
        new("アルペジオ", "上り下り 16分", 0, 16, "0! 1 2 3 4 5 6 7 8! 7 6 5 4 3 2 1"),
        new("アルペジオ", "3連", 0, 12, "0! 1 2 1! 2 3 2! 3 4 3! 2 1"),
        new("アルペジオ", "跳ねる 3-3-2", 0, 16, "0! 2 4 1! 3 5 2! 4 0! 2 4 1! 3 5 2! 4"),
        new("アルペジオ", "シンコペーション", 0, 16, "0! . 2 1 . 3! . 2 . 0! 2 . 3 . 4! ."),
        new("アルペジオ", "トランス", 0, 16, "0!, 3', 2, 3', 0!, 4', 2, 3', 0!, 3', 2, 5', 0!, 4', 2, 3',"),
        new("アルペジオ", "古典の伴奏", 0, 8, "0! 2' 1' 2' 0 2' 1' 2'"),
        new("アルペジオ", "ピアノバラード", 0, 8, "0-! 2- 0 1 2 1 0 2-"),
        new("アルペジオ", "オルゴール", 0, 8, "4+! 2+' 3+' 1+' 4+ 2+' 5+ 3+'"),
        new("アルペジオ", "かき上げ", 0, 32, "0-! 1- 2- 0 1 2 3 4! = = = = = = = = = = = = = = = = = = = = = = = ="),
        new("和音の刻み", "のばす", 0, 1, "*"),
        new("和音の刻み", "4分", 0, 8, "*! . *' . * . *' ."),
        new("和音の刻み", "8分", 0, 8, "*! *' * *' *! *' * *'"),
        new("和音の刻み", "裏打ち", 0, 8, ". *, . *, . *, . *,"),
        new("和音の刻み", "3-3-2", 0, 8, "*! = . * = . * ."),
        new("和音の刻み", "左手つき", 0, 8, "0-&*! 0-' *' 0- 0-&* 0-' *' 2-"),
        new("和音の刻み", "シティポップ", 0, 16, "*! = . *, . . * = = . *, . *' = = ."),
        new("和音の刻み", "カッティング", 0, 16, "*!, . *', *', . *, *', . *!, . *', *', . *, . *',"),
        new("和音の刻み", "ハウスピアノ", 0, 16, "*! . . *, . . *! . . *, . . *! . *, ."),
        new("和音の刻み", "ボサノバ", 0, 16, "*, . . *, . . * = . . *, . . *, . ."),
        new("和音の刻み", "シャッフル", 0, 12, "*! = *', *! = *', *! = *', *! = *',"),
        new("ベース", "のばす", 0, 1, "0"),
        new("ベース", "8分", 0, 8, "0! 0 0 0 0! 0 0 0"),
        new("ベース", "オクターブ", 0, 8, "0! 0+, 0 0+, 0! 0+, 0 0+,"),
        new("ベース", "ルートと5度", 0, 8, "0! = . 0 2 = . 2"),
        new("ベース", "シンコペーション", 0, 16, "0! = = 0, . . 0 = . . 0 = 2 = > ="),
        new("ベース", "シティポップ", 0, 16, "0! = = . . . 0+, . 0 = = 2, 0+ = >~ ="),
        new("ベース", "ファンク", 0, 16, "0!, . 0', . 0+!, . . 0, . 0', 0, . 0+!, . 2, >~"),
        new("ベース", "16分 シンセ", 0, 16, "0!, 0', 0, 0', 0!, 0', 0, 0+', 0!, 0', 0, 0', 0!, 0', 0+, 0',"),
        new("ベース", "裏打ち", 0, 8, ". 0!, . 0!, . 0!, . 0!,"),
        new("ベース", "ボサノバ", 0, 16, "0! = = 2' 2 = = 2' 2! = = 0' 0 = = 0'"),
        new("ベース", "ウォーキング", 0, 4, "0! 1 2 >"),
        new("ベース", "シャッフル", 0, 12, "0! = 0', 1 = 1', 2! = 2', 1 = >"),
    ];

    // ---------------------------------------------------------------- chords
    /// <summary>One chord a bar, as semitones above the key of C major with the kind of chord</summary>
    public static readonly (string name, (int step, string kind)[] bars)[] Progressions =
    [
        ("王道進行", [(5, "maj7"), (7, "7"), (4, "m7"), (9, "m7")]), ("定番 1-5-6-4", [(0, ""), (7, ""), (9, "m"), (5, "")]), ("切ない 6-4-5-1", [(9, "m"), (5, ""), (7, ""), (0, "")]), ("おしゃれ 4-3-6-1", [(5, "maj7"), (4, "7"), (9, "m7"), (0, "7")]),
        ("カノン", [(0, ""), (7, ""), (9, "m"), (4, "m"), (5, ""), (0, ""), (5, ""), (7, "")]), ("循環 1-6-2-5", [(0, "maj7"), (9, "m7"), (2, "m7"), (7, "7")]), ("下る短調", [(9, "m"), (7, ""), (5, ""), (4, "7")]),
        ("ブルース 12小節", [(0, "7"), (5, "7"), (0, "7"), (0, "7"), (5, "7"), (5, "7"), (0, "7"), (0, "7"), (7, "7"), (5, "7"), (0, "7"), (7, "7")]), ("ひとつの和音", [(0, "")]),
    ];
    /// <summary>The progression in the key of the song; in a minor key it starts from the parallel notes of its relative major</summary>
    public static Func<int, Harmony> Progression(Project p, TimeMap map, int which, int start)
    {
        int key = p.Scale == 0 ? 0 : p.ScaleRoot; if (p.Scale > 0 && Tones.Scales[p.Scale].steps.Contains(3) && !Tones.Scales[p.Scale].steps.Contains(4)) key += 3;
        var b = Progressions[which].bars; int first = map.Bar(start).bar;
        return t => { var c = b[((map.Bar(t).bar - first) % b.Length + b.Length) % b.Length]; return new((key + c.step) % 12, c.kind); };
    }

    /// <summary>The chord that these weights of the twelve notes come closest to</summary>
    static (Harmony h, double score) Match(double[] w, int bass)
    {
        double sum = w.Sum(), best = double.MinValue; Harmony r = default; if (sum <= 0) return (r, 0);
        for (int root = 0; root < 12; root++)
            foreach (var (kind, st) in Harmony.Kinds)
            {
                double inside = 0, miss = 0; for (int i = 0; i < st.Length; i++) { double v = w[(root + st[i]) % 12] / sum; inside += v; if (v < .02) miss += i == 2 ? .06 : .16; }
                double s = inside - miss - st.Length * .015 + (root == bass ? .28 : 0); if (s > best) { best = s; r = new(root, kind); }
            }
        return (r, best);
    }
    /// <summary>Listens to notes (start, end, key, weight) and names the chord of every half bar; silence keeps the chord before it</summary>
    static Func<int, Harmony>? Hear(List<(int a, int b, int key, double w)> l, TimeMap map, int start, int end)
    {
        (Harmony h, double s)? At(int a, int b)
        {
            var w = new double[12]; int low = 999; double lowT = 0;
            foreach (var n in l) { int d = Math.Min(b, n.b) - Math.Max(a, n.a); if (d <= 0) continue; w[n.key % 12] += d * n.w; if (d >= (b - a) / 8 && n.a < a + (b - a) / 3 && (n.key < low)) { low = n.key; lowT = d; } }
            return w.Sum() <= 0 ? null : Match(w, lowT > 0 ? low % 12 : -1);
        }
        var r = new List<(int t, Harmony h)>();
        for (int t = map.BarStart(start); t < end; t = map.NextBar(t))
        {
            int e = map.NextBar(t), m = t + (e - t) / 2; var whole = At(t, e); if (whole == null) continue; var x = At(t, m); var y = At(m, e);
            if (x is { } p && y is { } q && p.h.Root != q.h.Root && (p.s + q.s) / 2 > whole.Value.s + .16) { r.Add((t, p.h)); r.Add((m, q.h)); } else r.Add((t, whole.Value.h));
        }
        return r.Count == 0 ? null : t => { var h = r[0].h; foreach (var x in r) if (x.t <= t) h = x.h; return h; };
    }
    /// <summary>The chords the other tracks play. null: they are silent there</summary>
    public static Func<int, Harmony>? FromSong(Project p, TimeMap map, Track except, int start, int end) =>
        Hear(p.Tracks.Where(t => t != except && t.Drum == 0 && !t.Mute).SelectMany(t => t.Clips.SelectMany(c => c.Notes.Where(c.Sounds).Select(n => (c.Start + n.Tick, c.Start + Math.Min(n.End, c.Len), n.Key, n.Vel / 100.0)))).Where(n => n.Item2 > start && n.Item1 < end).ToList(), map, start, end);
    /// <summary>The chords these notes make: start, end, key, velocity</summary>
    public static Func<int, Harmony>? HarmonyOf(IEnumerable<(int a, int b, int key, int vel)> notes, TimeMap map) { var l = notes.Select(n => (n.a, n.b, n.key, n.vel / 100.0)).ToList(); return l.Count == 0 ? null : Hear(l, map, l.Min(n => n.a), l.Max(n => n.b)); }
    /// <summary>The chords of the given notes: exactly their keys, whatever they are</summary>
    public static Func<int, int[]>? FromNotes(IEnumerable<(Clip c, Note n)> notes)
    {
        var l = notes.Select(x => (a: x.c.Start + x.n.Tick, b: x.c.Start + x.n.End, k: x.n.Key)).OrderBy(x => x.a).ToList(); if (l.Count == 0) return null;
        var at = new List<(int t, int[] keys)>(); foreach (int t in l.Select(x => x.a).Distinct()) at.Add((t, l.Where(x => x.a <= t + 30 && x.b > t + 30).Select(x => x.k).Distinct().Order().ToArray())); // strummed notes belong together
        at.RemoveAll(x => x.keys.Length == 0); for (int i = at.Count - 2; i >= 0; i--) if (at[i + 1].t - at[i].t < 60) { at[i] = (at[i].t, at[i + 1].keys); at.RemoveAt(i + 1); }
        return t => { var k = at[0].keys; foreach (var x in at) if (x.t <= t) k = x.keys; return k; };
    }

    // ---------------------------------------------------------------- writing notes
    static int Vel(char c) => c switch { 'X' => 118, 'x' => 100, 'o' => 80, 's' => 60, 'g' => 38, _ => 0 };
    /// <summary>Notes of a drum pattern from start to end, in song ticks. A fill replaces the last bar's second half.</summary>
    public static List<Note> Drums(Pattern p, TimeMap map, int start, int end, Pattern? fill = null)
    {
        var r = new List<Note>(); int bar = 0;
        for (int t = start; t < end; t = map.NextBar(t), bar++)
        {
            int e = Math.Min(end, map.NextBar(t)); bool last = fill != null && e >= end; int cut = last ? t + (e - t) / 2 : e; Put(p, t, t, cut, bar); if (last) Put(fill!, t, cut, e, 0);
        }
        void Put(Pattern q, int origin, int a, int b, int n)
        {
            int step = Project.Ppq * 4 / q.Steps;
            foreach (var line in q.Text.Split('\n')) { var s = line[3..].Split('|'); var x = s[n % s.Length]; for (int i = 0; origin + i * step < b; i++) { int v = Vel(x[i % x.Length]); if (v > 0 && origin + i * step >= a) r.Add(new(origin + i * step, Math.Min(step, Project.Ppq / 8), Keys[line[..2]], v)); } }
        }
        return r;
    }

    /// <summary>Notes of a pattern of chord tones from start to end. keys: the notes to use as they are; else chords, set in a comfortable range.</summary>
    public static List<Note> Tonal(Pattern p, TimeMap map, int start, int end, Func<int, Harmony>? chords, Func<int, int[]>? keys = null)
    {
        var r = new List<Note>(); int step = Project.Ppq * 4 / p.Steps; var words = p.Text.Split(' ');
        int[] Low(int t) // root position: arpeggios and basses
        {
            if (keys != null) { var k = keys(t); if (!p.Bass) return k; int d = 0; while (k[0] - d >= 41) d += 12; return k.Select(x => x - d).ToArray(); }
            var h = chords!(t); int b = p.Bass ? 28 : 55; b += ((h.Root - b) % 12 + 12) % 12; return h.Steps.Select(s => b + s).ToArray();
        }
        int[] Close(int t) { if (keys != null) return keys(t); var h = chords!(t); return h.Steps.Select(s => { int pc = (h.Root + s) % 12; return 55 + ((pc - 55) % 12 + 12) % 12; }).Order().ToArray(); } // neighbouring chords stay close
        for (int t0 = start; t0 < end; t0 = map.NextBar(t0))
        {
            int e = Math.Min(end, map.NextBar(t0)), n = Math.Max(1, (e - t0 + step - 1) / step); var open = new List<Note>();
            for (int i = 0; i < n; i++)
            {
                var w = words[i % words.Length]; int t = t0 + i * step, len = Math.Min(step, e - t); if (w == "=") { foreach (var o in open) o.Len += len; continue; }
                open.Clear(); if (w == ".") continue;
                string tail = new([.. w.Where(c => "!',~".Contains(c))]); int vel = tail.Contains('!') ? 112 : tail.Contains('\'') ? 76 : 96, dur = tail.Contains(',') ? Math.Max(60, len / 2) : len; var x = tail.Contains('~') ? new Nuance { Glide = 50 } : default;
                foreach (var part in w.Split('&'))
                {
                    int oct = (part.Count(c => c == '+') - part.Count(c => c == '-')) * 12; char c0 = part[0];
                    if (c0 == '*') { foreach (int k in Close(t)) Add(k + oct); continue; }
                    if (c0 == '>') { int nx = Low(t0 + (e - t0))[0], cur = Low(t)[0]; Add(nx + (nx > cur ? -1 : 1)); continue; }
                    var ks = Low(t); int d = int.Parse(new string([.. part.TakeWhile(char.IsDigit)])); Add(ks[d % ks.Length] + d / ks.Length * 12 + oct);
                }
                void Add(int k) { while (k > 127) k -= 12; if (r.Exists(q => q.Tick == t && q.Key == k)) return; var o = new Note(t, dur, k, vel) { X = x }; r.Add(o); open.Add(o); }
            }
        }
        return r;
    }
}

/// <summary>Trying patterns on the selected track: each one replaces the one before, until it is kept or taken back.</summary>
public sealed class PatternTry
{
    readonly Editor e; readonly Track t; readonly byte[] was; readonly (bool on, int a, int b) loop; readonly int pos; readonly List<(int tick, int key)> chosen; readonly Func<int, int[]>? keys; readonly Func<int, Harmony>? chosenChords; bool started, any;
    public int Start { get; } public int Bars; public int Source; public int Prog; public bool Fill; public Pattern? Now { get; private set; }
    public bool HasSelection => keys != null; public bool HasSong { get; }
    /// <summary>at: where to begin; -1: at the selected notes, the selected clip, or the play position</summary>
    public PatternTry(Editor e, int at = -1)
    {
        this.e = e; e.Commit(); t = e.Sel!; was = Project.TrackBytes(t); loop = (e.P.Loop, e.P.LoopStart, e.P.LoopEnd); pos = e.Seq.Position; var sel = e.Selected().ToList(); chosen = sel.Select(x => (Editor.Abs(x.c, x.n), x.n.Key)).ToList();
        if (at < 0 && t.Drum == 0 && sel.Count > 1) { keys = Patterns.FromNotes(sel); chosenChords = Patterns.HarmonyOf(sel.Select(x => (Editor.Abs(x.c, x.n), Editor.Abs(x.c, x.n) + x.n.Len, x.n.Key, x.n.Vel)), e.Map); } var clip = e.Clips.FirstOrDefault(t.Clips.Contains); Bars = 4;
        int end = -1; if (at >= 0) Start = e.Map.BarStart(at); else if (keys != null) { Start = e.Map.BarStart(chosen.Min(x => x.tick)); end = sel.Max(x => Editor.Abs(x.c, x.n) + x.n.Len); } else if (clip != null) { Start = e.Map.BarStart(clip.Start); end = clip.End; } else Start = e.Map.BarStart(pos);
        if (end > 0) { Bars = 0; for (int k = Start; k < end; k = e.Map.NextBar(k)) Bars++; Bars = Math.Clamp(Bars, 1, 64); }
        HasSong = t.Drum == 0 && Patterns.FromSong(e.P, e.Map, t, Start, EndOf(8)) != null; Source = HasSelection ? 0 : HasSong ? 1 : 2;
    }
    public int EndOf(int bars) { int k = Start; for (int i = 0; i < bars; i++) k = e.Map.NextBar(k); return k; }
    public int End => EndOf(Bars);
    Func<int, Harmony> Chords() => (Source == 1 ? Patterns.FromSong(e.P, e.Map, t, Start, End) : null) ?? Patterns.Progression(e.P, e.Map, Prog, Start);
    /// <summary>Names of the chords in use, for showing</summary>
    public string ChordNames() { if (t.Drum > 0) return ""; if (Source == 0 && keys != null) return "選んだ音の和音をそのまま使います"; var f = Chords(); var l = new List<string>(); for (int k = Start; k < End && l.Count < 24; k = e.Map.NextBar(k)) { int m = k + e.Map.BarLenAt(k) / 2; string a = f(k).Name, b = f(m).Name; l.Add(a == b ? a : a + " " + b); } return string.Join(" | ", l); }
    public void Use(Pattern p, bool play = true)
    {
        Now = p; any = true; Restore(); int end = End; var fill = Fill && p.Group != "フィル" ? Patterns.All.First(x => x.Group == "フィル") : null; bool own = Source == 0 && keys != null;
        List<Note> l;
        if (p.Mine is { } m)
        {
            l = m.Play(e.P, e.Map, Start, end, m.Drum ? null : own ? chosenChords : Chords());
            if (fill != null) { int b = e.Map.BarStart(end - 1), half = b + (end - b) / 2; l.RemoveAll(n => n.Tick >= half); l.AddRange(Patterns.Drums(fill, e.Map, b, end).Where(n => n.Tick >= half)); }
        }
        else l = p.Drum ? Patterns.Drums(p, e.Map, Start, end, fill) : Patterns.Tonal(p, e.Map, Start, end, own ? null : Chords(), own ? keys : null);
        var old = chosen.ToHashSet(); foreach (var c in t.Clips) c.Notes.RemoveAll(n => c.Sounds(n) && c.Start + n.Tick >= Start && c.Start + n.Tick < end && (!own || old.Contains((c.Start + n.Tick, n.Key))));
        foreach (var n in l) e.Notes.Add(e.AddNote(t, n.Tick, n.Len, n.Key, n.Vel, n.X)); e.Settle(e.Notes.ToHashSet()); e.Select(t);
        if (play) { e.P.Loop = true; e.P.LoopStart = Start; e.P.LoopEnd = end; } e.Touch();
        if (play && !e.Seq.Recording && !e.Seq.Playing) { e.Seq.Locate(Start); e.Play(); started = true; }
    }
    void Restore() { e.Notes.Clear(); foreach (var c in t.Clips) e.Clips.Remove(c); t.Clips = Project.TrackFrom(was).Clips; }
    /// <summary>Done: one undo step, or everything as it was</summary>
    public void Finish(bool keep)
    {
        (e.P.Loop, e.P.LoopStart, e.P.LoopEnd) = loop; if (!keep && any) Restore();
        if (started) { e.Stop(); e.Seq.Locate(pos); } e.Commit();
    }
}
