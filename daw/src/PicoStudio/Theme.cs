using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace PicoStudio;

/// <summary>Colours, type and drawing of the synth's introduction video: paper grey, ink lines, white boxes, one colour per channel.</summary>
public static class Theme
{
    static SolidColorBrush B(string s) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(s)); b.Freeze(); return b; }
    public static readonly Brush Bg = B("#eceeef"), Ink = B("#1b1d1f"), Sub = B("#5c6166"), Rule = B("#aab0b5"), Pale = B("#d9dddf"), White = B("#ffffff"), Off = B("#9aa1a6"), Edge = B("#8b9298"),
        Paper = B("#f8f9f9"), Dark = B("#edf0f1"), LineC = B("#c9ced1"), BlackKey = B("#3a3f44"), Red = B("#c23b2e"), Ghost = B("#d3d8db"), Shade = B("#141b1d1f"), Sel = B("#262467ad");
    public static readonly string[] Hex = ["#c23b2e", "#d57f22", "#2467ad", "#4f97cf", "#76852a", "#2b8057", "#6aa184", "#8656a3", "#33383d", "#858b91", "#9a5130", "#b34386", "#0d7886", "#a98a0b", "#5a6b7c", "#4a4aac"];
    public static readonly Brush[] Ch = Hex.Select(B).ToArray();
    static readonly Brush[,] byVel = MakeVel();
    static Brush[,] MakeVel()
    {
        var r = new Brush[16, 17];
        for (int c = 0; c < 16; c++) for (int v = 0; v <= 16; v++)
            {
                var k = (Color)ColorConverter.ConvertFromString(Hex[c]); double m = (1 - v / 16.0) * 0.62; byte X(byte a) => (byte)(a + (248 - a) * m);
                var b = new SolidColorBrush(Color.FromRgb(X(k.R), X(k.G), X(k.B))); b.Freeze(); r[c, v] = b;
            }
        return r;
    }
    public static Brush Of(Track t) => Ch[t.Color & 15];
    public static Brush Vel(int color, int vel) => byVel[color & 15, Math.Clamp((vel + 4) / 8, 0, 16)];
    public static Pen P(Brush b, double w = 1) { var p = new Pen(b, w); p.Freeze(); return p; }
    public static readonly Pen InkPen = P(Ink), InkPen2 = P(Ink, 2), RulePen = P(Rule), LinePen = P(LineC), PalePen = P(Pale), EdgePen = P(Edge), SubPen = P(Sub), WhitePen = P(White, 1.5);

    public static readonly FontFamily Font = new("BIZ UDGothic, Yu Gothic UI");
    static readonly Typeface regular = new(Font, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), bold = new(Font, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    static readonly Dictionary<(string, double, bool, Brush), FormattedText> cache = [];
    public static double Dpi = 1;
    public static FormattedText Text(string s, double size, Brush? c = null, bool b = false)
    {
        c ??= Ink; if (cache.TryGetValue((s, size, b, c), out var t)) return t;
        if (cache.Count > 3000) cache.Clear();
        return cache[(s, size, b, c)] = new(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, b ? bold : regular, size, c, null, TextFormattingMode.Display, Dpi);
    }
    /// <summary>a: 0 left, 0.5 centre, 1 right; y is the middle of the line</summary>
    public static double Put(DrawingContext d, string s, double x, double y, double size = 13, Brush? c = null, bool b = false, double a = 0, double max = 0)
    {
        if (s.Length == 0) return 0;
        if (max > 0) { int n = s.Length; while (n > 1 && Text(s, size, c, b).Width > max) s = s[..--n].TrimEnd() + "…"; }
        var t = Text(s, size, c, b); d.DrawText(t, new(Math.Round(x - t.Width * a), Math.Round(y - t.Height / 2))); return t.Width;
    }
    public static void Box(DrawingContext d, Rect r, Brush? fill, Pen? pen)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        if (pen == null) { d.DrawRectangle(fill, null, r); return; }
        double h = pen.Thickness / 2; d.DrawRectangle(fill, pen, new(r.X + h, r.Y + h, Math.Max(0, r.Width - 2 * h), Math.Max(0, r.Height - 2 * h)));
    }
    public static TextBlock Label(string s, double size = 13, Brush? c = null, bool b = false) => new() { Text = s, FontFamily = Font, FontSize = size, Foreground = c ?? Ink, FontWeight = b ? FontWeights.Bold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
}

/// <summary>A surface drawn by a function. Lines are sharp, corners square.</summary>
public class Surface : FrameworkElement
{
    public Action<DrawingContext, double, double>? Draw;
    public bool Solid = true;
    public Surface() { RenderOptions.SetEdgeMode(this, EdgeMode.Aliased); ClipToBounds = true; }
    protected override void OnRender(DrawingContext d)
    {
        if (Solid) d.DrawRectangle(Brushes.Transparent, null, new(0, 0, ActualWidth, ActualHeight));
        if (ActualWidth > 0 && ActualHeight > 0) Draw?.Invoke(d, ActualWidth, ActualHeight);
    }
}

public enum Icon { None, Play, Stop, Rec, Loop, Metro, Undo, Redo, Down, Left, Right, Plus, Keys, Capture, Step }

/// <summary>White box, ink line; inverted while on.</summary>
public class FlatButton : Surface
{
    string text = ""; bool on, hot, down; public Icon Icon; public Brush OnColor = Theme.Ink; public double Size = 13; public bool Frame = true, Bold; readonly double fixedW;
    public Action? Click;
    public string Text { get => text; set { if (text != value) { text = value; InvalidateMeasure(); InvalidateVisual(); } } }
    public bool On { get => on; set { if (on != value) { on = value; InvalidateVisual(); } } }
    public FlatButton(string label, Action? click = null, string? tip = null, Icon icon = Icon.None, double width = 0)
    {
        text = label; Click = click; Icon = icon; fixedW = width; Height = 30; Margin = new(0, 0, 6, 0); if (tip != null) ToolTip = tip; VerticalAlignment = VerticalAlignment.Center;
        IsEnabledChanged += (_, _) => InvalidateVisual();
        Draw = (d, w, h) =>
        {
            bool inv = on || down; Brush fg = !IsEnabled ? Theme.Off : inv ? Theme.White : Theme.Ink;
            Theme.Box(d, new(0, 0, w, h), inv ? OnColor : hot && IsEnabled ? Theme.Pale : Frame ? Theme.White : null, Frame ? IsEnabled ? Theme.InkPen : Theme.RulePen : null);
            double tw = text == "" ? 0 : Theme.Text(text, Size, fg, Bold).Width, iw = Icon == Icon.None ? 0 : 16, x = (w - tw - iw - (tw > 0 && iw > 0 ? 6 : 0)) / 2;
            if (iw > 0) { Icons.Draw(d, Icon, x + 8, h / 2, fg); x += iw + 6; }
            Theme.Put(d, text, x, h / 2, Size, fg, Bold);
        };
    }
    protected override Size MeasureOverride(Size s) => new(fixedW > 0 ? fixedW : (text == "" ? 0 : Theme.Text(text, Size, null, Bold).Width) + (Icon != Icon.None ? 16 + (text != "" ? 6 : 0) : 0) + 18, Height);
    protected override void OnMouseEnter(MouseEventArgs e) { hot = true; InvalidateVisual(); }
    protected override void OnMouseLeave(MouseEventArgs e) { hot = false; InvalidateVisual(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { down = true; CaptureMouse(); InvalidateVisual(); e.Handled = true; }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (!down) return; down = false; ReleaseMouseCapture(); InvalidateVisual(); var p = e.GetPosition(this); if (p.X >= 0 && p.Y >= 0 && p.X < ActualWidth && p.Y < ActualHeight) Click?.Invoke(); e.Handled = true; }
    public void Press() => Click?.Invoke();
}

public static class Icons
{
    public static void Draw(DrawingContext d, Icon i, double x, double y, Brush b)
    {
        var p = Theme.P(b, 2);
        void Poly(params double[] v) { var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new(x + v[0], y + v[1]), true, true); for (int k = 2; k < v.Length; k += 2) c.LineTo(new(x + v[k], y + v[k + 1]), true, false); } g.Freeze(); d.DrawGeometry(b, null, g); }
        void Line(double a, double c, double e, double f) => d.DrawLine(p, new(x + a, y + c), new(x + e, y + f));
        switch (i)
        {
            case Icon.Play: Poly(-5, -7, 7, 0, -5, 7); break;
            case Icon.Stop: d.DrawRectangle(b, null, new(x - 6, y - 6, 12, 12)); break;
            case Icon.Rec: d.DrawEllipse(b, null, new(x, y), 6.5, 6.5); break;
            case Icon.Loop: Line(-7, -4, 4, -4); Poly(3, -8, 8, -4, 3, 0); Line(7, 4, -4, 4); Poly(-3, 0, -8, 4, -3, 8); break;
            case Icon.Metro: Line(-6, 7, 6, 7); Line(-6, 7, -3, -7); Line(6, 7, 3, -7); Line(-3, -7, 3, -7); Line(0, 4, 5, -4); break;
            case Icon.Undo: Line(-5, -3, 4, -3); Line(4, -3, 4, 5); Line(4, 5, -4, 5); Poly(-3, -8, -8, -3, -3, 2); break;
            case Icon.Redo: Line(5, -3, -4, -3); Line(-4, -3, -4, 5); Line(-4, 5, 4, 5); Poly(3, -8, 8, -3, 3, 2); break;
            case Icon.Down: Poly(-5, -3, 5, -3, 0, 4); break;
            case Icon.Left: Poly(4, -6, 4, 6, -4, 0); break;
            case Icon.Right: Poly(-4, -6, -4, 6, 4, 0); break;
            case Icon.Plus: Line(-6, 0, 6, 0); Line(0, -6, 0, 6); break;
            case Icon.Keys: Theme.Box(d, new(x - 8, y - 6, 16, 12), null, Theme.P(b)); d.DrawRectangle(b, null, new(x - 4, y - 6, 3, 7)); d.DrawRectangle(b, null, new(x + 2, y - 6, 3, 7)); break;
            case Icon.Capture: Line(0, -8, 0, 0); Poly(-5, -2, 5, -2, 0, 4); Line(-7, 7, 7, 7); break;
            case Icon.Step: for (int k = 0; k < 3; k++) d.DrawRectangle(b, null, new(x - 8 + k * 6, y + 2 - k * 4, 4, 4)); break;
        }
    }
}

/// <summary>A labelled value as a bar: drag sideways, wheel for fine steps, double click for the default.</summary>
public sealed class ValueBar : Surface
{
    public int Min, Max = 127, Def; public Brush Fill = Theme.Sub; public Func<int> Get; public Action<int> Set; public Action? Done; public Func<int, string>? Format; public double LabelW = 78;
    readonly string label; double x0; int v0; bool drag;
    public ValueBar(string label, Func<int> get, Action<int> set, int def = 0, string? tip = null)
    {
        this.label = label; Get = get; Set = set; Def = def; Height = 24; Cursor = Cursors.SizeWE; if (tip != null) ToolTip = tip; IsEnabledChanged += (_, _) => InvalidateVisual();
        Draw = (d, w, h) =>
        {
            int v = Get(); Brush c = IsEnabled ? Theme.Ink : Theme.Off; Theme.Put(d, this.label, 0, h / 2, 12.5, c, max: LabelW - 4);
            var r = new Rect(LabelW, 4, Math.Max(10, w - LabelW - 38), h - 8); Theme.Box(d, r, Theme.White, Theme.EdgePen);
            double f(int q) => r.X + 2 + (r.Width - 4) * (q - Min) / (double)(Max - Min); double z = f(Math.Clamp(Def > Min && Def < Max ? Def : Min, Min, Max)), e = f(v);
            if (IsEnabled) d.DrawRectangle(Fill, null, new(Math.Min(z, e), r.Y + 2, Math.Abs(e - z), r.Height - 4));
            if (Def > Min && Def < Max) d.DrawRectangle(Theme.Ink, null, new(Math.Round(z), r.Y + 1, 1, r.Height - 2));
            Theme.Put(d, Format?.Invoke(v) ?? v.ToString(), w, h / 2, 12.5, v == Def ? Theme.Sub : c, a: 1);
        };
    }
    void Change(int v) { v = Math.Clamp(v, Min, Max); if (v != Get()) { Set(v); InvalidateVisual(); } }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        e.Handled = true; if (e.ClickCount == 2) { Change(Def); Done?.Invoke(); return; }
        x0 = e.GetPosition(this).X; v0 = Get(); drag = true; CaptureMouse();
        if (x0 >= LabelW && x0 <= ActualWidth - 38) { v0 = Min + (int)Math.Round((x0 - LabelW - 2) / (ActualWidth - LabelW - 42) * (Max - Min)); Change(v0); }
    }
    protected override void OnMouseMove(MouseEventArgs e) { if (drag) Change(v0 + (int)Math.Round((e.GetPosition(this).X - x0) / Math.Max(20, ActualWidth - LabelW - 42) * (Max - Min))); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (!drag) return; drag = false; ReleaseMouseCapture(); Done?.Invoke(); }
    protected override void OnMouseWheel(MouseWheelEventArgs e) { if (!IsEnabled || Keyboard.Modifiers != ModifierKeys.Control) return; Change(Get() + Math.Sign(e.Delta)); Done?.Invoke(); e.Handled = true; }
}

public sealed record Item(string Text, Action? Do = null, string Key = "", bool Check = false, bool Enabled = true, Brush? Color = null) { public static readonly Item Line = new("-"); }

public static class Pop
{
    static Popup? open; static Action? closed;
    public static Popup? Current => open;
    public static void Close() { var p = open; var f = closed; open = null; closed = null; if (p != null) p.IsOpen = false; f?.Invoke(); }
    /// <summary>
    /// A pop-up closes when anything else is clicked, scrolled, moved or brought to the front. WPF's own way (StaysOpen = false) needs the mouse
    /// capture, which it does not get while a drawn view holds it, so the window looks after it. A left click on a drawn view only closes: it writes no note.
    /// </summary>
    public static void Watch(Window w)
    {
        w.PreviewMouseDown += (_, a) =>
        {
            if (open is not { } p) return; var at = p.PlacementTarget; Close(); if (a.ChangedButton != MouseButton.Left) return;
            for (var o = a.OriginalSource as DependencyObject; o != null; o = VisualTreeHelper.GetParent(o)) if (o is TimeView || o == at) { a.Handled = true; return; }
        };
        w.PreviewMouseWheel += (_, _) => Close(); w.LocationChanged += (_, _) => Close(); w.SizeChanged += (_, _) => Close(); w.StateChanged += (_, _) => Close(); w.Closing += (_, _) => Close();
        Application.Current.Deactivated += (_, _) => Close();
        w.SourceInitialized += (_, _) => System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(w).Handle)!.AddHook((IntPtr h, int m, IntPtr a, IntPtr b, ref bool done) => { if (m is 0xA1 or 0xA4) Close(); return IntPtr.Zero; }); // the title bar
    }
    public static Popup Show(UIElement content, UIElement? under = null, Point? at = null, bool above = false, Action? closed = null)
    {
        Close();
        var p = new Popup { Child = new Border { Background = Theme.White, BorderBrush = Theme.Ink, BorderThickness = new(1), Child = content, SnapsToDevicePixels = true }, StaysOpen = true, AllowsTransparency = false, PlacementTarget = under };
        if (at is { } q) { p.Placement = PlacementMode.Relative; p.HorizontalOffset = q.X; p.VerticalOffset = q.Y; } else p.Placement = under != null ? above ? PlacementMode.Top : PlacementMode.Bottom : PlacementMode.MousePoint;
        p.Closed += (_, _) => { if (open == p) Close(); };
        open = p; Pop.closed = closed; // called at once when it closes; the event of the Popup comes a little later
        p.IsOpen = true; return p;
    }
    public static void Menu(IEnumerable<Item> items, UIElement? under = null, Point? at = null)
    {
        var st = new StackPanel { MinWidth = 170 }; var list = items.ToList(); double w = 40;
        foreach (var i in list) if (i != Item.Line) w = Math.Max(w, Theme.Text(i.Text, 13).Width + (i.Key != "" ? Theme.Text(i.Key, 12, Theme.Sub).Width + 30 : 0) + 50);
        foreach (var i in list)
        {
            if (i == Item.Line) { st.Children.Add(new Border { Height = 1, Background = Theme.Pale, Margin = new(0, 3, 0, 3) }); continue; }
            bool hot = false; var r = new Surface { Height = 26, Width = w, Tag = i };
            r.Draw = (d, W, H) =>
            {
                bool h = hot && i.Enabled; if (h) d.DrawRectangle(Theme.Ink, null, new(0, 0, W, H)); Brush c = !i.Enabled ? Theme.Off : h ? Theme.White : Theme.Ink;
                if (i.Check) d.DrawRectangle(c, null, new(9, H / 2 - 4, 8, 8)); if (i.Color != null) d.DrawRectangle(i.Color, null, new(9, 6, 8, H - 12));
                Theme.Put(d, i.Text, 26, H / 2, 13, c); Theme.Put(d, i.Key, W - 10, H / 2, 12, h ? Theme.White : Theme.Sub, a: 1);
            };
            r.MouseEnter += (_, _) => { hot = true; r.InvalidateVisual(); }; r.MouseLeave += (_, _) => { hot = false; r.InvalidateVisual(); };
            r.MouseLeftButtonUp += (_, e) => { e.Handled = true; if (i.Enabled) { Close(); i.Do?.Invoke(); } };
            st.Children.Add(r);
        }
        Show(new ScrollViewer { Content = st, MaxHeight = 560, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, under, at);
    }
    /// <summary>One line of text at a place on the screen</summary>
    public static void Input(string label, string value, Action<string> done, UIElement? under = null, Point? at = null)
    {
        var box = new TextBox { Text = value, Width = 190, BorderThickness = new(0, 0, 0, 1) }; var s = new StackPanel { Margin = new(10) };
        if (label != "") s.Children.Add(Theme.Label(label, 12, Theme.Sub)); s.Children.Add(box); var p = Show(s, under, at);
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { string t = box.Text; Close(); done(t); e.Handled = true; } else if (e.Key == Key.Escape) { Close(); e.Handled = true; } };
        p.Dispatcher.BeginInvoke(() => { box.Focus(); Keyboard.Focus(box); box.SelectAll(); }, System.Windows.Threading.DispatcherPriority.Input);
    }
    /// <summary>A question with buttons; -1 when closed</summary>
    public static int Ask(Window owner, string title, string text, params string[] buttons)
    {
        Close(); int r = -1; var w = new Window { Owner = owner, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Background = Theme.Bg, Title = title };
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 20, 0, 0) };
        for (int i = 0; i < buttons.Length; i++) { int k = i; row.Children.Add(new FlatButton(buttons[i], () => { r = k; w.Close(); }) { On = i == 0, Margin = new(8, 0, 0, 0) }); }
        var t = Theme.Label(text, 14); t.TextWrapping = TextWrapping.Wrap; t.MaxWidth = 460; t.LineHeight = 22;
        w.Content = new Border { BorderBrush = Theme.Ink, BorderThickness = new(2), Padding = new(24, 20, 24, 18), Child = new StackPanel { Children = { Theme.Label(title, 18, null, true), new Border { Height = 12 }, t, row } } };
        w.KeyDown += (_, e) => { if (e.Key == Key.Escape) w.Close(); if (e.Key == Key.Enter) { r = 0; w.Close(); } }; w.ShowDialog(); return r;
    }
}

/// <summary>Thin scroll bar for the drawn views.</summary>
public sealed class Slim : Surface
{
    public bool Vertical; public Func<(double pos, double view, double total)> Range = () => (0, 1, 1); public Action<double>? Scroll; double grab = -1;
    public Slim(bool vertical)
    {
        Vertical = vertical; if (vertical) Width = 10; else Height = 10;
        Draw = (d, w, h) =>
        {
            d.DrawRectangle(Theme.Bg, null, new(0, 0, w, h)); var (p, v, t) = Range(); if (t <= v || t <= 0) return; double L = Vertical ? h : w, a = p / t * L, b = Math.Max(24, v / t * L);
            d.DrawRectangle(grab >= 0 ? Theme.Sub : Theme.Rule, null, Vertical ? new(2, a, w - 4, b) : new(a, 2, b, h - 4));
        };
    }
    double At(MouseEventArgs e) { var p = e.GetPosition(this); return Vertical ? p.Y / ActualHeight : p.X / ActualWidth; }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { var (p, v, t) = Range(); double a = At(e) * t; grab = a >= p && a <= p + v ? a - p : v / 2; CaptureMouse(); Scroll?.Invoke(a - grab); e.Handled = true; }
    protected override void OnMouseMove(MouseEventArgs e) { if (grab >= 0) Scroll?.Invoke(At(e) * Range().total - grab); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { grab = -1; ReleaseMouseCapture(); InvalidateVisual(); }
}
