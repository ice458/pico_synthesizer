using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PicoStudio;

/// <summary>All tracks: sound, volume and position at the left, clips along the time at the right.</summary>
public sealed class ArrangeView : TimeView
{
    public double RowH = 46; double sy; const double HeadW = 372; protected override double Left => HeadW;
    enum Mode { None, Vol, Pan, Reorder, MoveClip, TrimR, TrimL, Marquee, Pan2, Head }
    Mode mode; Point p0; Track? tr; readonly List<(Clip c, Track t, int start, int len)> orig = []; Clip? grabbed; bool moved; Rect mark; double sx0, sy0;

    public ArrangeView(Editor e, MainWindow w) : base(e, w) { Px = 0.022; ClipToBounds = true; }
    double Y(int i) => RulerH + i * RowH - sy; public Point PointAt(int tick, int row) => new(X(tick), Y(row) + RowH / 2);
    int Row(double y) => (int)Math.Floor((y - RulerH + sy) / RowH);
    Track? TrackAt(double y) { int i = Row(y); return y >= RulerH && i >= 0 && i < E.P.Tracks.Count ? E.P.Tracks[i] : null; }
    static Rect MuteR(double y, double h) => new(196, y + h / 2 - 10, 20, 20);
    static Rect SoloR(double y, double h) => new(220, y + h / 2 - 10, 20, 20);
    static Rect VolR(double y, double h) => new(248, y + 8, 76, (h - 20) / 2);
    static Rect PanR(double y, double h) => new(248, y + 12 + (h - 20) / 2, 76, (h - 20) / 2);

    protected override void Paint(DrawingContext d, double w, double h)
    {
        d.DrawRectangle(Theme.Bg, null, new(0, 0, w, h)); int n = E.P.Tracks.Count; bool solo = E.P.Tracks.Exists(t => t.Solo);
        double bottom = Math.Min(h, Y(n)); d.DrawRectangle(Theme.Paper, null, new(HeadW, RulerH, Math.Max(0, w - HeadW), h));
        if (E.Sel != null) d.DrawRectangle(Theme.White, null, new(HeadW, Y(E.P.Tracks.IndexOf(E.Sel)), Math.Max(0, w - HeadW), RowH));
        d.PushClip(new RectangleGeometry(new(HeadW, 0, Math.Max(0, w - HeadW), h)));
        Lines((t, k) => d.DrawRectangle(k == 2 ? Theme.LineC : Theme.Dark, null, new(Math.Round(X(t)), RulerH, 1, h)), false);
        for (int i = 0; i < n; i++)
        {
            double y = Y(i); if (y > h || y + RowH < RulerH) continue; var t = E.P.Tracks[i]; bool quiet = t.Mute || solo && !t.Solo;
            foreach (var c in t.Clips) DrawClip(d, t, c, y, quiet); d.DrawRectangle(Theme.LineC, null, new(HeadW, y + RowH - 1, w, 1));
        }
        if (n == 1 || E.P.End == 0) Theme.Put(d, "ダブルクリックで新しいクリップ。下のピアノロールに書くと、クリップは自動でできます。", HeadW + 16, Math.Min(h - 20, Y(n) + 24), 13, Theme.Off);
        d.Pop();
        for (int i = 0; i < n; i++)
        {
            double y = Y(i); if (y > h || y + RowH < RulerH) continue; var t = E.P.Tracks[i]; bool sel = t == E.Sel, quiet = t.Mute || solo && !t.Solo; Brush ink = quiet ? Theme.Off : Theme.Ink;
            d.DrawRectangle(sel ? Theme.White : Theme.Bg, null, new(0, y, HeadW, RowH)); d.DrawRectangle(quiet ? Theme.Pale : Theme.Of(t), null, new(0, y + 3, 8, RowH - 7));
            Theme.Put(d, (t.Channel + 1).ToString(), 34, y + RowH / 2, 15, ink, a: 1);
            string tone = Tones.Name(t); if (t.Name != "" && RowH >= 36) { Theme.Put(d, t.Name, 44, y + RowH / 2 - 9, 14, ink, sel, max: 146); Theme.Put(d, tone, 44, y + RowH / 2 + 9, 12, quiet ? Theme.Off : Theme.Sub, max: 146); } else Theme.Put(d, t.Name != "" ? t.Name : tone, 44, y + RowH / 2, 15, ink, sel, max: 146);
            void Tog(Rect r, string s, bool on, Brush c) { Theme.Box(d, r, on ? c : Theme.White, on ? null : Theme.EdgePen); Theme.Put(d, s, r.X + r.Width / 2, r.Y + r.Height / 2, 12, on ? Theme.White : Theme.Sub, on, .5); }
            Tog(MuteR(y, RowH), "M", t.Mute, Theme.Ink); Tog(SoloR(y, RowH), "S", t.Solo, Theme.Ch[1]);
            var v = VolR(y, RowH); Theme.Box(d, v, Theme.White, Theme.EdgePen); d.DrawRectangle(quiet ? Theme.Rule : Theme.Of(t), null, new(v.X + 2, v.Y + 2, (v.Width - 4) * t.Get(7) / 127, v.Height - 4));
            var q = PanR(y, RowH); Theme.Box(d, q, Theme.White, Theme.EdgePen); double cx = q.X + q.Width / 2, px = q.X + 2 + (q.Width - 4) * t.Get(10) / 127; d.DrawRectangle(Theme.Sub, null, new(Math.Min(cx, px), q.Y + 2, Math.Max(1, Math.Abs(px - cx)), q.Height - 4)); d.DrawRectangle(Theme.Ink, null, new(Math.Round(cx), q.Y + 1, 1, q.Height - 2));
            d.DrawRectangle(Theme.LineC, null, new(0, y + RowH - 1, HeadW, 1));
        }
        double ay = Y(n) + 8; for (int k = 0; k < 2; k++) { var r = AddR(k); Theme.Box(d, r, Theme.White, Theme.EdgePen); Icons.Draw(d, Icon.Plus, r.X + 16, r.Y + r.Height / 2, Theme.Ink); Theme.Put(d, k == 0 ? "トラック" : "ドラム", r.X + 30, r.Y + r.Height / 2, 13); }
        Ruler(d); d.DrawRectangle(Theme.Bg, null, new(0, 0, HeadW, RulerH - 1)); Theme.Put(d, "CH", 34, 15, 12, Theme.Sub, a: 1); Theme.Put(d, "音色", 44, 15, 12, Theme.Sub); Theme.Put(d, "音量・定位", 248, 15, 12, Theme.Sub); Theme.Put(d, "レベル", 332, 15, 12, Theme.Sub);
        d.DrawRectangle(Theme.Ink, null, new(HeadW - 1, 0, 1, h));
    }
    Rect AddR(int k) => new(12 + k * 104, Y(E.P.Tracks.Count) + 8, 96, 26);

    void DrawClip(DrawingContext d, Track t, Clip c, double y, bool quiet)
    {
        double a = Math.Round(X(c.Start)), b = Math.Round(X(c.End)); if (b < HeadW || a > W) return; bool sel = E.Clips.Contains(c); var r = new Rect(a, y + 3, Math.Max(3, b - a - 1), RowH - 7);
        Theme.Box(d, r, sel ? Theme.Pale : Theme.White, sel ? Theme.InkPen2 : Theme.EdgePen); Brush col = quiet ? Theme.Rule : Theme.Of(t); d.DrawRectangle(col, null, new(r.X + 1, r.Y + 1, r.Width - 2, 3));
        if (c.Notes.Count == 0) return; int lo = 127, hi = 0; foreach (var n in c.Notes) { lo = Math.Min(lo, n.Key); hi = Math.Max(hi, n.Key); }
        while (hi - lo < 14) { if (lo > 0) lo--; hi++; }
        double top = r.Y + 6, rh = (r.Height - 9) / (hi - lo + 1), nh = Math.Max(1.5, rh); double px = -1, py = -1;
        d.PushClip(new RectangleGeometry(new(Math.Max(HeadW, r.X + 1), r.Y, Math.Max(0, r.Width - 2), r.Height)));
        foreach (var n in c.Notes)
        {
            if (!c.Sounds(n)) continue; double x = X(c.Start + n.Tick), e = X(c.Start + Math.Min(n.End, c.Len)); if (e < HeadW || x > W) continue;
            double ny = top + (hi - n.Key) * rh; if (Math.Round(x) == px && ny == py) continue; px = Math.Round(x); py = ny; d.DrawRectangle(col, null, new(x, ny, Math.Max(1.5, e - x - 1), nh));
        }
        d.Pop();
    }
    protected override void PaintOver(DrawingContext d)
    {
        var s = E.Hub.Builtin.State; var pos = 0;
        foreach (var t in E.P.Tracks)
        {
            double y = Y(pos++); if (y > H || y + RowH < RulerH) continue; var r = new Rect(332, y + 8, 32, RowH - 18); d.PushClip(new RectangleGeometry(new(0, RulerH, HeadW, H)));
            Theme.Box(d, r, Theme.White, Theme.EdgePen); double lv = t.Mute ? 0 : MonitorView.Level(s, t.Channel); if (lv > 0) d.DrawRectangle(Theme.Of(t), null, new(r.X + 2, r.Bottom - 2 - (r.Height - 4) * lv, r.Width - 4, (r.Height - 4) * lv)); d.Pop();
        }
        Playhead(d, 6, H); if (mode == Mode.Marquee && moved) d.DrawRectangle(Theme.Sel, Theme.InkPen, mark);
        if (mode == Mode.Reorder && moved) d.DrawRectangle(Theme.Ink, null, new(0, Y(Math.Clamp((int)Math.Round((cur.Y - RulerH + sy) / RowH), 0, E.P.Tracks.Count)) - 1, HeadW, 3));
    }
    Point cur;
    Clip? ClipAt(Point p) { if (p.X < HeadW || TrackAt(p.Y) is not { } t) return null; return t.Clips.Find(c => p.X >= X(c.Start) && p.X < X(c.End)); }

    public override void Down(Point p, MouseButton b, ModifierKeys m, int clicks)
    {
        Win.Active = this; p0 = cur = p; moved = false; if (RulerDown(p, b)) return;
        if (b == MouseButton.Middle) { mode = Mode.Pan2; sx0 = Sx; sy0 = sy; return; }
        if (p.X < HeadW && p.Y >= RulerH)
        {
            for (int k = 0; k < 2; k++) if (AddR(k).Contains(p)) { E.AddTrack(k == 1); if (k == 0) Win.ChooseTone(); return; }
            if ((tr = TrackAt(p.Y)) == null) return; double y = Y(E.P.Tracks.IndexOf(tr)); var t = tr;
            if (b == MouseButton.Right) { E.Select(t); HeadMenu(t, p); return; }
            if (MuteR(y, RowH).Contains(p)) { t.Mute = !t.Mute; E.Commit(); return; }
            if (SoloR(y, RowH).Contains(p)) { if (m.HasFlag(ModifierKeys.Control)) foreach (var o in E.P.Tracks) if (o != t) o.Solo = false; t.Solo = !t.Solo; E.Commit(); return; }
            var v = VolR(y, RowH); var q = PanR(y, RowH);
            if (v.Contains(p)) { mode = Mode.Vol; if (clicks == 2) { E.SetCc(t, 7, 100); return; } Set(p); return; }
            if (q.Contains(p)) { mode = Mode.Pan; if (clicks == 2) { E.SetCc(t, 10, 64); mode = Mode.Head; return; } Set(p); return; }
            E.Select(t); if (clicks == 2) { if (p.X < 190) Rename(t, new(44, y + 4)); return; }
            mode = Mode.Reorder; return;
        }
        if (p.Y < RulerH) return; var c = ClipAt(p); var row = TrackAt(p.Y);
        if (b == MouseButton.Right)
        {
            if (c != null) { if (!E.Clips.Contains(c)) { E.Clips.Clear(); E.Clips.Add(c); } E.Select(row); E.Raise(); ClipMenu(c, p); }
            else if (row != null) Pop.Menu([new("ここに貼り付け", () => E.PasteClips(E.Map.BarStart(TickAt(p.X)), E.P.Tracks.IndexOf(row)), "Ctrl+V"), new("4小節のクリップを作る", () => NewClip(row, p)), new("ここにパターンを入れる…", () => { E.Select(row); Win.Patterns(TickAt(p.X)); })], Main, p);
            return;
        }
        if (c == null)
        {
            if (row != null) E.Select(row); if (clicks == 2 && row != null) { NewClip(row, p); return; }
            if (!m.HasFlag(ModifierKeys.Control) && !m.HasFlag(ModifierKeys.Shift)) E.Clips.Clear(); mode = Mode.Marquee; mark = new(p, p); E.Raise(); return;
        }
        if (m.HasFlag(ModifierKeys.Control) || m.HasFlag(ModifierKeys.Shift)) { if (!E.Clips.Remove(c)) E.Clips.Add(c); E.Raise(); return; }
        if (!E.Clips.Contains(c)) { E.Clips.Clear(); E.Clips.Add(c); }
        E.Select(row); Win.Roll.Reveal(c.Start, c.End); if (clicks == 2) Win.ShowRoll();
        double x0 = X(c.Start), x1 = X(c.End), edge = Math.Min(7, (x1 - x0) / 4); mode = p.X > x1 - edge ? Mode.TrimR : p.X < x0 + edge ? Mode.TrimL : Mode.MoveClip; grabbed = c;
        if (mode == Mode.MoveClip && m.HasFlag(ModifierKeys.Alt))
        {
            var l = E.Clips.ToList(); E.Clips.Clear(); foreach (var o in l) { var n = o.Copy(); E.TrackOf(o)!.Clips.Add(n); E.Clips.Add(n); if (o == c) grabbed = n; }
            copied = true;
        }
        orig.Clear(); foreach (var o in E.Clips) orig.Add((o, E.TrackOf(o)!, o.Start, o.Len)); E.Raise();
    }
    bool copied;
    void NewClip(Track t, Point p) { int a = E.Map.BarStart(TickAt(p.X)), e = a; for (int i = 0; i < 4; i++) e = E.Map.NextBar(e); foreach (var o in t.Clips) if (o.Start > a) e = Math.Min(e, o.Start); var c = new Clip { Start = a, Len = e - a }; t.Clips.Add(c); E.Clips.Clear(); E.Clips.Add(c); E.Select(t); Win.Roll.Reveal(a, e); E.Commit(); }
    void Set(Point p) { if (tr == null) return; int v = (int)Math.Round((p.X - 250) / 72 * 127); if (mode == Mode.Pan && Math.Abs(v - 64) < 5) v = 64; E.SetCc(tr, mode == Mode.Vol ? 7 : 10, v); Win.Hint(mode == Mode.Vol ? $"音量 {tr.Get(7)}" : $"定位 {PanText(tr.Get(10))}"); }
    public static string PanText(int v) => v == 64 ? "中央" : v < 64 ? $"左{64 - v}" : $"右{v - 64}";

    public override void Move(Point p, ModifierKeys m)
    {
        cur = p; if (RulerMove(p)) return; if (Math.Abs(p.X - p0.X) + Math.Abs(p.Y - p0.Y) > 4) moved = true; bool free = m.HasFlag(ModifierKeys.Shift);
        int G(int t) => free ? E.SnapNear(t) : E.Map.BarStart(t + E.Map.BarLenAt(Math.Max(0, t)) / 2);
        switch (mode)
        {
            case Mode.Vol or Mode.Pan: Set(p); break;
            case Mode.Pan2: Sx = Math.Max(0, sx0 - (p.X - p0.X) / Px); sy = sy0; ScrollY(p0.Y - p.Y); break;
            case Mode.Reorder: Over.InvalidateVisual(); break;
            case Mode.Marquee: mark = new(p0, p); if (moved) { E.Clips.Clear(); for (int i = 0; i < E.P.Tracks.Count; i++) foreach (var c in E.P.Tracks[i].Clips) if (mark.IntersectsWith(new(X(c.Start), Y(i), Math.Max(1, (c.End - c.Start) * Px), RowH))) E.Clips.Add(c); Redraw(); } break;
            case Mode.MoveClip when moved:
            {
                var g = orig.First(o => o.c == grabbed); int dt = G((int)(g.start + (p.X - p0.X) / Px)) - g.start; dt = Math.Max(dt, -orig.Min(o => o.start)); int dr = Row(p.Y) - Row(p0.Y);
                int lo = orig.Min(o => E.P.Tracks.IndexOf(o.t)), hi = orig.Max(o => E.P.Tracks.IndexOf(o.t)); dr = Math.Clamp(dr, -lo, E.P.Tracks.Count - 1 - hi);
                foreach (var o in orig) { o.c.Start = o.start + dt; var now = E.TrackOf(o.c)!; var to = E.P.Tracks[E.P.Tracks.IndexOf(o.t) + dr]; if (now != to) { now.Clips.Remove(o.c); to.Clips.Add(o.c); } }
                Redraw(); Win.Hint($"{E.Map.Bar(grabbed!.Start).bar + 1}小節へ　Shift: 細かく動かす"); break;
            }
            case Mode.TrimR when moved: foreach (var o in orig) o.c.Len = Math.Max(E.Grid, G((int)(o.start + o.len + (p.X - p0.X) / Px)) - o.start); Redraw(); break;
            case Mode.TrimL when moved: foreach (var o in orig) Editor.TrimLeft(o.c, Math.Clamp(G((int)(o.start + (p.X - p0.X) / Px)), 0, o.start + o.len - E.Grid)); Redraw(); break;
            case Mode.None: Hover(p); break;
        }
    }
    void Hover(Point p)
    {
        var c = ClipAt(p); if (c != null) { double e = Math.Min(7, (X(c.End) - X(c.Start)) / 4); bool edge = p.X > X(c.End) - e || p.X < X(c.Start) + e; Cursor = edge ? Cursors.SizeWE : Cursors.Arrow; Win.Hint(edge ? "ドラッグ: 長さを変える（中の音は消えません）" : "ドラッグ: 移動　Alt+ドラッグ: 複製　Ctrl+D: 後ろに繰り返す　右クリック: 分割など"); return; }
        Cursor = Cursors.Arrow;
        Win.Hint(p.Y < RulerH && p.X > HeadW ? "クリック: 再生位置　ドラッグ: 繰り返し範囲　右クリック: テンポ・拍子・目印" : p.X < HeadW ? TrackAt(p.Y) != null ? "クリック: 選ぶ　ダブルクリック: 名前　上下にドラッグ: 並べ替え　右クリック: 複製・削除" : "" : "ダブルクリック: クリップを作る　ドラッグ: まとめて選ぶ　Ctrl+ホイール: 拡大");
    }
    public override void Up(Point p, ModifierKeys m)
    {
        if (RulerUp()) return; var md = mode; mode = Mode.None;
        switch (md)
        {
            case Mode.Vol or Mode.Pan or Mode.Head: E.Commit(); break;
            case Mode.Reorder when moved && tr != null: { int to = Math.Clamp((int)Math.Round((p.Y - RulerH + sy) / RowH), 0, E.P.Tracks.Count), i = E.P.Tracks.IndexOf(tr); if (to > i) to--; E.P.Tracks.RemoveAt(i); E.P.Tracks.Insert(to, tr); E.Commit(); break; }
            case Mode.MoveClip or Mode.TrimL or Mode.TrimR when moved || copied: foreach (var c in E.Clips.ToList()) if (E.TrackOf(c) is { } t) { E.Carve(t, c.Start, c.End, E.Clips); E.Select(t); } copied = false; E.Commit(); break;
            case Mode.Marquee: Redraw(); break;
        }
    }
    protected override void Cancel() { if (mode is Mode.MoveClip or Mode.TrimL or Mode.TrimR or Mode.Vol or Mode.Pan) Up(cur, 0); mode = Mode.None; }
    protected override void ZoomY(double f, double y) { RowH = Math.Clamp(Math.Round(RowH * f), 30, 120); ScrollY(0); }
    protected override void ScrollY(double px) { sy = Math.Clamp(sy + px, 0, Math.Max(0, E.P.Tracks.Count * RowH + 50 - (H - RulerH))); Redraw(); }
    public void Fit() { if (E.P.End > 0 && W > HeadW) { Px = Math.Clamp((W - HeadW - 30) / E.P.End, 0.002, 0.03); Sx = 0; sy = 0; Redraw(); } }

    void Rename(Track t, Point at) => Pop.Input("トラックの名前", t.Name, s => { t.Name = s.Trim(); E.Commit(); }, Main, at);
    void HeadMenu(Track t, Point p) => Pop.Menu([new("音色を選ぶ…", Win.ChooseTone), new("名前を変える…", () => Rename(t, p)), new("複製", () => E.DuplicateTrack(t)), new("色を変える", () => Pop.Menu(Enumerable.Range(0, 16).Select(i => new Item($"{i + 1}", () => { t.Color = i; E.Commit(); }, Color: Theme.Ch[i])), Main, p)), Item.Line, new("トラックを削除", () => E.DeleteTrack(t))], Main, p);
    void ClipMenu(Clip c, Point p)
    {
        int at = E.SnapNear(TickAt(p.X));
        Pop.Menu([new("パターンを入れる…", () => Win.Patterns(), "P"), new("ここで分割", () => E.SplitClips(at)), new("後ろに繰り返す", E.DuplicateClips, "Ctrl+D"), new("型として登録…", () => Win.Register(E.Clips.Where(E.TrackOf(c)!.Clips.Contains).SelectMany(x => x.Notes.Where(x.Sounds).Select(n => (x, n))), Main, p)), new("コピー", E.CopyClips, "Ctrl+C"), new("この範囲を繰り返し再生", () => { E.P.LoopStart = E.Clips.Min(x => x.Start); E.P.LoopEnd = E.Clips.Max(x => x.End); E.P.Loop = true; E.Commit(); }), Item.Line, new("削除", E.DeleteClips, "Delete")], Main, p);
    }
}
