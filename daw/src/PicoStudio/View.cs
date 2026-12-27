using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PicoStudio;

/// <summary>What the arrangement and the piano roll share: a time axis with a ruler, scrolling, zooming, and mouse input as plain calls.</summary>
public abstract class TimeView : Grid
{
    protected readonly Editor E; protected readonly MainWindow Win;
    protected readonly Surface Main = new(), Over = new() { Solid = false, IsHitTestVisible = false }; readonly Slim hbar = new(false);
    public double Px = 0.05;      // pixels per tick
    public double Sx;             // first visible tick
    public const double RulerH = 28;
    protected abstract double Left { get; }
    protected double W => Main.ActualWidth; protected double H => Main.ActualHeight;
    protected double X(double tick) => Left + (tick - Sx) * Px;
    protected int TickAt(double x) => (int)Math.Round(Sx + (x - Left) / Px);
    double Total => Math.Max(E.P.End + Project.Ppq * 32, Sx + (W - Left) / Px);

    protected TimeView(Editor e, MainWindow w)
    {
        E = e; Win = w; Background = Brushes.Transparent; Focusable = true; FocusVisualStyle = null; ClipToBounds = true;
        RowDefinitions.Add(new()); RowDefinitions.Add(new() { Height = GridLength.Auto }); SetRow(hbar, 1); Children.Add(Main); Children.Add(Over); Children.Add(hbar);
        Main.Draw = Paint; Over.Draw = (d, _, _) => { PaintOver(d); };
        hbar.Range = () => (Sx, (W - Left) / Px, Total); hbar.Scroll = v => { free = true; Sx = Math.Clamp(v, 0, Math.Max(0, Total - 1)); Redraw(); };
        SizeChanged += (_, _) => Redraw();
        MouseDown += (_, a) => { if (!Inside(a)) return; Focus(); CaptureMouse(); Down(a.GetPosition(Main), a.ChangedButton, Keyboard.Modifiers, a.ClickCount); a.Handled = true; };
        MouseMove += (_, a) => { if (Inside(a) || IsMouseCaptured) Move(a.GetPosition(Main), Keyboard.Modifiers); };
        MouseUp += (_, a) => { if (!IsMouseCaptured) return; Up(a.GetPosition(Main), Keyboard.Modifiers); if (a.LeftButton == MouseButtonState.Released && a.RightButton == MouseButtonState.Released && a.MiddleButton == MouseButtonState.Released) ReleaseMouseCapture(); a.Handled = true; };
        MouseWheel += (_, a) => { if (Inside(a)) { Wheel(a.GetPosition(Main), a.Delta, Keyboard.Modifiers); a.Handled = true; } };
        LostMouseCapture += (_, _) => Cancel();
        MouseLeave += (_, _) => Win.Hint("");
    }
    bool Inside(MouseEventArgs a) { var p = a.GetPosition(Main); return p.X >= 0 && p.Y >= 0 && p.X < W && p.Y < H; }
    public void Redraw() { Main.InvalidateVisual(); Over.InvalidateVisual(); hbar.InvalidateVisual(); OnRedraw(); }
    protected virtual void OnRedraw() { }
    public void Tick() => Over.InvalidateVisual();

    protected abstract void Paint(DrawingContext d, double w, double h);
    protected abstract void PaintOver(DrawingContext d);
    public abstract void Down(Point p, MouseButton b, ModifierKeys m, int clicks);
    public abstract void Move(Point p, ModifierKeys m);
    public abstract void Up(Point p, ModifierKeys m);
    protected virtual void Cancel() { }

    public virtual void Wheel(Point p, int delta, ModifierKeys m)
    {
        double s = delta / 120.0;
        if (m.HasFlag(ModifierKeys.Control)) Zoom(Math.Pow(1.2, s), p.X);
        else if (m.HasFlag(ModifierKeys.Alt)) ZoomY(Math.Pow(1.15, s), p.Y);
        else if (m.HasFlag(ModifierKeys.Shift)) ScrollX(-s * 100);
        else ScrollY(-s * 60);
    }
    /// <summary>Sideways, in pixels: a tilting wheel, a swipe on a touch pad, or Shift with the wheel</summary>
    public void ScrollX(double px) { free = true; Sx = Math.Clamp(Sx + px / Px, 0, Math.Max(0, Total - (W - Left) / Px * .5)); Redraw(); }
    protected void Zoom(double f, double x) { double t = Sx + (x - Left) / Px; Px = Math.Clamp(Px * f, 0.002, 1.5); Sx = Math.Max(0, t - (x - Left) / Px); Redraw(); }
    protected abstract void ZoomY(double f, double y);
    protected abstract void ScrollY(double px);

    bool free; // looking somewhere else while the song plays: the page is not turned until the play position is in view again
    public void FollowAgain() => free = false;
    /// <summary>Turns the page when the play position leaves the view</summary>
    public void Follow(int tick) { double x = X(tick); if (free) { if (x >= Left && x <= W - 30) free = false; return; } if (x > W - 30 || x < Left) { Sx = Math.Max(0, tick - 40 / Px); Redraw(); } }
    public void Reveal(int a, int b) { double v = (W - Left) / Px; if (a < Sx || a > Sx + v * 0.9) { Sx = Math.Max(0, a - v * 0.04); } }

    // ---------------------------------------------------------------- ruler
    protected int BarStep() { double w = Project.Ppq * 4 * Px; int s = 1; while (w * s < 46) s *= 2; return s; }
    /// <summary>Calls back for each visible bar, beat and grid line: 2, 1, 0</summary>
    protected void Lines(Action<int, int> f, bool fine)
    {
        int end = TickAt(W), t = E.Map.BarStart((int)Sx), step = BarStep();
        for (int guard = 0; t <= end && guard < 5000; guard++)
        {
            int nb = E.Map.NextBar(t), bar = E.Map.Bar(t).bar; if (bar % step == 0) f(t, 2);
            if (step == 1)
            {
                int bl = E.Map.BeatLen(t); if (bl * Px > 9) for (int b = t + bl; b < nb; b += bl) f(b, 1);
                if (fine && E.Grid * Px > 6) for (int g = t + E.Grid, i = 1; g < nb; g = t + ++i * E.Grid) if ((g - t) % bl != 0) f(g, 0);
            }
            t = nb;
        }
    }
    protected void Ruler(DrawingContext d)
    {
        d.DrawRectangle(Theme.Bg, null, new(0, 0, W, RulerH)); d.PushClip(new RectangleGeometry(new(Left, 0, Math.Max(0, W - Left), RulerH)));
        double a = X(E.P.LoopStart), b = X(E.P.LoopEnd); if (E.P.LoopEnd > E.P.LoopStart) d.DrawRectangle(E.P.Loop ? Theme.Ink : Theme.Rule, null, new(a, 0, Math.Max(1, b - a), 6));
        Lines((t, k) => { double x = Math.Round(X(t)); d.DrawRectangle(k == 2 ? Theme.Ink : Theme.Rule, null, new(x, k == 2 ? 10 : 22, 1, RulerH)); if (k == 2) Theme.Put(d, (E.Map.Bar(t).bar + 1).ToString(), x + 4, 17, 12, Theme.Sub); }, false);
        double last = -100;
        foreach (var (t, s) in Flags()) { double x = Math.Max(X(t) + 24, last + 6); if (X(t) < Left - 200) continue; var ft = Theme.Text(s, 11, Theme.Ink); d.DrawRectangle(Theme.White, Theme.EdgePen, new(Math.Round(x) + .5, 9.5, ft.Width + 7, 15)); Theme.Put(d, s, x + 4, 17, 11); last = x + ft.Width + 7; }
        d.Pop(); d.DrawRectangle(Theme.Ink, null, new(0, RulerH - 1, W, 1));
    }
    IEnumerable<(int, string)> Flags() =>
        E.P.Markers.Select(m => (m.Tick, m.Text)).Concat(E.P.Tempos.Where(t => t.Tick > 0).Select(t => (t.Tick, $"♩{t.Bpm:0.#}"))).Concat(E.P.Sigs.Where(s => s.Tick > 0).Select(s => (s.Tick, $"{s.Num}/{s.Den}"))).OrderBy(x => x.Tick);
    int rulerFrom = -1; double rulerX; bool rulerDrag;
    protected bool RulerDown(Point p, MouseButton b)
    {
        if (p.Y >= RulerH || p.X < Left) return false; int t = Math.Max(0, TickAt(p.X));
        if (b == MouseButton.Right) { RulerMenu(t, p); return true; }
        if (b == MouseButton.Left) { rulerFrom = t; rulerX = p.X; rulerDrag = false; }
        return true;
    }
    protected bool RulerMove(Point p)
    {
        if (rulerFrom < 0) return false; if (Math.Abs(p.X - rulerX) > 5) rulerDrag = true; if (!rulerDrag) return true;
        int a = Math.Min(rulerFrom, Math.Max(0, TickAt(p.X))), b = Math.Max(rulerFrom, TickAt(p.X)); E.P.LoopStart = E.Map.BarStart(a); E.P.LoopEnd = Math.Max(E.Map.NextBar(E.P.LoopStart), E.Map.BarCeil(b)); E.P.Loop = true; E.Touch(); return true;
    }
    protected bool RulerUp()
    {
        if (rulerFrom < 0) return false; if (rulerDrag) E.Commit(); else { E.Seq.Locate(E.SnapNear(rulerFrom)); E.Raise(); }
        rulerFrom = -1; return true;
    }
    void RulerMenu(int t, Point p)
    {
        int bar = E.Map.BarStart(t); string n = $"{E.Map.Bar(t).bar + 1}小節";
        var l = new List<Item>
        {
            new($"{n}からテンポを変える…", () => Pop.Input("テンポ", $"{E.Map.Bpm(bar):0.##}", s => { if (double.TryParse(s, out double v) && v is >= 5 and <= 999) { E.P.Tempos.RemoveAll(x => x.Tick == bar); E.P.Tempos.Add(new() { Tick = bar, Bpm = v }); E.P.Tempos.Sort((a, b) => a.Tick - b.Tick); E.Commit(); } }, Main, p)),
            new($"{n}から拍子を変える…", () => Pop.Input("拍子（例 3/4）", string.Join("/", E.Map.Signature(bar).num, E.Map.Signature(bar).den), s => Win.SetSignature(bar, s), Main, p)),
            new($"{n}に目印を付ける…", () => Pop.Input("目印", "", s => { if (s.Trim() != "") { E.P.Markers.RemoveAll(x => x.Tick == bar); E.P.Markers.Add(new() { Tick = bar, Text = s.Trim() }); E.Commit(); } }, Main, p)),
        };
        int e = E.Map.NextBar(bar);
        if (E.P.Tempos.Exists(x => x.Tick > 0 && x.Tick >= bar && x.Tick < e)) l.Add(new("この小節のテンポ変更を消す", () => { E.P.Tempos.RemoveAll(x => x.Tick > 0 && x.Tick >= bar && x.Tick < e); E.Commit(); }));
        if (bar > 0 && E.P.Sigs.Exists(x => x.Tick == bar)) l.Add(new("この小節の拍子変更を消す", () => { E.P.Sigs.RemoveAll(x => x.Tick == bar); E.Commit(); }));
        if (E.P.Markers.Exists(x => x.Tick >= bar && x.Tick < e)) l.Add(new("この小節の目印を消す", () => { E.P.Markers.RemoveAll(x => x.Tick >= bar && x.Tick < e); E.Commit(); }));
        bool inLoop = E.P.Loop && t >= E.P.LoopStart && t < E.P.LoopEnd; int a = inLoop ? E.Map.BarStart(E.P.LoopStart) : bar, b = inLoop ? E.Map.BarCeil(E.P.LoopEnd) : e, n0 = E.Map.Bar(a).bar + 1, n1 = E.Map.Bar(b - 1).bar + 1; string r = n1 > n0 ? $"{n0}〜{n1}小節" : $"{n0}小節"; bool can = !E.Seq.Recording;
        l.Add(Item.Line);
        l.Add(new($"{n}の前に空の小節を入れる…", () => Pop.Input("入れる小節の数", "4", s => { if (int.TryParse(s, out int k) && k is >= 1 and <= 200) { E.InsertBars(bar, k); Win.Say($"{k}小節入れました"); } else Win.Say("1〜200 の数を入れてください"); }, Main, p), Enabled: can));
        l.Add(new($"{r}をすぐ後ろに複製", () => { E.RepeatBars(a, b); Win.Say($"{r}を複製しました"); }, Enabled: can)); l.Add(new($"{r}を削る（後ろを詰める）", () => { E.DeleteBars(a, b); Win.Say($"{r}を削りました"); }, Enabled: can));
        l.Add(Item.Line); l.Add(new("繰り返し範囲を消す", () => { E.P.Loop = false; E.Commit(); }, Enabled: E.P.Loop)); Pop.Menu(l, Main, p);
    }
    protected void Playhead(DrawingContext d, double top, double bottom) { double x = Math.Round(X(E.Seq.Position)); if (x >= Left && x < W) d.DrawRectangle(E.Seq.Recording ? Theme.Red : Theme.Ink, null, new(x, top, 2, bottom - top)); }
}
