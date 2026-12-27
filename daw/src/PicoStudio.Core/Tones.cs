namespace PicoStudio;

/// <summary>Names for the sounds of the Pico synth (GM / GS); the list itself comes from the engine.</summary>
public static class Tones
{
    public readonly record struct Tone(int Bank, int Prog, int Voices, string Name);
    public static readonly string[] Gm = """
        Piano 1|Piano 2|Piano 3|Honky-tonk|E.Piano 1|E.Piano 2|Harpsichord|Clavi|Celesta|Glockenspiel|Music Box|Vibraphone|Marimba|Xylophone|Tubular-bell|Santur|Organ 1|Organ 2|Organ 3|Church Organ|Reed Organ|Accordion|Harmonica|Bandoneon|Nylon Guitar|Steel Guitar|Jazz Guitar|Clean Guitar|Muted Guitar|Overdrive Gt|Distortion Gt|Gt Harmonics|Acoustic Bass|Fingered Bass|Picked Bass|Fretless Bass|Slap Bass 1|Slap Bass 2|Synth Bass 1|Synth Bass 2|Violin|Viola|Cello|Contrabass|Tremolo Str|Pizzicato|Harp|Timpani|Strings|Slow Strings|Syn Strings 1|Syn Strings 2|Choir Aahs|Voice Oohs|Synth Voice|Orchestra Hit|Trumpet|Trombone|Tuba|Muted Trumpet|French Horn|Brass|Synth Brass 1|Synth Brass 2|Soprano Sax|Alto Sax|Tenor Sax|Baritone Sax|Oboe|English Horn|Bassoon|Clarinet|Piccolo|Flute|Recorder|Pan Flute|Bottle Blow|Shakuhachi|Whistle|Ocarina|Square Wave|Saw Wave|Syn Calliope|Chiffer Lead|Charang|Solo Vox|5th Saw|Bass & Lead|Fantasia|Warm Pad|Polysynth|Space Voice|Bowed Glass|Metal Pad|Halo Pad|Sweep Pad|Ice Rain|Soundtrack|Crystal|Atmosphere|Brightness|Goblin|Echo Drops|Star Theme|Sitar|Banjo|Shamisen|Koto|Kalimba|Bagpipe|Fiddle|Shanai|Tinkle Bell|Agogo|Steel Drums|Woodblock|Taiko|Melo. Tom|Synth Drum|Reverse Cym.|Gt FretNoise|Breath Noise|Seashore|Bird|Telephone|Helicopter|Applause|Gun Shot
        """.Trim().Split('|');
    public static readonly string[] Families = ["ピアノ", "鍵盤打楽器・ベル", "オルガン", "ギター", "ベース", "弦楽器", "合奏・声", "金管", "サックス・木管", "笛", "シンセリード", "シンセパッド", "シンセ効果", "民族楽器", "打楽器", "効果音"];
    public static readonly (int prog, int index, string name)[] Kits = [(0, 0, "Standard"), (8, 1, "Room"), (16, 2, "Power"), (24, 3, "Electronic"), (25, 8, "TR-808"), (32, 4, "Jazz"), (40, 5, "Brush"), (48, 6, "Orchestra"), (56, 7, "SFX")];
    static readonly Dictionary<(int, int), string> Var = new()
    {
        [(8, 0)] = "Piano 1 Wide", [(8, 4)] = "Detuned EP 1", [(16, 4)] = "E.Piano 1 Hard", [(8, 5)] = "Detuned EP 2", [(8, 6)] = "Coupled Hps", [(24, 6)] = "Harpsi. Off", [(8, 14)] = "Church Bell", [(9, 14)] = "Carillon",
        [(8, 16)] = "Detuned Org 1", [(16, 16)] = "60's Organ", [(8, 17)] = "Detuned Org 2", [(8, 19)] = "Church Org 2", [(16, 19)] = "Church Org 3", [(8, 21)] = "Accordion It", [(8, 24)] = "Ukulele", [(16, 24)] = "Nylon Gt Off", [(8, 25)] = "12-str. Guitar", [(16, 25)] = "Mandolin",
        [(8, 26)] = "Hawaiian Gt", [(8, 27)] = "Chorus Guitar", [(8, 28)] = "Funk Guitar", [(16, 28)] = "Funk Guitar 2", [(8, 30)] = "Feedback Gt", [(8, 31)] = "Gt Feedback", [(1, 38)] = "Synth Bass 101", [(8, 38)] = "Acid Bass", [(9, 38)] = "Acid Bass Sqr", [(8, 39)] = "Synth Bass 3", [(16, 39)] = "FM Bass",
        [(8, 40)] = "Slow Violin", [(8, 48)] = "Orchestra", [(8, 50)] = "Syn Strings 3", [(8, 61)] = "Brass 2", [(8, 62)] = "Synth Brass 3", [(8, 63)] = "Synth Brass 4", [(1, 80)] = "Square 50%", [(2, 80)] = "Pulse 25%", [(3, 80)] = "Pulse 12%", [(4, 80)] = "4bit Triangle", [(5, 80)] = "Short Noise", [(6, 80)] = "Chip Pluck", [(8, 80)] = "Sine Wave",
        [(1, 81)] = "Saw", [(8, 81)] = "Triple Saw", [(8, 98)] = "Syn Mallet", [(8, 102)] = "Echo Pan", [(8, 107)] = "Taisho Koto", [(8, 115)] = "Castanets", [(8, 116)] = "Concert BD", [(8, 118)] = "808 Tom",
        [(1, 122)] = "Rain", [(2, 122)] = "Thunder", [(3, 122)] = "Wind", [(5, 122)] = "Bubble", [(1, 124)] = "Telephone 2", [(1, 125)] = "Car Engine", [(5, 125)] = "Siren", [(1, 127)] = "Machine Gun", [(2, 127)] = "Laser Gun", [(3, 127)] = "Explosion",
    };
    public static readonly List<Tone> All = [];
    static readonly HashSet<(int kit, int key)> drums = [];

    static Tones()
    {
        for (int i = 0; i < Engine.Main.ToneCount; i++) { int t = Engine.Main.Tone(i); All.Add(new(t >> 16, t >> 8 & 127, t & 255, NameOf(t >> 16, t >> 8 & 127))); }
        All.Sort((a, b) => a.Prog != b.Prog ? a.Prog - b.Prog : a.Bank - b.Bank);
        for (int i = 0; i < Engine.Main.DrumCount; i++) { int d = Engine.Main.Drum(i); drums.Add((d >> 8, d & 127)); }
    }
    public static string NameOf(int bank, int prog) => bank == 96 ? Gm[prog] + " RM" : Var.TryGetValue((bank, prog), out var s) ? s : bank is 0 or 121 ? Gm[prog] : $"{Gm[prog]} [{bank}]";
    public static string KitName(int prog) { foreach (var k in Kits) if (k.prog == prog) return k.name; return "Standard"; }
    public static string Name(Track t) => t.Drum > 0 ? KitName(t.Prog) + " Kit" : NameOf(t.Bank, t.Prog);
    /// <summary>Does the kit have a sound of its own on this key?</summary>
    public static bool Own(int kitProg, int key) { foreach (var k in Kits) if (k.prog == kitProg) return drums.Contains((k.index, key)); return false; }
    public static bool HasDrum(int kitProg, int key) => drums.Contains((0, key)) || Own(kitProg, key);

    static readonly string[] drumNames = """
        ハイQ|スラップ|スクラッチ押し|スクラッチ引き|スティック|クリック|メトロノーム|メトロノーム鈴|バスドラム 2|バスドラム 1|サイドスティック|スネア 1|手拍子|スネア 2|ロータム 2|ハイハット閉|ロータム 1|ハイハット足|ミッドタム 2|ハイハット開|ミッドタム 1|ハイタム 2|クラッシュ 1|ハイタム 1|ライド 1|チャイナ|ライドベル|タンバリン|スプラッシュ|カウベル|クラッシュ 2|ビブラスラップ|ライド 2|ハイボンゴ|ローボンゴ|ミュートコンガ|ハイコンガ|ローコンガ|ハイティンバレス|ローティンバレス|ハイアゴゴ|ローアゴゴ|カバサ|マラカス|短いホイッスル|長いホイッスル|短いギロ|長いギロ|クラベス|ハイブロック|ローブロック|ミュートクイーカ|クイーカ|ミュートトライアングル|トライアングル|シェイカー|ジングルベル|ベルツリー|カスタネット|ミュートスルド|スルド
        """.Trim().Split('|');
    static readonly Dictionary<int, string> sfx = new() { [39] = "ハイQ", [40] = "スラップ", [47] = "フレットノイズ", [58] = "電話", [68] = "銃声", [69] = "機関銃", [70] = "レーザー", [71] = "爆発", [79] = "雨", [80] = "雷", [81] = "風" };
    public static string DrumName(int kitProg, int key)
    {
        if (kitProg == 56 && sfx.TryGetValue(key, out var s)) return s;
        if (kitProg == 48 && key is >= 41 and <= 53) return "ティンパニ " + KeyName(key);
        return key is >= 27 and <= 87 ? drumNames[key - 27] : KeyName(key);
    }
    static readonly string[] names = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];
    public static string KeyName(int k) => names[k % 12] + (k / 12 - 1);
    public static string PitchClass(int k) => names[k % 12];
    public static bool Black(int k) => (k % 12) is 1 or 3 or 6 or 8 or 10;

    public static readonly (string name, int[] steps)[] Scales =
    [
        ("なし", []), ("メジャー", [0, 2, 4, 5, 7, 9, 11]), ("マイナー", [0, 2, 3, 5, 7, 8, 10]), ("和声的短音階", [0, 2, 3, 5, 7, 8, 11]), ("ドリアン", [0, 2, 3, 5, 7, 9, 10]), ("ミクソリディアン", [0, 2, 4, 5, 7, 9, 10]),
        ("メジャーペンタ", [0, 2, 4, 7, 9]), ("マイナーペンタ", [0, 3, 5, 7, 10]), ("ブルース", [0, 3, 5, 6, 7, 10]), ("沖縄", [0, 4, 5, 7, 11]), ("都節", [0, 1, 5, 7, 8]),
    ];
    public static bool InScale(Project p, int key) => p.Scale == 0 || Array.IndexOf(Scales[p.Scale].steps, ((key - p.ScaleRoot) % 12 + 12) % 12) >= 0;
    /// <summary>Chord on a key: stacked thirds of the scale, or a major chord without one</summary>
    public static int[] Chord(Project p, int key, int size)
    {
        if (size <= 1) return [key];
        var st = Scales[p.Scale == 0 || Scales[p.Scale].steps.Length != 7 ? 1 : p.Scale].steps;
        int root = p.Scale == 0 ? key % 12 : p.ScaleRoot, deg = Array.IndexOf(st, ((key - root) % 12 + 12) % 12);
        if (deg < 0) return size == 3 ? [key, key + 4, key + 7] : [key, key + 4, key + 7, key + 10];
        return Enumerable.Range(0, size).Select(i => { int d = deg + i * 2; return key - st[deg] + st[d % 7] + d / 7 * 12; }).Where(k => k < 128).ToArray();
    }
}
