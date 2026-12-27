using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace PicoStudio;

public sealed class Settings
{
    public string? Output { get; set; }
    public List<string> InputsOff { get; set; } = [];
    public List<string> Recent { get; set; } = [];
    public double W { get; set; } = 1500; public double H { get; set; } = 920; public bool Max { get; set; } public bool CountIn { get; set; } = true; public double Volume { get; set; } = 1;
    static string PathOf => Path.Combine(App.DataDir, "settings.json");
    public static Settings Load() { try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathOf)) ?? new(); } catch (Exception x) when (x is IOException or JsonException or UnauthorizedAccessException) { return new(); } }
    public void Save() { try { File.WriteAllText(PathOf, JsonSerializer.Serialize(this)); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { } }
}

public sealed class MainWindow : Window
{
    public readonly Editor E; public readonly PianoRoll Roll; public readonly ArrangeView Arr; public readonly MonitorView Mon; public readonly Inspector Insp; public TimeView Active;
    readonly Settings set = Settings.Load(); readonly bool scripted; string hint = "", say = ""; long sayUntil;
    readonly FlatButton play, rec, loop, metro, cap, step, keys, undo, redo, outB, patB, tabRoll, tabMon, grid, snap, chord, scale; readonly Surface pos, tempo, foot; readonly ValueBar[] nu = new ValueBar[6]; readonly DockPanel nuRow; readonly StackPanel rollTools = new() { Orientation = Orientation.Horizontal }; readonly TextBlock nuHint; readonly Border lower;
    readonly DispatcherTimer slow; int ticks; bool pcKeys; int octave = 60; readonly Dictionary<Key, int> pcDown = []; static string AutoFile => Path.Combine(App.DataDir, "autosave.pstudio");

    public MainWindow(string[] args)
    {
        scripted = args.Contains("--script"); E = new(a => Dispatcher.BeginInvoke(a, DispatcherPriority.Send)); Title = "Pico Studio"; Background = Theme.Bg; UseLayoutRounding = true; FontFamily = Theme.Font; MinWidth = 1100; MinHeight = 620;
        Width = Math.Min(set.W, SystemParameters.WorkArea.Width); Height = Math.Min(set.H, SystemParameters.WorkArea.Height); WindowStartupLocation = WindowStartupLocation.CenterScreen; if (set.Max && !scripted) WindowState = WindowState.Maximized; Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/app.ico"));
        if (scripted) { Width = 1500; Height = 920; WindowStartupLocation = WindowStartupLocation.Manual; Left = -9000; Top = 0; ShowActivated = false; ShowInTaskbar = false; }
        E.CountIn = set.CountIn; E.Hub.Builtin.Volume = (float)set.Volume; E.Inputs.Disabled.UnionWith(set.InputsOff);
        Roll = new(E, this); Arr = new(E, this); Mon = new(E); Insp = new(E, this) { Width = 296 }; Active = Roll;

        // ---- top: transport
        var top = new DockPanel { Height = 50, Background = Theme.White, LastChildFill = false }; var l = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(12, 0, 0, 0) }; var r = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 0, 6, 0) }; DockPanel.SetDock(r, Dock.Right); top.Children.Add(r); top.Children.Add(l);
        l.Children.Add(play = new("", () => { E.Toggle(); }, "再生 / 停止（スペース）", PicoStudio.Icon.Play, 46)); l.Children.Add(rec = new("", ToggleRec, "録音（R）。選んだトラックに、弾いたものを重ねます", PicoStudio.Icon.Rec, 40) { OnColor = Theme.Red });
        l.Children.Add(loop = new("", () => { E.P.Loop = !E.P.Loop; E.Commit(); }, "繰り返し（L）。範囲は目盛りをドラッグして決めます", PicoStudio.Icon.Loop, 40)); l.Children.Add(metro = new("", () => { E.Seq.Metronome = !E.Seq.Metronome; Refresh(); }, "メトロノーム（M）", PicoStudio.Icon.Metro, 40));
        pos = new() { Width = 206, Height = 50 }; pos.Draw = (d, w, h) => { int t = E.Seq.Position; var b = E.Map.Bar(t); Theme.Put(d, $"{b.bar + 1}", 58, h / 2, 26, E.Seq.CountingIn ? Theme.Red : Theme.Ink, true, 1); Theme.Put(d, $". {b.beat + 1}", 62, h / 2, 26, E.Seq.CountingIn ? Theme.Red : Theme.Ink, true); int s = (int)E.Map.Sec(t); Theme.Put(d, $"{s / 60}:{s % 60:00}", 190, h / 2 + 2, 16, Theme.Sub, a: 1); }; l.Children.Add(pos);
        tempo = new() { Width = 176, Height = 50, Cursor = Cursors.SizeNS, ToolTip = "テンポ: 上下にドラッグ、ダブルクリックで入力　拍子: クリック" }; tempo.Draw = (d, w, h) => { int t = E.Seq.Position; Theme.Put(d, "テンポ", 0, h / 2 + 2, 12, Theme.Sub); Theme.Put(d, $"{E.Map.Bpm(t):0.#}", 92, h / 2, 20, null, true, 1); var (n, q) = E.Map.Signature(t); Theme.Box(d, new(110, 12, 50, 26), Theme.White, Theme.EdgePen); Theme.Put(d, $"{n}/{q}", 135, h / 2, 14, a: .5); }; l.Children.Add(tempo); TempoInput();
        l.Children.Add(cap = new("さっきの演奏を取り込む", () => { if (E.Capture()) Say("直前に弾いた演奏を音符にしました"); else Say("まだ何も弾いていません。鍵盤で弾いてから押してください"); }, "録音していなくても、直前に弾いたものを選んだトラックに書き込みます（C）", PicoStudio.Icon.Capture)); l.Children.Add(step = new("ステップ入力", () => { E.Step = !E.Step; Refresh(); }, "止めたまま鍵盤を弾くと、グリッド1つずつ進みながら書き込みます", PicoStudio.Icon.Step)); l.Children.Add(keys = new("PC鍵盤", () => { pcKeys = !pcKeys; Refresh(); Hint(""); if (pcKeys) Say("A W S E D F T G Y H U J K で弾けます　Z / X でオクターブ"); }, "パソコンのキーボードで弾く（K）", PicoStudio.Icon.Keys));
        r.Children.Add(undo = new("", E.Undo, "元に戻す（Ctrl+Z）", PicoStudio.Icon.Undo)); r.Children.Add(redo = new("", E.Redo, "やり直す（Ctrl+Y）", PicoStudio.Icon.Redo)); FlatButton file = null!; r.Children.Add(file = new("ファイル ▾", () => FileMenu(file))); r.Children.Add(outB = new("", OutMenu, "音を出す先と MIDI 入力"));

        // ---- lower half
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Height = 38, Margin = new(12, 0, 0, 0) };
        var bar = tabs; bar.Children.Add(tabRoll = new("ピアノロール", ShowRoll) { Margin = new(0) }); bar.Children.Add(tabMon = new("モニタ", ShowMon, "16チャンネルの様子") { Margin = new(-1, 0, 18, 0) }); bar.Children.Add(rollTools); bar = rollTools; bar.Children.Add(grid = new("", GridMenu, "マス目の細かさ")); bar.Children.Add(snap = new("吸着", () => { E.Snap = !E.Snap; Refresh(); }, "マス目に合わせる（N）")); bar.Children.Add(chord = new("", () => Pop.Menu(new[] { (1, "単音"), (3, "3和音"), (4, "4和音") }.Select(x => new Item(x.Item2, () => { E.ChordSize = x.Item1; Refresh(); }, Check: E.ChordSize == x.Item1)), chord), "クリック1回で置く音の数。調を選ぶと、調に合った和音になります")); bar.Children.Add(scale = new("", ScaleMenu, "調の音を明るく表示します")); FlatButton tidy = null!; bar.Children.Add(tidy = new("整える ▾", () => TidyMenu(tidy), "選んだ音（なければトラック全体）をまとめて直す"));
        FlatButton ghost = null!; bar.Children.Add(ghost = new("他のトラック", () => { Roll.Ghosts = !Roll.Ghosts; ghost!.On = Roll.Ghosts; Roll.Redraw(); }, "他のトラックの音を薄く重ねて表示します") { On = true }); bar.Children.Add(patB = new("パターン", () => Patterns(), "ドラム、アルペジオ、和音の刻み、ベースの型を入れる（P）"));
        nuRow = new() { Height = 34, Margin = new(12, 0, 12, 0), LastChildFill = true }; var nl = new StackPanel { Orientation = Orientation.Horizontal }; nl.Children.Add(Theme.Label("表情", 13, null, true)); FlatButton preset = null!; nl.Children.Add(preset = new("型 ▾", () => PresetMenu(preset), "よく使う表情の組み合わせ") { Height = 24, Margin = new(10, 0, 14, 0) }); nuRow.Children.Add(nl); nuHint = Theme.Label("音を選ぶと、ビブラートやしゃくりを横のドラッグだけで付けられます。", 12.5, Theme.Sub); var ng = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
        string[] tips = ["だんだん深くなる揺れ。遅れて始まります", "少し下の高さから入る", "音の終わりで下に落とす", "前の音からすべらせてつなぐ", "右: だんだん強く　左: だんだん弱く（1音の中で）", "真ん中でふくらむ"];
        for (int i = 0; i < 6; i++) { int k = i; ng.Children.Add(nu[i] = new(Nuance.Names[i], () => E.Selected().Select(x => x.n.X[k]).FirstOrDefault(), v => { E.SetNuance(k, v); E.Touch(); }, 0, tips[i]) { Min = i == 4 ? -100 : 0, Max = 100, LabelW = i is 3 or 0 ? 70 : 60, Margin = new(0, 0, 10, 0), Done = E.Commit, VerticalAlignment = VerticalAlignment.Center }); }
        nuRow.Children.Add(new Grid { Children = { ng, nuHint } });
        lower = new Border { Child = Roll }; var low = new DockPanel(); foreach (var x in new FrameworkElement[] { tabs, nuRow }) { DockPanel.SetDock(x, Dock.Top); low.Children.Add(x); } low.Children.Add(lower);

        var mid = new Grid(); mid.RowDefinitions.Add(new() { Height = new(0.62, GridUnitType.Star), MinHeight = 90 }); mid.RowDefinitions.Add(new() { Height = GridLength.Auto }); mid.RowDefinitions.Add(new() { MinHeight = 200 }); var sp = new GridSplitter { Height = 6, HorizontalAlignment = HorizontalAlignment.Stretch, Background = Theme.Bg, BorderBrush = Theme.Ink, BorderThickness = new(0, 1, 0, 0), Focusable = false }; Grid.SetRow(sp, 1); Grid.SetRow(low, 2); mid.Children.Add(Arr); mid.Children.Add(sp); mid.Children.Add(low);
        foot = new() { Height = 30 }; foot.Draw = Foot; var root = new DockPanel(); void Dk(UIElement x, Dock k) { DockPanel.SetDock(x, k); root.Children.Add(x); } Dk(top, Dock.Top); Dk(new Border { Height = 2, Background = Theme.Ink }, Dock.Top); Dk(foot, Dock.Bottom); Dk(Insp, Dock.Right); root.Children.Add(mid); Content = root;

        SizeChanged += (_, _) => { bool wide = ActualWidth >= 1400; cap.Text = wide ? "さっきの演奏を取り込む" : "取り込む"; step.Text = wide ? "ステップ入力" : ""; keys.Text = wide ? "PC鍵盤" : ""; }; E.Changed += Refresh; E.Message += Say; AllowDrop = true; Drop += (_, a) => { if (a.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } f && Sure()) Open(f[0]); };
        PreviewKeyDown += (_, a) => { if (a.OriginalSource is TextBox) return; var k = a.Key == Key.System ? a.SystemKey : a.Key; if (OnKey(k, Keyboard.Modifiers, a.IsRepeat)) a.Handled = true; }; PreviewKeyUp += (_, a) => KeyUpPc(a.Key); Deactivated += (_, _) => { foreach (var k in pcDown.Keys.ToList()) KeyUpPc(k); };
        Pop.Watch(this); SourceInitialized += (_, _) => System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(this).Handle)!.AddHook(Tilt);
        CompositionTarget.Rendering += (_, _) => Frame(); slow = new() { Interval = TimeSpan.FromMilliseconds(500) }; slow.Tick += (_, _) => Slow(); DpiChanged += (_, a) => { Theme.Dpi = a.NewDpi.PixelsPerDip; };
        Loaded += (_, _) => { Theme.Dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip; bool quiet = args.Contains("--builtin"); E.Hub.Choose(quiet ? Hub.BuiltinName : set.Output); E.Hub.Refresh(); E.Inputs.Refresh(true); E.Seq.SendSetup(); slow.Start(); Refresh(); Start(args); };
        Closing += (_, a) => { if (!scripted && !Sure()) { a.Cancel = true; return; } set.Max = WindowState == WindowState.Maximized; if (!set.Max) { set.W = Width; set.H = Height; } set.CountIn = E.CountIn; if (!scripted) { set.Save(); TryDelete(AutoFile); } slow.Stop(); E.Dispose(); };
    }
    static void TryDelete(string f) { try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    void Start(string[] args)
    {
        if (scripted) { new UiScript(this, args[Array.IndexOf(args, "--script") + 1]).Run(); return; }
        if (args.FirstOrDefault(a => !a.StartsWith('-')) is { } f && File.Exists(f)) { Open(f); return; }
        if (File.Exists(AutoFile)) { if (Pop.Ask(this, "前回の続き", "前回は保存せずに終わったようです。自動で残した分を開きますか？", "開く", "開かない") == 0) { try { E.Recover(AutoFile, null); Arr.Fit(); } catch (Exception x) { Fail(x); } } }
    }

    /// <summary>WM_MOUSEHWHEEL, which WPF does not pass on: positive is to the right</summary>
    IntPtr Tilt(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool done)
    {
        if (msg != 0x20E) return IntPtr.Zero; int d = (short)(wp.ToInt64() >> 16); var at = new Point((short)lp.ToInt64(), (short)(lp.ToInt64() >> 16)); Pop.Close();
        foreach (var v in new TimeView[] { Arr, Roll }) { if (!v.IsVisible) continue; var p = v.PointFromScreen(at); if (p.X >= 0 && p.Y >= 0 && p.X < v.ActualWidth && p.Y < v.ActualHeight) { v.ScrollX(d / 120.0 * 100); done = true; break; } }
        return done ? 1 : IntPtr.Zero;
    }
    // ---------------------------------------------------------------- regular work
    void Frame()
    {
        E.PollPreview(); if (E.Seq.Playing && !E.Seq.CountingIn && Mouse.LeftButton == MouseButtonState.Released) { int t = E.Seq.Position; Roll.Follow(t); Arr.Follow(t); }
        if ((++ticks & 1) != 0) return; Arr.Tick(); if (lower.Child == Roll) Roll.Tick(); else Mon.Tick(); Insp.Tick(); foot.InvalidateVisual(); if (E.Seq.Playing) { pos.InvalidateVisual(); tempo.InvalidateVisual(); }
    }
    int slowN; bool wasPlaying;
    void Slow()
    {
        if (E.Hub.Refresh()) { E.Seq.SendSetup(); Refresh(); } if (E.Inputs.Refresh()) Refresh();
        if (++slowN % 40 == 0 && !scripted && E.Dirty) try { E.P.Save(AutoFile); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
    }
    public void Refresh()
    {
        if (E.Seq.Playing != wasPlaying) { wasPlaying = E.Seq.Playing; Roll.FollowAgain(); Arr.FollowAgain(); }
        play.Icon = E.Seq.Playing ? PicoStudio.Icon.Stop : PicoStudio.Icon.Play; play.InvalidateVisual(); rec.On = E.Seq.Recording; loop.On = E.P.Loop; metro.On = E.Seq.Metronome; step.On = E.Step; keys.On = pcKeys; undo.IsEnabled = E.CanUndo; redo.IsEnabled = E.CanRedo;
        outB.Text = (E.Hub.Hardware ? E.Hub.DefaultName : Hub.BuiltinName) + " ▾"; tabRoll.On = lower.Child == Roll; tabMon.On = !tabRoll.On; grid.Text = "マス目 " + GridName(E.Grid) + " ▾"; snap.On = E.Snap; chord.Text = (E.ChordSize == 1 ? "単音" : E.ChordSize + "和音") + " ▾"; scale.Text = "調 " + (E.P.Scale == 0 ? "なし" : Tones.PitchClass(E.P.ScaleRoot) + " " + Tones.Scales[E.P.Scale].name) + " ▾";
        rollTools.Visibility = tabRoll.On ? Visibility.Visible : Visibility.Collapsed; bool any = E.Notes.Count > 0; nuRow.Visibility = lower.Child == Roll && !(E.Sel?.Drum > 0) ? Visibility.Visible : Visibility.Collapsed; foreach (var b in nu) { b.Visibility = any ? Visibility.Visible : Visibility.Hidden; if (E.Sel != null) b.Fill = Theme.Of(E.Sel); b.InvalidateVisual(); } nuHint.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
        Title = (E.Dirty ? "● " : "") + SongName + " - Pico Studio"; pos.InvalidateVisual(); tempo.InvalidateVisual(); foot.InvalidateVisual(); Arr.Redraw(); Roll.Redraw(); Mon.Redraw(); Insp.Update();
    }
    string SongName => E.FilePath != null ? Path.GetFileNameWithoutExtension(E.FilePath) : E.P.Title != "" ? E.P.Title : "新しい曲";
    public void Hint(string s) { if (hint != s) { hint = s; foot.InvalidateVisual(); } }
    public void Say(string s) { say = s; sayUntil = Environment.TickCount64 + 5000; foot.InvalidateVisual(); }
    public void Fail(Exception x) { if (IsLoaded) Pop.Ask(this, "うまくいきませんでした", x.Message, "閉じる"); else MessageBox.Show(x.Message, "Pico Studio"); }
    void Foot(DrawingContext d, double w, double h)
    {
        d.DrawRectangle(Theme.White, null, new(0, 0, w, h)); d.DrawRectangle(Theme.Ink, null, new(0, 0, w, 2)); double y = h / 2 + 1; var s = E.Hub.Builtin.State; double x = 14; x += Theme.Put(d, SongName, x, y, 14, max: 220) + 22; string Tm(int t) { int q = (int)E.Map.Sec(t); return $"{q / 60}:{q % 60:00}"; } x += Theme.Put(d, $"{Tm(E.Seq.Position)} / {Tm(E.P.End)}", x, y, 14) + 22;
        string label = E.Hub.Hardware ? Hub.IsPico(E.Hub.DefaultName) ? "実機" : "外部機器" : "内蔵音源"; double lw = Theme.Text(label, 13, Theme.White, true).Width + 24; d.DrawRectangle(E.Hub.Builtin.Error != null ? Theme.Red : Theme.Ink, null, new(x, 5, lw, h - 8)); Theme.Put(d, label, x + 12, y, 13, Theme.White, true); x += lw + 22;
        Theme.Put(d, "発音数", x, y, 13); Theme.Put(d, s.Voices.ToString(), x + 74, y, 14, a: 1); Theme.Put(d, "/ 256", x + 80, y, 13, Theme.Sub); Theme.Box(d, new(x + 122, 9, 110, 14), Theme.White, Theme.EdgePen); d.DrawRectangle(s.Voices > 240 ? Theme.Red : Theme.Sub, null, new(x + 124, 11, 106.0 * Math.Min(256, s.Voices) / 256, 10)); x += 254;
        var ins = E.Inputs.Open; string mi = ins.Count == 0 ? "MIDI鍵盤なし" : ins.Count == 1 ? ins.First() : $"MIDI入力 {ins.Count}台"; d.DrawRectangle(E.Held.Count > 0 ? Theme.Ch[5] : ins.Count > 0 ? Theme.Sub : Theme.Pale, null, new(x, h / 2 - 3, 9, 9)); x += 15 + Theme.Put(d, mi, x + 15, y, 13, ins.Count > 0 ? Theme.Ink : Theme.Off, max: 170) + 24;
        string m = Environment.TickCount64 < sayUntil ? say : E.Hub.Builtin.Error ?? (hint != "" ? hint : pcKeys ? $"PC鍵盤: {Tones.KeyName(octave)} から　Z / X: オクターブ" : "F1: 操作の一覧"); Theme.Put(d, m, w - 14, y, 13, Environment.TickCount64 < sayUntil ? Theme.Ink : Theme.Sub, a: 1, max: Math.Max(60, w - x - 20));
    }

    // ---------------------------------------------------------------- commands
    public void ShowRoll() { lower.Child = Roll; Refresh(); }
    void ShowMon() { lower.Child = Mon; Refresh(); }
    public void ChooseTone() { if (E.Sel != null) ToneBrowser.Show(E, this, Insp.Child is ScrollViewer { Content: StackPanel p } ? p.Children[1] : Insp); }
    /// <summary>A short phrase that shows the sound of a track</summary>
    public void Sample(Track t)
    {
        if (E.Seq.Playing) return; sample++; if (t.Drum > 0) { E.Audition(t, 36, 110, .1); Later(160, () => E.AuditionMore(t, 38, 110, .1)); Later(320, () => E.AuditionMore(t, 42, 100, .1)); return; }
        int k = t.Prog is >= 32 and < 40 ? 36 : 60; E.Audition(t, k, 100, .5); if (t.Prog < 112) { Later(130, () => E.AuditionMore(t, k + 4, 95, .4)); Later(260, () => E.AuditionMore(t, k + 7, 95, .5)); }
    }
    int sample; void Later(int ms, Action a) { int id = sample; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += (_, _) => { t.Stop(); if (id == sample && !E.Seq.Playing) a(); }; t.Start(); }
    /// <summary>at: the tick to begin at, or -1 for the selection or the play position</summary>
    public void Patterns(int at = -1) { if (E.Sel == null) { Say("先にトラックを選んでください"); return; } ShowRoll(); PatternBrowser.Show(E, this, patB, at); }
    /// <summary>Keeps notes of the selected track as a pattern of the user's own</summary>
    public void Register(IEnumerable<(Clip c, Note n)> notes, UIElement under, Point? at = null)
    {
        if (E.Sel is not { } t) return; var l = notes.Select(x => { var n = x.n.Copy(); n.Len = Math.Min(n.Len, x.c.Len - n.Tick); n.Tick += x.c.Start; return n; }).ToList(); if (MyPattern.From(E.P, E.Map, t, l) is not { } m) { Say("音がありません"); return; }
        Pop.Input($"型の名前（{m.Bars}小節）", t.Name.Trim() != "" ? t.Name.Trim() : Tones.Name(t), s => { if (s.Trim() == "") return; m.Name = s.Trim(); try { MyPatterns.Add(m); PatternBrowser.ShowMine(m.Drum); Say($"「{m.Name}」を登録しました。P →「自分の型」から使えます"); } catch (Exception x) when (x is IOException or UnauthorizedAccessException or JsonException) { Fail(x); } }, under, at);
    }
    void ToggleRec() { if (E.Seq.Recording) E.Stop(); else { E.Record(); if (E.Seq.Recording && E.Inputs.Open.Count == 0 && !pcKeys) Say("MIDI 鍵盤が見つかりません。画面の鍵盤か「PC鍵盤」でも弾けます"); } }
    static string GridName(int g) => (Project.Ppq * 4.0 / g) switch { 1 => "1小節", 2 => "2分", 4 => "4分", 8 => "8分", 16 => "16分", 32 => "32分", 6 => "4分3連", 12 => "8分3連", 24 => "16分3連", var x => x.ToString("0.#") };
    void GridMenu() => Pop.Menu(new[] { 1, 2, 4, 8, 16, 32, 6, 12, 24 }.Select(n => new Item(GridName(Project.Ppq * 4 / n), () => { E.Grid = Project.Ppq * 4 / n; Refresh(); }, Check: E.Grid == Project.Ppq * 4 / n)), grid);
    void ScaleMenu() => Pop.Menu(Tones.Scales.Select((s, i) => new Item(s.name, () => { E.P.Scale = i; E.Commit(); }, Check: E.P.Scale == i)).Concat([Item.Line]).Concat(Enumerable.Range(0, 12).Select(k => new Item("主音 " + Tones.PitchClass(k), () => { E.P.ScaleRoot = k; if (E.P.Scale == 0) E.P.Scale = 1; E.Commit(); }, Check: E.P.Scale > 0 && E.P.ScaleRoot == k))), scale);
    void TidyMenu(UIElement at) => Pop.Menu([new("マス目に合わせる", () => E.Quantize(E.Grid), "Q"), new("マス目に半分だけ寄せる", () => E.Quantize(E.Grid, .5)), new("すき間なくつなぐ", E.Legato), new("短く切る", E.Staccato), Item.Line, new("だんだん強く", () => E.Ramp(50, 118)), new("だんだん弱く", () => E.Ramp(112, 45)), new("和音をばらして弾く", () => E.Strum(24)), Item.Line, new("1オクターブ上へ", () => E.Transpose(12), "Shift+↑", Enabled: E.Notes.Count > 0), new("1オクターブ下へ", () => E.Transpose(-12), "Shift+↓", Enabled: E.Notes.Count > 0), new("後ろに繰り返す", E.DuplicateNotes, "Ctrl+D", Enabled: E.Notes.Count > 0), new("選んだ音を型として登録…", () => Register(E.Selected(), at), Enabled: E.Notes.Count > 0)], at);
    void PresetMenu(UIElement at)
    {
        void Use(Nuance x) { if (E.Notes.Count == 0) { Say("先に音を選んでください（Ctrl+A で全部）"); return; } foreach (var (_, n) in E.Selected()) n.X = x; E.Commit(); }
        Pop.Menu([new("歌うように", () => Use(new() { Vib = 45, In = 22, Swell = 35 })), new("しっとり弦楽器", () => Use(new() { Vib = 35, Swell = 60 })), new("ギターソロ", () => Use(new() { Vib = 65, In = 70, Glide = 25 })), new("金管のひと吹き", () => Use(new() { In = 35, Fall = 45, Dyn = 40 })), new("すべるベース", () => Use(new() { Glide = 55 })), new("消えていく", () => Use(new() { Dyn = -85, Vib = 20 })), Item.Line, new("表情を消す", () => Use(default))], at);
    }
    void OutMenu() => Pop.Menu(new[] { new Item("自動（実機があれば実機）", () => SetOut(null), Check: E.Hub.Wanted == null), new Item(Hub.BuiltinName, () => SetOut(Hub.BuiltinName), Check: E.Hub.Wanted == Hub.BuiltinName) }.Concat(E.Hub.Names.Select(n => new Item(n, () => SetOut(n), Check: E.Hub.Wanted == n)))
        .Concat([Item.Line]).Concat(E.Inputs.Names.Count == 0 ? [new Item("MIDI鍵盤はつながっていません", Enabled: false)] : E.Inputs.Names.Select(n => new Item("入力: " + n, () => { if (!E.Inputs.Disabled.Remove(n)) E.Inputs.Disabled.Add(n); set.InputsOff = [.. E.Inputs.Disabled]; E.Inputs.Refresh(true); Refresh(); }, Check: !E.Inputs.Disabled.Contains(n))))
        .Concat([Item.Line, new Item("録音の前に1小節数える", () => E.CountIn = !E.CountIn, Check: E.CountIn), new Item("録音をマス目に合わせる", () => E.RecQuantize = !E.RecQuantize, Check: E.RecQuantize), Item.Line, new Item("音が止まらないとき（全部止める）", E.Seq.Panic, "Esc 2回")]), outB);
    void SetOut(string? n) { E.Seq.Stop(); set.Output = n; E.Hub.Choose(n); E.Seq.SendSetup(); Refresh(); }
    public void SetSignature(int bar, string s) { var p = s.Split('/'); if (p.Length == 2 && int.TryParse(p[0], out int n) && int.TryParse(p[1], out int q) && n is >= 1 and <= 32 && q is 1 or 2 or 4 or 8 or 16 or 32) { E.P.Sigs.RemoveAll(x => x.Tick == bar); E.P.Sigs.Add(new() { Tick = bar, Num = n, Den = q }); E.P.Sigs.Sort((a, b) => a.Tick - b.Tick); E.Commit(); } else Say("拍子は 3/4 のように書いてください"); }
    void TempoInput()
    {
        double y0 = 0, v0 = 0; TempoEv? ev = null;
        tempo.MouseLeftButtonDown += (_, a) =>
        {
            var p = a.GetPosition(tempo); int t = E.Seq.Position; if (p.X > 105) { Pop.Menu(new[] { "4/4", "3/4", "2/4", "6/8", "5/4", "7/8", "12/8" }.Select(s => new Item(s, () => SetSignature(E.P.Sigs.Last(x => x.Tick <= t).Tick, s))).Concat([new Item("その他…", () => Pop.Input("拍子（例 3/4）", "4/4", s => SetSignature(E.P.Sigs.Last(x => x.Tick <= t).Tick, s), tempo))]), tempo); return; }
            ev = E.P.Tempos.Last(x => x.Tick <= t); if (a.ClickCount == 2) { var q = ev; ev = null; Pop.Input("テンポ", $"{q.Bpm:0.##}", s => { if (double.TryParse(s, out double v) && v is >= 5 and <= 999) { q.Bpm = v; E.Commit(); } }, tempo); return; }
            y0 = p.Y; v0 = ev.Bpm; tempo.CaptureMouse();
        };
        tempo.MouseMove += (_, a) => { if (ev != null) { double v = Math.Clamp(Math.Round(v0 + (y0 - a.GetPosition(tempo).Y) / 2), 20, 400); if (Math.Abs(y0 - a.GetPosition(tempo).Y) > 2 && v != ev.Bpm) { ev.Bpm = v; E.Touch(); } } }; tempo.MouseLeftButtonUp += (_, _) => { if (ev == null) return; ev = null; tempo.ReleaseMouseCapture(); E.Commit(); };
    }

    // ---------------------------------------------------------------- files
    const string Filter = "Pico Studio の曲 (*.pstudio)|*.pstudio";
    void FileMenu(UIElement at)
    {
        var l = new List<Item> { new("新しい曲", () => { if (Sure()) { E.New(); Arr.Redraw(); } }, "Ctrl+N"), new("開く（曲 / MIDI ファイル）…", OpenAsk, "Ctrl+O"), new("サンプル曲を開く", () => { if (Sure()) OpenSample(); }), new("保存", () => Save(false), "Ctrl+S"), new("名前を付けて保存…", () => Save(true), "Ctrl+Shift+S"), Item.Line, new("MIDI ファイルに書き出す…", ExportMidi), new("WAV に書き出す（内蔵音源）…", ExportWav, "Ctrl+E"), new("トラック別の WAV に書き出す…", ExportTracks), Item.Line, new("操作の一覧", Help, "F1") };
        var rec = set.Recent.Where(File.Exists).Take(6).ToList(); if (rec.Count > 0) { l.Add(Item.Line); l.AddRange(rec.Select(f => new Item(Path.GetFileName(f), () => { if (Sure()) Open(f); }))); } Pop.Menu(l, at);
    }
    bool Sure() { E.Commit(); if (!E.Dirty) return true; int r = Pop.Ask(this, "保存しますか", $"「{SongName}」の変更はまだ保存されていません。", "保存する", "保存しない", "やめる"); return r == 1 || r == 0 && Save(false); }
    void OpenAsk() { if (!Sure()) return; var d = new OpenFileDialog { Filter = "曲と MIDI ファイル|*.pstudio;*.mid;*.midi;*.smf;*.rmi|すべて|*.*" }; if (d.ShowDialog(this) == true) Open(d.FileName); }
    /// <summary>The song that comes with the app, opened as a copy so that it stays as it was</summary>
    void OpenSample()
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "samples"); var f = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.pstudio").FirstOrDefault() : null; if (f == null) { Say("サンプル曲が見つかりません（samples フォルダ）"); return; }
        try { E.OpenCopy(f); Arr.Fit(); ShowFirst(); Refresh(); Say("スペースで再生。ファイル ▾ から MIDI と WAV に書き出せます"); } catch (Exception x) when (x is not OutOfMemoryException) { Fail(x); }
    }
    void ShowFirst() { Roll.Recenter(); Roll.Sx = E.Sel is { Clips.Count: > 0 } t ? t.Clips.Min(c => c.Start) : 0; }
    public void Open(string f) { try { E.Open(f); set.Recent.Remove(f); set.Recent.Insert(0, f); if (!scripted) set.Save(); Arr.Fit(); ShowFirst(); Refresh(); } catch (Exception x) when (x is not OutOfMemoryException) { Pop.Ask(this, "開けませんでした", x.Message, "閉じる"); } }
    bool Save(bool ask) { string? f = E.FilePath; if (f == null || ask) { var d = new SaveFileDialog { Filter = Filter, FileName = SongName + ".pstudio" }; if (d.ShowDialog(this) != true) return false; f = d.FileName; } try { E.Save(f); set.Recent.Remove(f); set.Recent.Insert(0, f); TryDelete(AutoFile); Say("保存しました"); return true; } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { Fail(x); return false; } }
    void ExportMidi() { var d = new SaveFileDialog { Filter = "MIDI ファイル (*.mid)|*.mid", FileName = SongName + ".mid" }; if (d.ShowDialog(this) == true) try { File.WriteAllBytes(d.FileName, Smf.Export(E.P)); Say("MIDI ファイルに書き出しました"); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { Fail(x); } }
    bool exporting;
    async void ExportTracks()
    {
        if (exporting) return; E.Commit(); int n = WavExport.Parts(E.P).Count; if (n == 0) { Say("書き出す音がありません"); return; }
        var d = new OpenFolderDialog { Title = "この中に「" + SongName + " トラック別」フォルダを作ります" }; if (d.ShowDialog(this) != true) return; string dir = Path.Combine(d.FolderName, string.Join("_", SongName.Split(Path.GetInvalidFileNameChars())) + " トラック別");
        if (Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any() && Pop.Ask(this, "上書きしますか", $"「{Path.GetFileName(dir)}」フォルダがもうあります。同じ名前のファイルは置き換わります。", "上書きする", "やめる") != 0) return;
        await WriteTracks(dir);
    }
    public async Task WriteTracks(string dir)
    {
        exporting = true;
        try { E.Commit(); string t = Path.GetTempFileName(); E.P.Save(t); var p = Project.Load(t); TryDelete(t); var prog = new Progress<double>(v => Say($"トラック別に書き出しています… {v * 100:0}%")); var l = await Task.Run(() => WavExport.WriteTracks(p, dir, 48000, prog)); await Task.Delay(50); Say($"{l.Count}トラックを「{Path.GetFileName(dir)}」に書き出しました"); }
        catch (Exception x) { Fail(x is AggregateException a ? a.InnerException! : x); } finally { exporting = false; }
    }
    async void ExportWav()
    {
        if (exporting) return; var d = new SaveFileDialog { Filter = "WAV (*.wav)|*.wav", FileName = SongName + ".wav" }; if (d.ShowDialog(this) != true) return; exporting = true;
        try { E.Commit(); string t = Path.GetTempFileName(); E.P.Save(t); var p = Project.Load(t); TryDelete(t); var prog = new Progress<double>(v => Say($"WAV に書き出しています… {v * 100:0}%")); await Task.Run(() => WavExport.Write(p, d.FileName, 48000, prog)); await Task.Delay(50); Say("WAV に書き出しました"); }
        catch (Exception x) { Fail(x); } finally { exporting = false; }
    }

    // ---------------------------------------------------------------- keyboard
    static readonly Key[] Piano = [Key.A, Key.W, Key.S, Key.E, Key.D, Key.F, Key.T, Key.G, Key.Y, Key.H, Key.U, Key.J, Key.K, Key.O, Key.L, Key.P]; long escAt;
    void KeyUpPc(Key k) { if (pcDown.Remove(k, out int n)) E.PlayKey(n, 0, false); }
    public bool OnKey(Key k, ModifierKeys m, bool repeat = false)
    {
        bool c = m.HasFlag(ModifierKeys.Control), s = m.HasFlag(ModifierKeys.Shift); bool arr = Active == Arr && E.Clips.Count > 0;
        if (pcKeys && m == ModifierKeys.None) { int i = Array.IndexOf(Piano, k); if (i >= 0) { if (!repeat && !pcDown.ContainsKey(k)) { int n = octave + i; pcDown[k] = n; E.PlayKey(n, 100, true); } return true; } if (k is Key.Z or Key.X) { octave = Math.Clamp(octave + (k == Key.Z ? -12 : 12), 0, 108); foot.InvalidateVisual(); return true; } }
        if (Pop.Current != null) { Pop.Close(); if (k == Key.Escape) return true; }
        if (c) switch (k)
            {
                case Key.Z: if (s) E.Redo(); else E.Undo(); return true; case Key.Y: E.Redo(); return true; case Key.S: Save(s); return true; case Key.O: OpenAsk(); return true; case Key.N: if (Sure()) E.New(); return true; case Key.E: ExportWav(); return true;
                case Key.A: if (Active == Arr) { E.Clips.Clear(); foreach (var t in E.P.Tracks) E.Clips.UnionWith(t.Clips); } else if (E.Sel != null) { E.Notes.Clear(); foreach (var x in E.Sel.Clips) E.Notes.UnionWith(x.Notes.Where(x.Sounds)); } E.Raise(); return true;
                case Key.C: if (arr) E.CopyClips(); else E.Copy(); return true; case Key.X: if (arr) { E.CopyClips(); E.DeleteClips(); } else { E.Copy(); E.DeleteNotes(E.Notes.ToList()); E.Commit(); } return true;
                case Key.V: if (Active == Arr) E.PasteClips(E.Map.BarStart(E.Seq.Position), Math.Max(0, E.P.Tracks.IndexOf(E.Sel!))); else E.Paste(E.SnapNear(E.Seq.Position)); return true; case Key.D: if (arr) E.DuplicateClips(); else E.DuplicateNotes(); return true;
                default: return false;
            }
        switch (k)
        {
            case Key.Space: if (!repeat) E.Toggle(); return true; case Key.R: ToggleRec(); return true; case Key.L: loop.Press(); return true; case Key.M: metro.Press(); return true; case Key.N: snap.Press(); return true; case Key.C: cap.Press(); return true; case Key.K: keys.Press(); return true; case Key.T: ChooseTone(); return true; case Key.P: Patterns(); return true; case Key.Q: E.Quantize(E.Grid); return true; case Key.F1: Help(); return true;
            case Key.Home: E.Seq.Locate(0); Roll.Sx = Arr.Sx = 0; E.Raise(); return true;
            case Key.Delete or Key.Back: if (arr) E.DeleteClips(); else if (E.Notes.Count > 0) { E.DeleteNotes(E.Notes.ToList()); E.Commit(); } return true;
            case Key.Up or Key.Down: if (E.Notes.Count > 0) E.Transpose((k == Key.Up ? 1 : -1) * (s ? 12 : 1), !s); else { int i = E.P.Tracks.IndexOf(E.Sel!) + (k == Key.Up ? -1 : 1); if (i >= 0 && i < E.P.Tracks.Count) E.Select(E.P.Tracks[i]); } return true;
            case Key.Left or Key.Right: { int d = k == Key.Left ? -1 : 1; if (E.Notes.Count > 0) E.Nudge(d * (s ? 10 : E.Grid)); else { int p = E.Seq.Position; E.Seq.Locate(d < 0 ? E.Map.BarStart(Math.Max(0, p - 1)) : E.Map.NextBar(p)); E.Raise(); } return true; }
            case Key.Escape: if (Environment.TickCount64 - escAt < 500) { E.Seq.Panic(); Say("すべての音を止めました"); } escAt = Environment.TickCount64; E.Notes.Clear(); E.Clips.Clear(); E.Raise(); return true;
        }
        return false;
    }
    void Help()
    {
        (string, string)[] a = [("スペース", "再生 / 停止（始めた所に戻る）"), ("R", "録音"), ("C", "さっきの演奏を取り込む"), ("L / M", "繰り返し / メトロノーム"), ("K", "パソコンのキーボードで弾く"), ("T", "音色を選ぶ"), ("P", "パターンを入れる"), ("↑ ↓", "音を上下に（調があれば調に沿って）"), ("Shift+↑ ↓", "1オクターブ"), ("← →", "音を前後に / 再生位置を1小節"), ("Q", "マス目に合わせる"), ("Ctrl+D", "後ろに繰り返す"), ("Ctrl+Z / Y", "元に戻す / やり直す"), ("Ctrl+A / C / X / V", "全部選ぶ / コピー / 切り取り / 貼り付け"), ("Delete", "消す"), ("Esc 2回", "音をすべて止める"),
            ("", ""), ("クリック", "音を置く。そのまま横に引くと長さ"), ("右クリック", "音を消す（引きずると続けて消す）"), ("Ctrl / 右ドラッグ", "まとめて選ぶ"), ("Alt+ドラッグ", "複製"), ("Shift を足す", "マス目を無視 / 直線を描く"), ("ホイール", "上下。横ホイール・横スワイプか Shift で左右"), ("Ctrl / Alt+ホイール", "横に拡大 / 縦に拡大"), ("中ボタンドラッグ", "画面を動かす"), ("目盛りをドラッグ", "繰り返し範囲"), ("目盛りを右クリック", "小節を入れる・複製・削る（範囲の中ならその範囲を）"), ("つまみ", "ドラッグ。ダブルクリックで元の値、Ctrl+ホイールで1ずつ")];
        var g = new Surface { Width = 640, Height = a.Length * 25 + 24 }; g.Draw = (d, w, h) => { for (int i = 0; i < a.Length; i++) { Theme.Put(d, a[i].Item1, 180, 24 + i * 25, 13.5, null, true, 1); Theme.Put(d, a[i].Item2, 204, 24 + i * 25, 13.5); } }; Pop.Show(g, this, new((ActualWidth - 640) / 2, 60));
    }
}
