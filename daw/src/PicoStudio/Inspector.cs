using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PicoStudio;

/// <summary>The selected track's sound at the right, the effects of the whole song below it.</summary>
public sealed class Inspector : Border
{
    readonly Editor e; readonly MainWindow win; readonly StackPanel st = new() { Margin = new(14, 10, 12, 14) }; readonly Surface tone = new() { Height = 44, Cursor = Cursors.Hand }, scope = new() { Height = 74 }; readonly List<Surface> all = []; readonly FlatButton mono, chan, port;
    readonly List<UIElement> melodic = [];
    static readonly string[] Reverbs = ["部屋 小", "部屋 中", "部屋 大", "ホール 1", "ホール 2", "プレート", "ディレイ", "パンディレイ"], Choruses = ["コーラス 1", "コーラス 2", "コーラス 3", "コーラス 4", "フィードバック", "フランジャー", "短いディレイ", "短いディレイ FB"], Delays = ["ディレイ 1", "ディレイ 2", "ディレイ 3", "ディレイ 4", "左右 1", "左右 2", "左右 3", "左右 4", "左右交互", "左右と残響"];

    public Inspector(Editor e, MainWindow w)
    {
        this.e = e; win = w; BorderBrush = Theme.Ink; BorderThickness = new(1, 0, 0, 0); Background = Theme.Bg; Child = new ScrollViewer { Content = st, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        tone.Draw = (d, W, H) => { if (e.Sel is not { } t) return; Theme.Box(d, new(0, 0, W, H), tone.IsMouseOver ? Theme.Pale : Theme.White, Theme.InkPen); d.DrawRectangle(Theme.Of(t), null, new(1, 1, 8, H - 2)); Theme.Put(d, Tones.Name(t), 20, H / 2, 18, null, true, max: W - 60); Icons.Draw(d, Icon.Down, W - 18, H / 2, Theme.Ink); };
        tone.MouseEnter += (_, _) => tone.InvalidateVisual(); tone.MouseLeave += (_, _) => tone.InvalidateVisual(); tone.MouseLeftButtonUp += (_, _) => w.ChooseTone(); tone.ToolTip = "音色を選ぶ（T）";
        scope.Draw = Scope; Head("音色"); st.Children.Add(tone); all.Add(tone);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 6, 0, 8) }; row.Children.Add(new FlatButton("", () => StepTone(-1), "前の音色", Icon.Left)); row.Children.Add(new FlatButton("", () => StepTone(1), "次の音色", Icon.Right)); row.Children.Add(chan = new FlatButton("", ChannelMenu, "MIDI チャンネル")); row.Children.Add(port = new FlatButton("", PortMenu, "このトラックだけ別の機器で鳴らす")); st.Children.Add(row);
        st.Children.Add(scope); var cap = Theme.Label("いま出ている音（20ミリ秒）", 11, Theme.Sub); cap.Margin = new(0, 4, 0, 0); st.Children.Add(cap);

        Head("おまかせ"); var auto = Bar("表情", () => e.Sel?.Auto ?? 0, v => { e.Sel!.Auto = v; e.Touch(); }, 0, 100, 0, "長い音に自然なビブラートと抑揚、フレーズに強弱を付けます。譜面は書き換えません"); melodic.Add(auto);
        Bar("人間っぽさ", () => e.Sel?.Human ?? 0, v => { e.Sel!.Human = v; e.Touch(); }, 0, 100, 0, "タイミングと強さをわずかに揺らします。譜面は書き換えません");
        Head("音作り", "元に戻す", () => { if (e.Sel is not { } t) return; foreach (int cc in new[] { 74, 71, 73, 75, 72, 76, 77, 78, 5, 65 }) e.SetCc(t, cc, Track.Default(cc)); e.Commit(); });
        Cc("明るさ", 74, "フィルタの開き具合"); Cc("響き", 71, "フィルタの共振"); Cc("立ち上がり", 73, "左: 鋭い　右: ゆっくり"); Cc("減衰", 75, "弾いてから落ち着くまで"); Cc("余韻", 72, "鍵を離したあと");
        melodic.Add(Cc("揺れの速さ", 76, "ビブラートの速さ")); melodic.Add(Cc("揺れの深さ", 77, "いつも付いているビブラート")); melodic.Add(Cc("揺れの遅れ", 78, "ビブラートが始まるまで"));
        melodic.Add(Bar("すべり", () => e.Sel?.Get(5) ?? 0, v => { e.SetCc(e.Sel!, 5, v); e.SetCc(e.Sel!, 65, v > 0 ? 127 : 0); }, 0, 127, 0, "前の音から滑らかにつながる（ポルタメント）"));
        melodic.Add(Bar("ベンド幅", () => e.Sel?.BendRange ?? 2, v => { e.Sel!.BendRange = v; e.ResendTrack(e.Sel); e.Touch(); }, 1, 24, 2, "ピッチベンドで動く幅（半音）"));
        Head("送り"); Cc("残響", 91, "リバーブへ送る量"); Cc("コーラス", 93, "コーラスへ送る量"); Cc("ディレイ", 94, "ディレイへ送る量");
        mono = new("", null);

        Head("曲全体の効果");
        Fx("リバーブ", Reverbs, () => e.P.Fx.Reverb ?? 4, v => { e.P.Fx.Reverb = v; e.P.Fx.ReverbLevel = e.P.Fx.ReverbTime = null; }); FxBar("量", () => e.P.Fx.ReverbLevel ?? 64, v => e.P.Fx.ReverbLevel = v); FxBar("長さ", () => e.P.Fx.ReverbTime ?? 64, v => e.P.Fx.ReverbTime = v);
        Fx("コーラス", Choruses, () => e.P.Fx.Chorus ?? 2, v => { e.P.Fx.Chorus = v; e.P.Fx.ChorusLevel = null; }); FxBar("量", () => e.P.Fx.ChorusLevel ?? 64, v => e.P.Fx.ChorusLevel = v);
        Fx("ディレイ", Delays, () => e.P.Fx.Delay ?? 0, v => { e.P.Fx.Delay = v; e.P.Fx.DelayLevel = null; }); FxBar("量", () => e.P.Fx.DelayLevel ?? 64, v => e.P.Fx.DelayLevel = v);
        Bar("低音", () => (e.P.Fx.EqLow ?? 64) - 64, v => { e.P.Fx.EqLow = v + 64; e.SendFx(); e.Touch(); }, -12, 12, 0, "イコライザ（dB）"); Bar("高音", () => (e.P.Fx.EqHigh ?? 64) - 64, v => { e.P.Fx.EqHigh = v + 64; e.SendFx(); e.Touch(); }, -12, 12, 0, "イコライザ（dB）");
        FxBar("全体の音量", () => e.P.Fx.Volume ?? 127, v => e.P.Fx.Volume = v, 127);
    }
    void Head(string s, string? act = null, Action? go = null)
    {
        var g = new DockPanel { Margin = new(0, st.Children.Count == 0 ? 0 : 14, 0, 5) }; if (act != null) { var b = new FlatButton(act, go) { Height = 20, Size = 11.5, Frame = false, Margin = new(0) }; DockPanel.SetDock(b, Dock.Right); g.Children.Add(b); }
        g.Children.Add(Theme.Label(s, 14, null, true)); st.Children.Add(g);
    }
    ValueBar Bar(string n, Func<int> get, Action<int> set, int min, int max, int def, string? tip = null) { var b = new ValueBar(n, get, v => { if (e.Sel != null) set(v); }, def, tip) { Min = min, Max = max, Done = e.Commit }; st.Children.Add(b); all.Add(b); return b; }
    ValueBar Cc(string n, int cc, string tip) => Bar(n, () => e.Sel?.Get(cc) ?? Track.Default(cc), v => e.SetCc(e.Sel!, cc, v), 0, 127, Track.Default(cc), tip);
    void FxBar(string n, Func<int> get, Action<int> set, int def = 64) => Bar(n, get, v => { set(v); e.SendFx(); e.Touch(); }, 0, 127, def);
    void Fx(string n, string[] names, Func<int> get, Action<int> set)
    {
        var s = new Surface { Height = 26, Margin = new(0, 6, 0, 0), Cursor = Cursors.Hand }; s.Draw = (d, w, h) => { Theme.Put(d, n, 0, h / 2, 12.5); Theme.Box(d, new(78, 1, w - 78, h - 2), Theme.White, Theme.EdgePen); Theme.Put(d, names[Math.Clamp(get(), 0, names.Length - 1)], 86, h / 2, 12.5); Icons.Draw(d, Icon.Down, w - 12, h / 2, Theme.Sub); };
        s.MouseLeftButtonUp += (_, _) => Pop.Menu(names.Select((x, i) => new Item(x, () => { set(i); e.SendFx(); e.Commit(); }, Check: i == get())), s); st.Children.Add(s); all.Add(s);
    }
    void StepTone(int d)
    {
        if (e.Sel is not { } t) return;
        if (t.Drum > 0) { int i = Array.FindIndex(Tones.Kits, k => k.prog == t.Prog); e.SetTone(t, 0, Tones.Kits[(i + d + Tones.Kits.Length) % Tones.Kits.Length].prog); }
        else { var l = Tones.All.Where(x => x.Bank == 96 == (t.Bank == 96)).ToList(); int i = l.FindIndex(x => x.Bank == t.Bank && x.Prog == t.Prog); var n = l[(i + d + l.Count) % l.Count]; e.SetTone(t, n.Bank, n.Prog); }
        win.Sample(t); e.Commit();
    }
    void ChannelMenu() { if (e.Sel is { } t) Pop.Menu(Enumerable.Range(0, 16).Select(c => new Item($"チャンネル {c + 1}" + (c == 9 ? "（ドラム）" : ""), () => { t.Channel = c; t.Drum = c == 9 ? 1 : 0; e.Commit(); e.Seq.SendSetup(); }, Check: t.Channel == c, Key: e.P.Tracks.Any(o => o != t && o.Channel == c) ? "使用中" : "")).Concat([Item.Line, new("ドラムとして使う", () => { t.Drum = t.Drum > 0 ? 0 : t.Channel == 9 ? 1 : 2; t.Prog = 0; t.Bank = 0; e.Commit(); e.Seq.SendSetup(); }, Check: t.Drum > 0)]), chan); }
    void PortMenu() { if (e.Sel is { } t) Pop.Menu(new[] { new Item("全体の出力と同じ", () => { t.Port = null; e.Commit(); e.Seq.SendSetup(); }, Check: t.Port == null) }.Concat(new[] { Hub.BuiltinName }.Concat(e.Hub.Names).Select(n => new Item(n, () => { t.Port = n; e.Commit(); e.Seq.SendSetup(); }, Check: t.Port == n))), port); }

    void Scope(DrawingContext d, double w, double h)
    {
        Theme.Box(d, new(0, 0, w, h), Theme.White, Theme.InkPen); d.DrawRectangle(Theme.Pale, null, new(1, h / 2, w - 2, 1)); var s = e.Hub.Builtin.Scope; const int N = 958; int start = e.Hub.Builtin.ScopePos - 2 * N + 8192;
        for (int i = 0; i < N; i++) if (s[start + i & 4095] < 0 && s[start + i + 1 & 4095] >= 0) { start += i; break; }
        var g = new StreamGeometry(); using (var q = g.Open()) { int n = (int)w - 4; for (int i = 0; i <= n; i++) { double v = Math.Clamp(s[start + i * N / Math.Max(1, n) & 4095] * 1.6, -1, 1), y = h / 2 - v * (h / 2 - 4); if (i == 0) q.BeginFigure(new(2, y), false, false); else q.LineTo(new(2 + i, y), true, false); } }
        g.Freeze(); d.DrawGeometry(null, scopePen, g);
    }
    static readonly Pen scopePen = Theme.P(Theme.Ch[2], 1.5);
    public void Tick() => scope.InvalidateVisual();
    public void Update()
    {
        var t = e.Sel; foreach (var s in all) { if (s is ValueBar b) { b.IsEnabled = t != null; } s.InvalidateVisual(); }
        bool drum = t?.Drum > 0; foreach (var m in melodic) m.Visibility = drum ? Visibility.Collapsed : Visibility.Visible;
        chan.Text = t == null ? "" : $"CH {t.Channel + 1}"; port.Text = t?.Port == null ? "出力: 共通" : t.Port.Length > 12 ? t.Port[..11] + "…" : t.Port;
    }
}

/// <summary>Picking a sound: families at the left, sounds at the right; a click plays it at once.</summary>
public static class ToneBrowser
{
    static int page;
    public static void Show(Editor e, MainWindow win, UIElement at)
    {
        if (e.Sel is not { } t) return; int b0 = t.Bank, p0 = t.Prog; bool drum = t.Drum > 0; if (!drum) page = b0 == 96 ? 1 : 0; int fam = t.Prog / 8; string find = "";
        var list = new Surface { Width = 330 }; var fams = new Surface { Width = 160, Height = 16 * 28 }; var sv = new ScrollViewer { Content = list, Height = 16 * 28, Width = 344, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; List<(int bank, int prog, string name, int voices, string? head)> rows = [];
        var box = new TextBox { Width = 170, VerticalAlignment = VerticalAlignment.Center }; FlatButton a = null!, b = null!; int hot = -1;
        void Fill()
        {
            rows.Clear();
            if (drum) foreach (var (prog, _, name) in Tones.Kits) rows.Add((0, prog, name + " Kit", 0, null));
            else
            {
                int last = -1; foreach (var x in Tones.All)
                {
                    if (x.Bank == 96 != (page == 1)) continue; if (find != "" && !x.Name.Contains(find, StringComparison.OrdinalIgnoreCase) && !Tones.Families[x.Prog / 8].Contains(find)) continue;
                    if (x.Prog / 8 != last) { last = x.Prog / 8; rows.Add((-1, last, "", 0, Tones.Families[last])); } rows.Add((x.Bank, x.Prog, x.Name, x.Voices, null));
                }
            }
            list.Height = Math.Max(20, rows.Count * 28); list.InvalidateVisual(); fams.InvalidateVisual(); if (a != null) { a.On = page == 0; b.On = page == 1; }
        }
        int Cur() => rows.FindIndex(r => r.head == null && r.bank == t.Bank && r.prog == t.Prog);
        void Jump(int i) { if (i >= 0) sv.ScrollToVerticalOffset(Math.Max(0, i * 28 - 120)); }
        void Pick(int i) { if (i < 0 || i >= rows.Count || rows[i].head != null) return; e.SetTone(t, rows[i].bank, rows[i].prog); fam = rows[i].prog / 8; win.Sample(t); list.InvalidateVisual(); fams.InvalidateVisual(); }
        list.Draw = (d, w, h) =>
        {
            int i0 = (int)(sv.VerticalOffset / 28), cur = Cur();
            for (int i = i0; i < Math.Min(rows.Count, i0 + 19); i++)
            {
                var r = rows[i]; double y = i * 28; if (r.head != null) { Theme.Put(d, r.head, 10, y + 16, 12, Theme.Sub, true); d.DrawRectangle(Theme.Pale, null, new(10, y + 26, w - 20, 1)); continue; }
                bool on = i == cur; if (on || i == hot) d.DrawRectangle(on ? Theme.Ink : Theme.Pale, null, new(4, y + 1, w - 8, 26)); Brush c = on ? Theme.White : Theme.Ink; bool v = !drum && page == 0 && r.bank > 0;
                Theme.Put(d, drum ? "" : (r.prog + 1).ToString(), 36, y + 14, 12, on ? Theme.White : Theme.Off, a: 1); Theme.Put(d, r.name, drum ? 16 : v ? 60 : 46, y + 14, 14, c); if (!drum) Theme.Put(d, new string('■', r.voices), w - 14, y + 14, 8, on ? Theme.White : Theme.Rule, a: 1);
            }
        };
        fams.Draw = (d, w, h) => { for (int i = 0; i < 16; i++) { bool on = i == fam && find == ""; if (on) d.DrawRectangle(Theme.Ink, null, new(0, i * 28, w - 6, 27)); d.DrawRectangle(Theme.Ch[i], null, new(0, i * 28 + 2, 5, 23)); Theme.Put(d, Tones.Families[i], 14, i * 28 + 14, 13, on ? Theme.White : Theme.Ink); } };
        sv.ScrollChanged += (_, _) => list.InvalidateVisual();
        list.MouseMove += (_, x) => { int i = (int)(x.GetPosition(list).Y / 28); if (i != hot) { hot = i; list.InvalidateVisual(); } }; list.MouseLeave += (_, _) => { hot = -1; list.InvalidateVisual(); };
        list.MouseLeftButtonDown += (_, x) => { Pick((int)(x.GetPosition(list).Y / 28)); if (x.ClickCount == 2) Pop.Close(); x.Handled = true; };
        fams.MouseLeftButtonDown += (_, x) => { fam = Math.Clamp((int)(x.GetPosition(fams).Y / 28), 0, 15); if (find != "") box.Text = ""; Fill(); int i = rows.FindIndex(r => r.head == Tones.Families[fam]); if (i >= 0) sv.ScrollToVerticalOffset(i * 28); };
        box.TextChanged += (_, _) => { find = box.Text.Trim(); Fill(); };
        var top = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 0, 0, 10) };
        a = new("GM / GS", () => { page = 0; Fill(); Jump(Cur()); }); b = new("リング変調（バンク96）", () => { page = 1; Fill(); Jump(Cur()); }, "2つの波形の掛け算だけで作った、このシンセ独自の128音色"); if (!drum) { top.Children.Add(a); top.Children.Add(b); top.Children.Add(Theme.Label("  探す ", 13, Theme.Sub)); top.Children.Add(box); }
        var body = new StackPanel { Orientation = Orientation.Horizontal }; if (!drum) body.Children.Add(fams); body.Children.Add(sv);
        var root = new StackPanel { Margin = new(14), Children = { top, body, new Border { Height = 8 }, Theme.Label(drum ? "クリック: 選んで試聴　Enter: 決定　Esc: 元に戻す" : "クリック: 選んで試聴（鍵盤でも弾けます）　↑↓: 前後　Enter: 決定　Esc: 元に戻す　■: 1音で使う発音数", 11.5, Theme.Sub) } }; if (drum) sv.Height = Tones.Kits.Length * 28;
        root.Focusable = true; root.FocusVisualStyle = null;
        root.PreviewKeyDown += (_, x) =>
        {
            int c = Cur(); if (x.Key is Key.Down or Key.Up) { int s = x.Key == Key.Down ? 1 : -1, i = c < 0 ? 0 : c + s; while (i >= 0 && i < rows.Count && rows[i].head != null) i += s; if (i >= 0 && i < rows.Count) { Pick(i); Jump(i); } x.Handled = true; }
            else if (x.Key == Key.Enter) { Pop.Close(); x.Handled = true; } else if (x.Key == Key.Escape) { e.SetTone(t, b0, p0); Pop.Close(); x.Handled = true; }
        };
        Fill(); Pop.Show(root, at, closed: e.Commit); root.Dispatcher.BeginInvoke(() => { root.Focus(); Keyboard.Focus(root); Jump(Cur()); }, System.Windows.Threading.DispatcherPriority.Input);
    }
}
