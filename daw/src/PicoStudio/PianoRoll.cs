using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PicoStudio;

/// <summary>The notes of one track, with a lane for strength or a curve below. No tools to switch: what a drag does depends on what is under the pointer.</summary>
public sealed class PianoRoll : TimeView
{
    static readonly (int id, string name)[] Lanes = [(-1, "強さ"), (11, "音量の動き"), (1, "ビブラート"), (200, "ピッチ"), (74, "明るさ"), (10, "左右"), (64, "ペダル")];
    static readonly (int id, string name)[] More = [(7, "音量"), (71, "響き（共振）"), (91, "残響"), (93, "コーラス"), (94, "ディレイ"), (201, "鍵盤の押し込み"), (5, "ポルタメント時間"), (65, "ポルタメント"), (66, "ソステヌート"), (67, "ソフトペダル"), (73, "立ち上がり"), (72, "余韻"), (75, "減衰"), (76, "ビブラート速さ"), (77, "ビブラート深さ"), (78, "ビブラート遅れ")];
    public int Lane = -1; double laneWant = 104; double laneH => Math.Min(laneWant, Math.Max(40, laneWant > 104 ? H - 160 : H * .32)); const double TabH = 24;
    readonly Dictionary<bool, (double row, double sy)> views = new() { [false] = (13, -1), [true] = (18, 0) };
    double rowH = 13, sy = -1; bool drum; int[] rows = [], rowOf = new int[128]; int shownTrack = -1; readonly Slim vbar = new(true);
    public bool Ghosts = true;
    protected override double Left => drum ? 158 : 74;
    double Top => RulerH; double Bottom => Math.Max(Top + 20, H - laneH - TabH); double LaneTop => Bottom + TabH;

    enum Mode { None, Draw, Move, Resize, Marquee, Erase, Key, LaneDraw, LaneErase, LaneLine, Pan, Split, Paint }
    Mode mode; Point p0, cur; bool moved; readonly List<(Note n, int tick, int key, int len, Clip c)> orig = []; Note? grab; Rect mark; int lastKey = -1, laneT, laneV; double sx0, sy0; bool copied; HashSet<Note> before = [];

    public PianoRoll(Editor e, MainWindow w) : base(e, w)
    {
        ColumnDefinitions.Add(new()); ColumnDefinitions.Add(new() { Width = GridLength.Auto }); SetColumn(vbar, 1); Children.Add(vbar);
        vbar.Range = () => (sy, Bottom - Top, rows.Length * rowH); vbar.Scroll = v => { sy = v; ScrollY(0); }; Px = 0.09; double was = 0; Main.SizeChanged += (_, _) => { double now = Bottom - Top; if (was > 0 && sy >= 0) sy = Math.Max(0, sy + (was - now) / 2); was = now; };
    }
    protected override void OnRedraw() => vbar.InvalidateVisual();

    void Layout()
    {
        bool d = E.Sel?.Drum > 0;
        if (d != drum) { views[drum] = (rowH, sy); drum = d; (rowH, sy) = views[drum]; }
        if (drum)
        {
            var used = E.Sel!.Clips.SelectMany(c => c.Notes).Select(n => n.Key).ToHashSet(); int prog = E.Sel.Prog;
            rows = Enumerable.Range(0, 128).Reverse().Where(k => used.Contains(k) || Tones.HasDrum(prog, k)).ToArray();
        }
        else if (rows.Length != 128) rows = Enumerable.Range(0, 128).Reverse().ToArray();
        Array.Fill(rowOf, -1); for (int i = 0; i < rows.Length; i++) rowOf[rows[i]] = i;
        if (shownTrack != E.SelId || sy < 0)
        {
            shownTrack = E.SelId; var l = E.Sel?.Clips.SelectMany(c => c.Notes).Select(n => rowOf[n.Key]).Where(r => r >= 0).Order().ToList();
            double mid = l is { Count: > 0 } ? (l[l.Count / 20] + l[l.Count - 1 - l.Count / 20]) / 2.0 : drum ? rows.Length * .75 : 62; if (Bottom - Top > 30) { sy = Math.Max(0, mid * rowH - (Bottom - Top) / 2); if (drum && l is { Count: > 0 }) sy = Math.Max(sy, (l[^1] + 1.5) * rowH - (Bottom - Top)); } // the bass drum, the lowest row, stays in view
        }
        sy = Math.Clamp(sy, 0, Math.Max(0, rows.Length * rowH - (Bottom - Top)));
    }
    /// <summary>Look at the notes of the track again, after another song was opened</summary>
    public void Recenter() => shownTrack = -1;
    double KeyY(int k) => Top + rowOf[k] * rowH - sy;
    int KeyAt(double y) { int i = (int)Math.Floor((y - Top + sy) / rowH); return rows.Length == 0 ? 60 : rows[Math.Clamp(i, 0, rows.Length - 1)]; }
    public Rect RectOf(Clip c, Note n) => new(X(c.Start + n.Tick), KeyY(n.Key), Math.Max(3, n.Len * Px), rowH); // for tests too
    public Point PointAt(int tick, int key) => new(X(tick), KeyY(key) + rowH / 2);
    public (double top, double height) LaneArea => (LaneTop, laneH);

    protected override void Paint(DrawingContext d, double w, double h)
    {
        Layout(); var t = E.Sel; d.DrawRectangle(Theme.Bg, null, new(0, 0, w, h)); if (t == null) { Theme.Put(d, "トラックがありません。上の「＋トラック」で作れます。", w / 2, h / 2, 15, Theme.Sub, a: .5); return; }
        double gw = Math.Max(0, w - Left);
        d.PushClip(new RectangleGeometry(new(0, Top, w, Bottom - Top))); d.DrawRectangle(Theme.Paper, null, new(Left, Top, gw, Bottom - Top));
        bool scale = !drum && E.P.Scale > 0;
        for (int i = Math.Max(0, (int)(sy / rowH)); i < rows.Length; i++)
        {
            double y = Math.Round(Top + i * rowH - sy), y2 = Math.Round(Top + (i + 1) * rowH - sy); if (y > Bottom) break; int k = rows[i];
            if (drum ? i % 2 == 1 : scale ? !Tones.InScale(E.P, k) : Tones.Black(k)) d.DrawRectangle(scale ? Theme.Pale : Theme.Dark, null, new(Left, y, gw, y2 - y));
            if (!drum && (scale ? k % 12 == E.P.ScaleRoot : k % 12 == 0)) d.DrawRectangle(Theme.LineC, null, new(Left, y2 - 1, gw, 1));
        }
        // time outside the clips is slightly darker: notes written there make the clip grow
        double x0 = Left; foreach (var c in t.Clips.OrderBy(c => c.Start)) { double a = Math.Clamp(X(c.Start), Left, w), b = Math.Clamp(X(c.End), Left, w); if (a > x0) d.DrawRectangle(Theme.Shade, null, new(x0, Top, a - x0, Bottom - Top)); x0 = Math.Max(x0, b); }
        if (x0 < w && t.Clips.Count > 0) d.DrawRectangle(Theme.Shade, null, new(x0, Top, w - x0, Bottom - Top));
        d.PushClip(new RectangleGeometry(new(Left, Top, gw, h)));
        Lines((tk, k) => d.DrawRectangle(k == 2 ? Theme.Rule : k == 1 ? Theme.LineC : Theme.Pale, null, new(Math.Round(X(tk)), Top, 1, Bottom - Top)), true);
        if (Ghosts && !drum) foreach (var o in E.P.Tracks) if (o != t && o.Drum == 0 && !o.Mute) foreach (var c in o.Clips) { if (X(c.End) < Left || X(c.Start) > w) continue; foreach (var n in c.Notes) if (c.Sounds(n)) { var r = RectOf(c, n); if (r.Right > Left && r.X < w) d.DrawRectangle(Theme.Ghost, null, new(r.X, r.Y + rowH * .25, Math.Max(2, r.Width - 1), Math.Max(2, rowH * .5))); } }
        foreach (var c in t.Clips) foreach (var n in c.Notes) if (!E.Notes.Contains(n) && c.Sounds(n)) DrawNote(d, t, c, n, false);
        foreach (var c in t.Clips) foreach (var n in c.Notes) if (E.Notes.Contains(n)) DrawNote(d, t, c, n, true);
        if (t.Clips.Count == 0) Theme.Put(d, drum ? "クリックで打つ。横にドラッグすると連打になります。" : "クリックで音を置く。横にドラッグすると長くなります。", Left + gw / 2, (Top + Bottom) / 2, 15, Theme.Off, a: .5);
        d.Pop(); Keys(d, t); d.Pop(); Ruler(d); d.DrawRectangle(Theme.Bg, null, new(0, 0, Left, RulerH - 1)); Theme.Put(d, drum ? "打楽器" : "鍵盤", 10, 15, 12, Theme.Sub);
        LanePaint(d, t, w, h); d.DrawRectangle(Theme.Ink, null, new(Left - 1, Top, 1, Bottom - Top)); d.DrawRectangle(Theme.Ink, null, new(Left - 1, LaneTop, 1, laneH));
    }
    void Keys(DrawingContext d, Track t)
    {
        d.DrawRectangle(Theme.White, null, new(0, Top, Left, Bottom - Top));
        for (int i = Math.Max(0, (int)(sy / rowH)); i < rows.Length; i++)
        {
            double y = Math.Round(Top + i * rowH - sy), y2 = Math.Round(Top + (i + 1) * rowH - sy); if (y > Bottom) break; int k = rows[i];
            if (drum) { d.DrawRectangle(Theme.Pale, null, new(0, y2 - 1, Left, 1)); if (rowH >= 11) Theme.Put(d, Tones.DrumName(t.Prog, k), 8, (y + y2) / 2, 12, Tones.HasDrum(t.Prog, k) ? Theme.Ink : Theme.Off, max: Left - 14); continue; }
            if (Tones.Black(k)) d.DrawRectangle(Theme.BlackKey, null, new(0, y, 44, y2 - y)); if (k % 12 is 0 or 5) d.DrawRectangle(Theme.Rule, null, new(0, y2 - 1, Left, 1)); if (k % 12 == 0) Theme.Put(d, Tones.KeyName(k), Left - 6, y2 - 7, 11, Theme.Sub, a: 1);
        }
    }
    void DrawNote(DrawingContext d, Track t, Clip c, Note n, bool sel)
    {
        if (rowOf[n.Key] < 0) return; var r = RectOf(c, n); if (r.Right < Left || r.X > W || r.Bottom < Top || r.Y > Bottom) return;
        double x = Math.Round(r.X), y = Math.Round(r.Y), w = Math.Max(3, Math.Round(r.Right) - x - 1), h = Math.Round(r.Bottom) - y - (rowH > 8 ? 1 : 0); var fill = Theme.Vel(t.Color, n.Vel);
        if (drum) w = Math.Min(w, Math.Max(5, Math.Max(rowH - 4, E.Grid * Px - 2)));
        bool shaped = n.X.Dyn != 0 || n.X.Swell > 0;
        if (shaped && h >= 6 && w > 8 && !drum)
        {
            d.DrawRectangle(Theme.Vel(t.Color, 20), null, new(x, y, w, h)); var g = new StreamGeometry(); double cy = y + h / 2; const int N = 16;
            double Lv(double v) => Math.Max(.12, (1 - Math.Abs(n.X.Dyn) / 110.0 * (n.X.Dyn > 0 ? 1 - v : v)) * (1 - n.X.Swell / 120.0 * (1 - Math.Sin(Math.PI * (.08 + v * .84)))));
            using (var q = g.Open()) { q.BeginFigure(new(x, cy - h / 2 * Lv(0)), true, true); for (int i = 1; i <= N; i++) q.LineTo(new(x + w * i / N, cy - h / 2 * Lv(i / (double)N)), false, false); for (int i = N; i >= 0; i--) q.LineTo(new(x + w * i / N, cy + h / 2 * Lv(i / (double)N)), false, false); }
            g.Freeze(); d.DrawGeometry(fill, null, g);
        }
        else d.DrawRectangle(fill, null, new(x, y, w, h));
        if (!drum && (n.X.Vib | n.X.In | n.X.Fall | n.X.Glide) != 0 && h >= 7 && w > 10)
        {
            var g = new StreamGeometry(); double cy = y + h / 2, amp = h * .36; double ti = Math.Min(180, n.Len * .6) * Px, tf = Math.Min(Project.Ppq / 2, n.Len / 2) * Px;
            using (var q = g.Open())
                for (double u = 2; u < w - 1; u += 1.5)
                {
                    double v = n.X.Vib / 100.0 * amp * Math.Clamp((u - w * .25) / (w * .3), 0, 1) * Math.Sin(u * .75);
                    if (n.X.In > 0) v += amp * n.X.In / 100 * Math.Clamp(1 - u / Math.Max(4, ti), 0, 1); if (n.X.Fall > 0) v += amp * n.X.Fall / 100 * Math.Clamp((u - (w - tf)) / Math.Max(1, tf), 0, 1);
                    if (u == 2) q.BeginFigure(new(x + u, cy + v), false, false); else q.LineTo(new(x + u, cy + v), true, false);
                }
            g.Freeze(); d.DrawGeometry(null, n.Vel > 60 ? Theme.WhitePen : Theme.InkPen, g); if (n.X.Glide > 0) d.DrawLine(Theme.InkPen2, new(x - 7, cy + h * .4), new(x + 2, cy - h * .2));
        }
        if (sel) Theme.Box(d, new(x - 1, y - 1, w + 2, h + 2), null, Theme.InkPen2);
        if (!drum && rowH >= 15 && w > 34 && (n.X.Vib | n.X.In | n.X.Fall) == 0) Theme.Put(d, Tones.KeyName(n.Key), x + 4, y + h / 2, 11, n.Vel > 70 ? Theme.White : Theme.Ink);
    }

    // ---------------------------------------------------------------- lane
    double LaneY(int v) => LaneTop + 6 + (laneH - 10) * (1 - v / (double)(Lane < 0 ? 127 : Editor.LaneMax(Lane)));
    int LaneVal(double y) { int m = Lane < 0 ? 127 : Editor.LaneMax(Lane); int v = (int)Math.Round((1 - (y - LaneTop - 6) / (laneH - 10)) * m); if (Lane is 200 && Math.Abs(v - 8192) < 500 || Lane is 10 && Math.Abs(v - 64) < 3) v = Lane == 200 ? 8192 : 64; return Math.Clamp(v, Lane < 0 ? 1 : 0, m); }
    readonly List<(Rect r, Action a, string hint)> tabs = [];
    void LanePaint(DrawingContext d, Track t, double w, double h)
    {
        d.DrawRectangle(Theme.Bg, null, new(0, Bottom, w, TabH + laneH)); d.DrawRectangle(Theme.Ink, null, new(0, Bottom, w, 1)); tabs.Clear(); double x = 8;
        var have = t.Clips.SelectMany(c => c.Evs).Select(e => e.St == 0xE0 ? 200 : e.St == 0xD0 ? 201 : e.St == 0xB0 ? e.A : -2).ToHashSet();
        void Tab(string s, bool on, Action a, string hint, bool dot = false) { double tw = Theme.Text(s, 12.5).Width + (dot ? 24 : 16); var r = new Rect(x, Bottom + 3, tw, TabH - 5); if (on) d.DrawRectangle(Theme.Ink, null, r); Theme.Put(d, s, x + 8, r.Y + r.Height / 2, 12.5, on ? Theme.White : Theme.Ink); if (dot) d.DrawRectangle(on ? Theme.White : Theme.Of(t), null, new(r.Right - 11, r.Y + r.Height / 2 - 2, 5, 5)); tabs.Add((r, a, hint)); x += tw + 2; }
        foreach (var (id, name) in Lanes) Tab(name, Lane == id, () => { Lane = id; Redraw(); }, "", have.Contains(id));
        var other = More.FirstOrDefault(m => m.id == Lane); Tab((other.name ?? "その他") + " ▾", other.name != null, () => Pop.Menu(More.Select(m => new Item(m.name, () => { Lane = m.id; Redraw(); }, Check: have.Contains(m.id))), Main, new(300, Bottom - 60)), "", other.name == null && More.Any(m => have.Contains(m.id)));
        if (Lane >= 0) { x = Math.Max(x + 20, w - 38 - Theme.Text("なめらかにする", 12.5).Width - Theme.Text("カーブを消す", 12.5).Width); Tab("なめらかにする", false, () => { var (a, b) = LaneRange(); E.SmoothLane(t, Lane, a, b); E.Commit(); }, "選んだ音の範囲（なければ全体）のカーブをならす"); Tab("カーブを消す", false, () => { var (a, b) = LaneRange(); E.ClearLane(t, Lane, a, b); E.Commit(); }, "選んだ音の範囲（なければ全体）のカーブを消す"); }
        d.DrawRectangle(Theme.White, null, new(Left, LaneTop, Math.Max(0, w - Left), laneH)); d.DrawRectangle(Theme.EdgePen.Brush, null, new(0, LaneTop, w, 1));
        Theme.Put(d, Lane == 200 ? "+" : Lane == 10 ? "右" : "強", Left - 8, LaneTop + 12, 11, Theme.Sub, a: 1); Theme.Put(d, Lane == 200 ? "−" : Lane == 10 ? "左" : "弱", Left - 8, h - 10, 11, Theme.Sub, a: 1);
        d.PushClip(new RectangleGeometry(new(Left, LaneTop + 1, Math.Max(0, w - Left), laneH)));
        Lines((tk, k) => { if (k > 0) d.DrawRectangle(k == 2 ? Theme.LineC : Theme.Dark, null, new(Math.Round(X(tk)), LaneTop, 1, laneH)); }, false);
        if (Lane < 0)
        {
            bool any = E.Notes.Count > 0;
            foreach (var c in t.Clips) foreach (var n in c.Notes)
                {
                    if (!c.Sounds(n)) continue; double nx = Math.Round(X(c.Start + n.Tick)); if (nx < Left - 8 || nx > w) continue; double y = LaneY(n.Vel); bool on = !any || E.Notes.Contains(n);
                    d.DrawRectangle(on ? Theme.Of(t) : Theme.Rule, null, new(nx, y, 3, h - y)); d.DrawRectangle(on ? Theme.Of(t) : Theme.Rule, null, new(nx, y - 2, 8, 4));
                }
        }
        else
        {
            var pts = t.Clips.SelectMany(c => c.Evs.Where(e => e.Tick >= 0 && e.Tick < c.Len && Editor.InLane(e, Lane)).Select(e => (t: c.Start + e.Tick, v: Editor.LaneValue(e, Lane)))).OrderBy(p => p.t).ToList(); int rest = Editor.LaneRest(t, Lane); double zero = Lane is 200 ? LaneY(8192) : Lane == 10 ? LaneY(64) : h;
            d.DrawRectangle(Theme.Pale, null, new(Left, zero, w, 1)); double px = Left; int v = rest; bool drawn = false; var fill = Theme.Vel(t.Color, 60);
            void Seg(double to) { double a = Math.Max(px, Left), b = Math.Min(to, w); if (b > a) { double y = LaneY(v); if (drawn) d.DrawRectangle(fill, null, new(a, Math.Min(y, zero), b - a, Math.Abs(zero - y))); d.DrawRectangle(drawn ? Theme.Of(t) : Theme.Rule, null, new(a, y - 1, b - a, 2)); } px = to; }
            foreach (var p in pts) { double nx = X(p.t); if (nx > w) break; Seg(nx); v = p.v; drawn = true; } Seg(w);
            if (generated) // what the nuances of the notes add
            {
                double gx = -1; int gv = rest; foreach (var e in Flat(t)) { if (!Editor.InLane(e, Lane)) continue; double nx = X(e.Tick); if (gx >= 0 && nx > Left && gx < w) d.DrawRectangle(Theme.Ink, null, new(Math.Max(Left, gx), LaneY(gv), Math.Max(1, nx - Math.Max(Left, gx)), 1)); gx = nx; gv = Editor.LaneValue(e, Lane); if (nx > w) break; }
            }
            if (pts.Count == 0) Theme.Put(d, "ここをなぞるとカーブが描けます　Shift+ドラッグ: 直線", Left + 16, LaneTop + 16, 12, Theme.Off);
        }
        d.Pop();
    }
    bool generated => E.Sel is { Drum: 0 } t && Lane is 1 or 11 or 200 && (E.Sel.Auto > 0 || E.Sel.Clips.Exists(c => c.Notes.Exists(n => n.X.Any)));
    (Sequence? s, List<Ev> l) flat; List<Ev> Flat(Track t) { if (flat.s != E.Seq.Current) flat = (E.Seq.Current, Sequence.Flatten(t)); return flat.l; }
    (int, int) LaneRange() { var l = E.Selected().ToList(); return l.Count == 0 ? (0, int.MaxValue / 2) : (l.Min(x => Editor.Abs(x.c, x.n)), l.Max(x => x.c.Start + x.n.End)); }

    // ---------------------------------------------------------------- overlay
    readonly HashSet<int> lit = [];
    protected override void PaintOver(DrawingContext d)
    {
        if (E.Sel is not { } t) return; d.PushClip(new RectangleGeometry(new(0, Top, W, Math.Max(0, Bottom - Top)))); lit.Clear();
        foreach (var (track, key) in E.Seq.Sounding()) if (track == t.Id) lit.Add(key); foreach (int k in E.Held.Keys) lit.Add(k); foreach (int k in E.Previewed(t)) lit.Add(k);
        foreach (int k in lit) if (rowOf[k] >= 0) { double y = Math.Round(KeyY(k)), y2 = Math.Round(KeyY(k) + rowH); d.DrawRectangle(Theme.Of(t), null, drum ? new(Left - 12, y, 10, y2 - y) : new(0, y, Left - 1, y2 - y)); }
        if (E.Seq.Recording) { int now = E.Seq.Position; d.PushClip(new RectangleGeometry(new(Left, Top, Math.Max(0, W - Left), H))); foreach (var (k, h) in E.Held) if (h.tick >= 0 && rowOf[k] >= 0) d.DrawRectangle(Theme.Red, null, new(X(h.tick), KeyY(k), Math.Max(3, (now - h.tick) * Px), rowH - 1)); d.Pop(); }
        if (mode == Mode.Marquee && moved) d.DrawRectangle(Theme.Sel, Theme.InkPen, mark); d.Pop();
        d.PushClip(new GeometryGroup { FillRule = FillRule.Nonzero, Children = { new RectangleGeometry(new(0, 0, W, Bottom)), new RectangleGeometry(new(0, LaneTop, W, laneH)) } }); Playhead(d, 6, H); d.Pop(); if (mode == Mode.LaneLine) d.DrawLine(Theme.InkPen2, p0, cur);
    }

    // ---------------------------------------------------------------- pointer
    (Clip c, Note n)? Hit(Point p)
    {
        if (E.Sel is not { } t || p.X < Left || p.Y < Top || p.Y >= Bottom) return null; (Clip, Note)? r = null;
        foreach (var c in t.Clips) foreach (var n in c.Notes) if (c.Sounds(n) && rowOf[n.Key] >= 0) { var q = RectOf(c, n); if (drum) q.Width = Math.Max(q.Width, 8); if (p.X >= q.X - 1 && p.X < q.Right && p.Y >= q.Y && p.Y < q.Bottom && (r == null || E.Notes.Contains(n))) r = (c, n); }
        return r;
    }
    bool OnEdge(Point p, Clip c, Note n) { var r = RectOf(c, n); return !drum && p.X > r.Right - Math.Min(8, r.Width * .35); }
    void Remember() { orig.Clear(); foreach (var (c, n) in E.Selected()) orig.Add((n, n.Tick, n.Key, n.Len, c)); }

    public override void Down(Point p, MouseButton b, ModifierKeys m, int clicks)
    {
        Win.Active = this; if (mode != Mode.None) return; p0 = cur = p; moved = false; copied = false; if (E.Sel is not { } t || RulerDown(p, b)) return;
        if (b == MouseButton.Middle) { mode = Mode.Pan; sx0 = Sx; sy0 = sy; return; }
        if (p.Y >= Bottom && p.Y < LaneTop) { foreach (var x in tabs) if (x.r.Contains(p)) { x.a(); return; } mode = Mode.Split; sy0 = laneH; return; }
        if (p.Y >= LaneTop)
        {
            if (p.X < Left) return; laneT = TickAt(p.X); laneV = LaneVal(p.Y);
            mode = b == MouseButton.Right ? Lane < 0 ? Mode.None : Mode.LaneErase : m.HasFlag(ModifierKeys.Shift) ? Mode.LaneLine : Mode.LaneDraw; if (mode == Mode.LaneDraw) LaneMove(p); return;
        }
        if (p.X < Left) { if (b == MouseButton.Left) { mode = Mode.Key; lastKey = KeyAt(p.Y); E.PlayKey(lastKey, drum ? 110 : Math.Clamp((int)(40 + p.X / Left * 87), 1, 127), true); Over.InvalidateVisual(); } return; }
        var hit = Hit(p); bool multi = m.HasFlag(ModifierKeys.Control) || m.HasFlag(ModifierKeys.Shift);
        if (b == MouseButton.Right)
        {
            if (hit is { } r) { E.DeleteNotes(E.Notes.Contains(r.n) && E.Notes.Count > 1 ? E.Notes.ToList() : [r.n]); mode = Mode.Erase; E.Touch(); } else { mode = Mode.Marquee; mark = new(p, p); before = []; }
            return;
        }
        if (hit is { } g)
        {
            if (multi) { if (!E.Notes.Remove(g.n)) E.Notes.Add(g.n); E.Raise(); return; }
            if (!E.Notes.Contains(g.n)) { E.Notes.Clear(); E.Notes.Add(g.n); }
            mode = OnEdge(p, g.c, g.n) ? Mode.Resize : Mode.Move; grab = g.n; lastKey = g.n.Key; E.LastVel = g.n.Vel; if (!drum) E.LastLen = g.n.Len;
            if (mode == Mode.Move && m.HasFlag(ModifierKeys.Alt)) { var l = E.Selected().ToList(); E.Notes.Clear(); foreach (var (c, n) in l) { var q = n.Copy(); c.Notes.Add(q); E.Notes.Add(q); if (n == g.n) grab = q; } copied = true; }
            Remember(); if (!E.Seq.Playing) E.Audition(t, g.n.Key, g.n.Vel); E.Raise(); return;
        }
        if (multi) { mode = Mode.Marquee; mark = new(p, p); before = m.HasFlag(ModifierKeys.Shift) ? [.. E.Notes] : []; return; }
        int tick = E.SnapDown(Math.Max(0, TickAt(p.X))), key = KeyAt(p.Y); E.Notes.Clear();
        if (drum) { mode = Mode.Paint; lastKey = key; laneT = -1; PaintHit(tick); return; }
        bool first = true; foreach (int k in Tones.Chord(E.P, key, E.ChordSize)) { var n = E.AddNote(t, tick, E.LastLen, k, E.LastVel); E.Notes.Add(n); if (first) grab = n; if (!E.Seq.Playing) { if (first) E.Audition(t, k, E.LastVel); else E.AuditionMore(t, k, E.LastVel); } first = false; }
        mode = Mode.Draw; lastKey = key; Remember(); E.Touch();
    }
    void PaintHit(int tick)
    {
        if (tick == laneT || E.Sel is not { } t) return; laneT = tick; if (t.Clips.Exists(c => c.Notes.Exists(n => n.Key == lastKey && c.Start + n.Tick == tick))) return;
        E.Notes.Add(E.AddNote(t, tick, Math.Max(30, E.Grid / 2), lastKey, E.LastVel)); if (!E.Seq.Playing) E.Audition(t, lastKey, E.LastVel); E.Touch();
    }
    public override void Move(Point p, ModifierKeys m)
    {
        var last = cur; cur = p; if (RulerMove(p)) return; if (Math.Abs(p.X - p0.X) + Math.Abs(p.Y - p0.Y) > 3) moved = true; if (E.Sel is not { } t) return;
        double dx = (p.X - p0.X) / Px;
        switch (mode)
        {
            case Mode.None: Hover(p); break;
            case Mode.Pan: Sx = Math.Max(0, sx0 - dx); sy = sy0 + p0.Y - p.Y; ScrollY(0); break;
            case Mode.Split: laneWant = Math.Clamp(sy0 + p0.Y - p.Y, 40, 400); Redraw(); break;
            case Mode.Key: { int k = KeyAt(p.Y); if (k != lastKey) { E.PlayKey(lastKey, 0, false); lastKey = k; E.PlayKey(k, 100, true); Over.InvalidateVisual(); } break; }
            case Mode.Erase: { int n = 1 + (int)((p - last).Length / 4); bool any = false; for (int i = 1; i <= n; i++) if (Hit(last + (p - last) * i / n) is { } h) { E.DeleteNotes([h.n]); any = true; } if (any) E.Touch(); break; } // a fast pointer skips no note
            case Mode.Marquee:
                mark = new(p0, p); if (!moved) break; E.Notes.Clear(); E.Notes.UnionWith(before); foreach (var c in t.Clips) foreach (var n in c.Notes) if (c.Sounds(n) && rowOf[n.Key] >= 0 && mark.IntersectsWith(RectOf(c, n))) E.Notes.Add(n);
                Win.Hint($"{E.Notes.Count}個の音"); Redraw(); break;
            case Mode.Paint: { int a = Math.Max(0, TickAt(last.X)), b = Math.Max(0, TickAt(p.X)), n = 1 + Math.Abs(b - a) * 2 / Math.Max(20, E.Grid); for (int i = 1; i <= n; i++) PaintHit(E.SnapDown(a + (int)((long)(b - a) * i / n))); break; }
            case Mode.Draw:
            {
                int k = KeyAt(p.Y), at = Editor.Abs(orig[0].c, orig[0].n); if (moved && p.X - p0.X > 5) { int end = E.SnapDown(TickAt(p.X)) + (E.Snap ? E.Grid : 0), len = Math.Max(E.Snap ? E.Grid : 20, end - at); foreach (var o in orig) o.n.Len = len; E.LastLen = len; }
                if (k != lastKey) { lastKey = k; var ch = Tones.Chord(E.P, k, E.ChordSize); for (int i = 0; i < orig.Count; i++) orig[i].n.Key = ch[Math.Min(i, ch.Length - 1)]; if (!E.Seq.Playing) { E.Audition(t, k, E.LastVel); foreach (int q in ch.Skip(1)) E.AuditionMore(t, q, E.LastVel); } }
                Win.Hint($"{Tones.KeyName(orig[0].n.Key)}　長さ {LenText(orig[0].n.Len)}"); E.Touch(); break;
            }
            case Mode.Move when moved:
            {
                var g = orig.First(o => o.n == grab); int a = g.c.Start + g.tick, to = m.HasFlag(ModifierKeys.Shift) ? a + (int)dx : a + SnapDelta(a, (int)dx), dt = Math.Max(to - a, -orig.Min(o => o.c.Start + o.tick)), dr = rowOf[KeyAt(p.Y)] - rowOf[KeyAt(p0.Y)];
                dr = Math.Clamp(dr, -orig.Min(o => rowOf[o.key]), rows.Length - 1 - orig.Max(o => rowOf[o.key])); foreach (var o in orig) { o.n.Tick = o.tick + dt; o.n.Key = rows[rowOf[o.key] + dr]; }
                if (grab!.Key != lastKey) { lastKey = grab.Key; if (!E.Seq.Playing) E.Audition(t, lastKey, grab.Vel); } var bar = E.Map.Bar(a + dt); Win.Hint($"{(drum ? Tones.DrumName(t.Prog, lastKey) : Tones.KeyName(lastKey))}　{bar.bar + 1}小節 {bar.beat + 1}拍　Shift: 細かく動かす"); E.Touch(); break;
            }
            case Mode.Resize when moved:
            {
                var g = orig.First(o => o.n == grab); int end = g.c.Start + g.tick + g.len, d = m.HasFlag(ModifierKeys.Shift) || !E.Snap ? (int)dx : E.SnapNear(end + (int)dx) - end; foreach (var o in orig) o.n.Len = Math.Max(E.Snap && !m.HasFlag(ModifierKeys.Shift) ? Math.Min(E.Grid, o.len) : 10, o.len + d);
                E.LastLen = grab!.Len; Win.Hint($"長さ {LenText(grab.Len)}　Shift: 細かく変える"); E.Touch(); break;
            }
            case Mode.LaneDraw: LaneMove(p); break;
            case Mode.LaneLine: Win.Hint(Lane < 0 ? $"強さ {laneV} → {LaneVal(p.Y)}" : "直線"); Over.InvalidateVisual(); break;
            case Mode.LaneErase: E.ClearLane(t, Lane, Math.Min(TickAt(last.X), TickAt(p.X)), Math.Max(TickAt(last.X), TickAt(p.X)) + 20); E.Touch(); break;
        }
    }
    int SnapDelta(int a, int d) { if (!E.Snap) return d; int b = E.SnapNear(a + d) - a, k = (int)Math.Round(d / (double)E.Grid) * E.Grid; return Math.Abs(d) < E.Grid / 2 ? 0 : (a - E.SnapDown(a)) == 0 ? b : k; } // notes off the grid keep their offset
    void LaneMove(Point p)
    {
        if (E.Sel is not { } t) return; int tk = TickAt(p.X), v = LaneVal(p.Y);
        if (Lane < 0) VelLine(laneT, laneV, tk, v, 6 / Px); else E.DrawLane(t, Lane, laneT, laneV, Math.Max(0, tk), v); laneT = tk; laneV = v; Win.Hint(Lane == 200 ? $"{(v - 8192) / 8192.0 * t.BendRange:+0.00;-0.00;0}半音" : Lane == 10 ? ArrangeView.PanText(v) : v.ToString()); E.Touch();
    }
    void VelLine(int t0, int v0, int t1, int v1, double slack)
    {
        if (t1 < t0) (t0, v0, t1, v1) = (t1, v1, t0, v0); bool any = E.Notes.Count > 0;
        foreach (var c in E.Sel!.Clips) foreach (var n in c.Notes) { int a = c.Start + n.Tick; if (!c.Sounds(n) || any && !E.Notes.Contains(n) || a < t0 - slack || a > t1 + slack) continue; double f = t1 == t0 ? 1 : Math.Clamp((a - t0) / (double)(t1 - t0), 0, 1); n.Vel = Math.Clamp((int)Math.Round(v0 + (v1 - v0) * f), 1, 127); E.LastVel = n.Vel; }
    }
    public static string LenText(int len) { double b = len / (double)Project.Ppq; foreach (var (v, s) in new[] { (4.0, "全音符"), (3, "付点2分"), (2, "2分音符"), (1.5, "付点4分"), (1, "4分音符"), (.75, "付点8分"), (.5, "8分音符"), (.25, "16分音符"), (.125, "32分音符"), (1 / 3.0, "8分3連"), (1 / 6.0, "16分3連") }) if (Math.Abs(b - v) < .004) return s; return $"{b:0.##}拍"; }
    void Hover(Point p)
    {
        if (p.Y < Top) { Cursor = Cursors.Arrow; Win.Hint("クリック: 再生位置　ドラッグ: 繰り返し範囲　右クリック: テンポ・拍子・目印"); return; }
        if (p.Y >= Bottom) { bool strip = p.Y < LaneTop; var tab = tabs.FirstOrDefault(x => x.r.Contains(p)); Cursor = strip && tab.a == null ? Cursors.SizeNS : strip || p.X < Left ? Cursors.Arrow : Cursors.Pen; Win.Hint(strip ? tab.hint ?? "ドラッグ: 高さを変える" : Lane < 0 ? "ドラッグ: 強さをなぞる（音を選んでいるときはその音だけ）　Shift+ドラッグ: だんだん強く・弱く" : "ドラッグ: カーブを描く　Shift+ドラッグ: 直線　右ドラッグ: 消す"); return; }
        if (p.X < Left) { Cursor = Cursors.Hand; Win.Hint("クリック: 試し弾き（右側ほど強い）"); return; }
        if (Hit(p) is { } h) { bool edge = OnEdge(p, h.c, h.n); Cursor = edge ? Cursors.SizeWE : Cursors.SizeAll; Win.Hint(edge ? "ドラッグ: 長さ" : $"{(drum ? Tones.DrumName(E.Sel!.Prog, h.n.Key) : Tones.KeyName(h.n.Key))} 強さ{h.n.Vel}　ドラッグ: 移動　Alt+ドラッグ: 複製　右クリック: 消す　上の「表情」で表情付け"); }
        else { Cursor = Cursors.Arrow; Win.Hint((drum ? "クリック: 打つ　横にドラッグ: 連打" : "クリック: 音を置く（そのまま横に: 長さ）") + "　Ctrl+ドラッグか右ドラッグ: まとめて選ぶ　Ctrl+ホイール: 拡大"); }
    }
    public override void Up(Point p, ModifierKeys m)
    {
        if (RulerUp()) return; var md = mode; mode = Mode.None; if (E.Sel is not { } t) return;
        switch (md)
        {
            case Mode.Key: E.PlayKey(lastKey, 0, false); break;
            case Mode.Marquee: if (!moved) E.Notes.Clear(); E.Raise(); break;
            case Mode.Move or Mode.Resize when !moved && !copied: if (E.Notes.Count > 1 && grab != null) { E.Notes.Clear(); E.Notes.Add(grab); } E.Raise(); break;
            case Mode.Draw or Mode.Move or Mode.Resize: E.Settle(E.Notes); E.Commit(); break;
            case Mode.Paint: E.Settle(E.Notes.ToHashSet()); E.Notes.Clear(); E.Commit(); break;
            case Mode.LaneLine: { int tk = Math.Max(0, TickAt(p.X)), v = LaneVal(p.Y); if (Lane < 0) VelLine(laneT, laneV, tk, v, 6 / Px); else E.DrawLane(t, Lane, laneT, laneV, tk, v); E.Commit(); break; }
            case Mode.Erase or Mode.LaneDraw or Mode.LaneErase: E.Commit(); break;
        }
        Redraw();
    }
    protected override void Cancel() { if (mode != Mode.None) Up(cur, 0); }
    protected override void ZoomY(double f, double y) { double k = (y - Top + sy) / rowH; rowH = Math.Clamp(rowH * f, 5, 40); sy = k * rowH - (y - Top); ScrollY(0); }
    protected override void ScrollY(double px) { sy = Math.Clamp(sy + px, 0, Math.Max(0, rows.Length * rowH - (Bottom - Top))); Redraw(); }
}
