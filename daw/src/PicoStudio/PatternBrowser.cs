using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PicoStudio;

/// <summary>Picking a pattern: a click writes it into the track and plays it over and over; another click takes its place.</summary>
public static class PatternBrowser
{
    static readonly Dictionary<Pattern, List<Note>> pictures = []; static readonly TimeMap plain = new(new Project()); static string drumGroup = Patterns.DrumGroups[0], toneGroup = Patterns.ToneGroups[0];
    static int mineArmed = -1;
    public static void ShowMine(bool drum) { if (drum) drumGroup = Patterns.MyGroup; else toneGroup = Patterns.MyGroup; }
    static List<Note> Picture(Pattern p) { if (p.Mine != null) return p.Mine.Notes; if (!pictures.TryGetValue(p, out var l)) { int e = Project.Ppq * p.Beats; pictures[p] = l = p.Drum ? Patterns.Drums(p, plain, 0, e) : Patterns.Tonal(p, plain, 0, e, _ => new(0, "maj7")); } return l; }

    public static void Show(Editor e, MainWindow win, UIElement at, int start = -1)
    {
        if (e.Sel is not { } t || e.Seq.Recording) return; try { MyPatterns.Load(); } catch (Exception x) when (x is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { win.Fail(x); } var go = new PatternTry(e, start); mineArmed = -1; bool drum = t.Drum > 0, keep = true; const int RH = 38, LH = RH * 9;
        ref string Group() { if (drum) return ref drumGroup; return ref toneGroup; }
        string[] groups = [.. drum ? Patterns.DrumGroups : Patterns.ToneGroups, Patterns.MyGroup]; int beats = Math.Max(1, e.Map.BarLenAt(go.Start) / Project.Ppq); List<Pattern> rows = []; int hot = -1;
        var fams = new Surface { Width = drum ? 190 : 120, Height = LH }; var list = new Surface { Width = 330, VerticalAlignment = VerticalAlignment.Top }; var sv = new ScrollViewer { Content = list, Width = 344, Height = LH, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; var names = new Surface { Height = 24 };
        void Fill() { string g = Group(); mineArmed = -1; rows = g == Patterns.MyGroup ? MyPatterns.All.Where(m => m.Drum == drum).Select(m => m.Row).ToList() : Patterns.All.Where(p => p.Group == g && (!p.Drum || p.Group == "フィル" || p.Beats == 3 == (beats == 3))).ToList(); list.Height = Math.Max(rows.Count == 0 ? LH - 4 : 20, rows.Count * RH); sv.ScrollToTop(); list.InvalidateVisual(); fams.InvalidateVisual(); }
        void Again() { if (go.Now != null) go.Use(go.Now); names.InvalidateVisual(); }
        void Pick(int i) { if (i < 0 || i >= rows.Count) return; go.Use(rows[i]); win.Roll.Reveal(go.Start, go.End); win.Roll.Recenter(); win.Roll.Redraw(); list.InvalidateVisual(); }
        fams.Draw = (d, w, h) => { for (int i = 0; i < groups.Length; i++) { bool on = groups[i] == Group(); if (on) d.DrawRectangle(Theme.Ink, null, new(0, i * 30, w - 8, 29)); Theme.Put(d, groups[i], 10, i * 30 + 15, 13, on ? Theme.White : Theme.Ink); } };
        fams.MouseLeftButtonDown += (_, x) => { int i = (int)(x.GetPosition(fams).Y / 30); if (i < groups.Length) { Group() = groups[i]; Fill(); } };
        list.Draw = (d, w, h) =>
        {
            if (rows.Count == 0) { Theme.Put(d, "まだありません。", 14, 30, 13, Theme.Sub); Theme.Put(d, "音を選んで「整える ▾」、またはクリップを", 14, 54, 12.5, Theme.Sub); Theme.Put(d, "右クリックして「型として登録…」", 14, 74, 12.5, Theme.Sub); }
            for (int i = 0; i < rows.Count; i++)
            {
                var p = rows[i]; bool on = p == go.Now; double y = i * RH; if (on || i == hot) d.DrawRectangle(on ? Theme.Ink : Theme.Pale, null, new(4, y + 1, w - 8, RH - 2)); Theme.Put(d, p.Name, 14, y + RH / 2, 13.5, on ? Theme.White : Theme.Ink, max: 134); if (p.Bpm > 0) Theme.Put(d, $"♩{p.Bpm}", 188, y + RH / 2, 11, on ? Theme.White : Theme.Off, a: 1);
                if (p.Mine != null) { if (i == mineArmed) { Theme.Put(d, "もう一度 × で消えます", w - 34, y + RH / 2, 12, on ? Theme.White : Theme.Red, a: 1); Theme.Put(d, "×", w - 14, y + RH / 2, 14, on ? Theme.White : Theme.Red, a: 1); continue; } if (i == hot) Theme.Put(d, "×", w - 14, y + RH / 2, 14, on ? Theme.White : Theme.Sub, a: 1); }
                var l = Picture(p); if (l.Count == 0) continue; double x0 = 198, pw = w - x0 - (p.Mine != null ? 32 : 14); Brush c = on ? Theme.White : Theme.Of(t); var keys = l.Select(n => n.Key).Distinct().Order().ToList(); double lo = keys[0], span = Math.Max(drum ? 1 : 12, keys[^1] - lo);
                foreach (var n in l) { double v = drum ? keys.IndexOf(n.Key) / (double)Math.Max(1, keys.Count - 1) : (n.Key - lo) / span; d.DrawRectangle(c, null, new(x0 + n.Tick * pw / (Project.Ppq * p.Beats), y + RH - 9 - v * (RH - 17), Math.Max(2, drum ? n.Vel > 90 ? 4 : 2 : n.Len * pw / (Project.Ppq * p.Beats) - 1), 2.5)); }
            }
        };
        list.MouseMove += (_, x) => { int i = (int)(x.GetPosition(list).Y / RH); if (i != hot) { hot = i; list.InvalidateVisual(); } }; list.MouseLeave += (_, _) => { hot = -1; list.InvalidateVisual(); }; list.MouseLeftButtonDown += (_, x) =>
        {
            int r = (int)(x.GetPosition(list).Y / RH);
            if (r < rows.Count && rows[r].Mine is { } m && x.GetPosition(list).X > list.ActualWidth - 32)
            {
                x.Handled = true; if (mineArmed != r) { mineArmed = r; list.InvalidateVisual(); return; }
                try { MyPatterns.Remove(m); } catch (Exception z) when (z is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { win.Fail(z); } Fill(); return;
            }
            mineArmed = -1; Pick((int)(x.GetPosition(list).Y / RH)); if (x.ClickCount == 2) Pop.Close(); x.Handled = true; };

        var top = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 0, 0, 10) }; var lens = new List<(int n, FlatButton b)>(); void Lens() { foreach (var (n, b) in lens) b.On = go.Bars == n; }
        top.Children.Add(Theme.Label($"{e.Map.Bar(go.Start).bar + 1}小節から　長さ ", 13, Theme.Sub)); foreach (int n in new[] { 1, 2, 4, 8, 16 }.Append(go.Bars).Distinct().Order()) { int k = n; var b = new FlatButton(n + "小節", () => { go.Bars = k; Lens(); Again(); }) { Margin = new(0, 0, -1, 0) }; lens.Add((n, b)); top.Children.Add(b); } Lens();
        if (drum) { FlatButton f = null!; f = new("最後にフィル", () => { go.Fill = !go.Fill; f.On = go.Fill; Again(); }, "最後の小節の後ろ半分をフィルにします") { Margin = new(14, 0, 0, 0) }; top.Children.Add(f); }
        var body = new StackPanel { Orientation = Orientation.Horizontal, Children = { fams, sv } };
        if (!drum)
        {
            var src = new List<(string s, int source, int prog)>(); if (go.HasSelection) src.Add(("選んだ音の和音", 0, 0)); if (go.HasSong) src.Add(("曲に合わせる", 1, 0)); for (int i = 0; i < Patterns.Progressions.Length; i++) src.Add((Patterns.Progressions[i].name, 2, i));
            var ch = new Surface { Width = 180, Height = LH, Margin = new(12, 0, 0, 0) }; ch.Draw = (d, w, h) => { Theme.Put(d, "和音", 10, 12, 12, Theme.Sub, true); for (int i = 0; i < src.Count; i++) { double y = 26 + i * 28; bool on = src[i].source == go.Source && (go.Source != 2 || src[i].prog == go.Prog); if (on) d.DrawRectangle(Theme.Ink, null, new(0, y, w, 27)); Theme.Put(d, src[i].s, 10, y + 14, 13, on ? Theme.White : Theme.Ink); } };
            ch.MouseLeftButtonDown += (_, x) => { int i = (int)((x.GetPosition(ch).Y - 26) / 28); if (x.GetPosition(ch).Y < 26 || i >= src.Count) return; go.Source = src[i].source; go.Prog = src[i].prog; ch.InvalidateVisual(); Again(); }; body.Children.Add(ch);
        }
        names.Draw = (d, w, h) => Theme.Put(d, go.ChordNames(), 0, h / 2, 12.5, Theme.Sub, max: w);
        var done = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; done.Children.Add(new FlatButton("やめる", () => { keep = false; Pop.Close(); }, "元に戻して閉じる（Esc）")); done.Children.Add(new FlatButton("これにする", Pop.Close, "このまま閉じる（Enter、外をクリック）") { On = true, Margin = new(0) });
        var bottom = new DockPanel { Margin = new(0, 10, 0, 0) }; DockPanel.SetDock(done, Dock.Right); bottom.Children.Add(done); bottom.Children.Add(Theme.Label("クリック: 入れて鳴らす。この範囲にある音と置き換わります", 11.5, Theme.Sub));
        var root = new StackPanel { Margin = new(14), Children = { top, body }, Focusable = true, FocusVisualStyle = null }; if (!drum) root.Children.Add(names); root.Children.Add(bottom);
        root.PreviewKeyDown += (_, x) =>
        {
            int c = go.Now == null ? -1 : rows.IndexOf(go.Now); if (x.Key is Key.Down or Key.Up) { int i = Math.Clamp(c + (x.Key == Key.Down ? 1 : -1), 0, rows.Count - 1); Pick(i); if (i * RH < sv.VerticalOffset || (i + 1) * RH > sv.VerticalOffset + LH) sv.ScrollToVerticalOffset(Math.Max(0, i * RH - LH / 2)); x.Handled = true; }
            else if (x.Key == Key.Enter) { Pop.Close(); x.Handled = true; } else if (x.Key == Key.Escape) { keep = false; Pop.Close(); x.Handled = true; } else if (x.Key == Key.Space) { if (e.Seq.Playing) e.Stop(); else Again(); x.Handled = true; }
        };
        Fill(); Pop.Show(root, at, above: true, closed: () => { go.Finish(keep); if (keep && go.Now != null) win.Say("入れた音は選ばれたままです。表情や ↑↓ がまとめて効きます"); });
        root.Dispatcher.BeginInvoke(() => { root.Focus(); Keyboard.Focus(root); }, System.Windows.Threading.DispatcherPriority.Input);
    }
}
