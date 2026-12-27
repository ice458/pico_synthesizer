using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PicoStudio;

/// <summary>Drives the window from a text file, off the screen, for checking the interface: PicoStudio --script file. One command a line.</summary>
sealed class UiScript(MainWindow w, string file)
{
    readonly string dir = Path.GetDirectoryName(Path.GetFullPath(file))!; readonly List<string> log = [];
    static readonly Dictionary<string, MouseButton> Buttons = new() { ["L"] = MouseButton.Left, ["R"] = MouseButton.Right, ["M"] = MouseButton.Middle };
    TimeView V(string s) => s == "arr" ? w.Arr : w.Roll;
    /// <summary>x,y in pixels; or tNNN,kNN: a tick and a key of the piano roll</summary>
    Point P(string s) { var a = s.Split(','); if (a[1][0] == 'r') return a[0][0] == 't' ? w.Arr.PointAt(int.Parse(a[0][1..]), int.Parse(a[1][1..])) : new(double.Parse(a[0]), w.Arr.PointAt(0, int.Parse(a[1][1..])).Y); return a[0][0] == 't' ? w.Roll.PointAt(int.Parse(a[0][1..]), a[1][0] == 'k' ? int.Parse(a[1][1..]) : 60) is var p && a[1][0] == 'k' ? p : new(w.Roll.PointAt(int.Parse(a[0][1..]), 60).X, w.Roll.LaneArea.top + w.Roll.LaneArea.height * double.Parse(a[1][1..])) : new(double.Parse(a[0]), double.Parse(a[1])); }
    static ModifierKeys Mods(string s) { ModifierKeys m = 0; if (s.Contains("Ctrl")) m |= ModifierKeys.Control; if (s.Contains("Shift")) m |= ModifierKeys.Shift; if (s.Contains("Alt")) m |= ModifierKeys.Alt; return m; }
    static IEnumerable<T> All<T>(DependencyObject o) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is T t) yield return t; foreach (var x in All<T>(c)) yield return x; } }

    public async void Run()
    {
        try
        {
            await Task.Delay(400);
            foreach (var line in File.ReadAllLines(file))
            {
                var a = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (a.Length == 0 || a[0][0] == '#') continue;
                string A(int i, string d = "") => a.Length > i ? a[i] : d;
                switch (a[0])
                {
                    case "open": w.Open(Path.GetFullPath(A(1), dir)); break;
                    case "save": w.E.Save(Path.GetFullPath(A(1), dir)); break;
                    case "wait": await Task.Delay(int.Parse(A(1))); break;
                    case "track": w.E.Select(w.E.P.Tracks[int.Parse(A(1))]); break;
                    case "click": { var p = P(A(2)); V(A(1)).Down(p, Buttons[A(3, "L")], Mods(A(4)), int.Parse(A(5, "1"))); V(A(1)).Up(p, Mods(A(4))); break; }
                    case "hover": V(A(1)).Move(P(A(2)), 0); break;
                    case "drag":
                    {
                        var v = V(A(1)); var p = P(A(2)); var q = P(A(3)); var m = Mods(A(5)); v.Down(p, Buttons[A(4, "L")], m, 1); for (int i = 1; i <= 12; i++) { v.Move(new(p.X + (q.X - p.X) * i / 12, p.Y + (q.Y - p.Y) * i / 12), m); await Task.Delay(5); } v.Up(q, m); break;
                    }
                    case "wheel": V(A(1)).Wheel(P(A(2)), int.Parse(A(3)), Mods(A(4))); break;
                    case "key": w.OnKey(Enum.Parse<Key>(A(1).Split('+')[^1]), Mods(A(1))); break;
                    case "press": { var b = All<FlatButton>(w).FirstOrDefault(b => b.Text.StartsWith(A(1)) || b.ToolTip is string t && t.StartsWith(A(1))); if (b == null) log.Add("no button " + A(1)); else b.Press(); break; }
                    case "bar": { var b = All<ValueBar>(w).Where(b => b.IsVisible).FirstOrDefault(b => b.ToolTip is string t && t.StartsWith(A(1))); if (b == null) log.Add("no bar " + A(1)); else { b.Set(int.Parse(A(2))); b.Done?.Invoke(); } break; }
                    case "midi": w.E.Inputs.Received!(Convert.ToInt32(A(1), 16), int.Parse(A(2)), int.Parse(A(3)), System.Diagnostics.Stopwatch.GetTimestamp()); break;
                    case "clips": log.Add($"{line[5..].Trim()}: " + string.Join(" / ", w.E.P.Tracks.Select(t => $"{t.Channel + 1}{(t.Mute ? "M" : "")}{(t.Solo ? "S" : "")} v{t.Get(7)} p{t.Get(10)} {t.Name} " + string.Join(" ", t.Clips.OrderBy(c => c.Start).Select(c => $"{(w.E.Clips.Contains(c) ? "*" : "")}{c.Start}-{c.End}:{c.Notes.Count(c.Sounds)}"))))); break;
                    case "pick": { var i = Pop.Current == null ? null : All<Surface>(Pop.Current.Child).Select(s => s.Tag as Item).FirstOrDefault(i => i?.Text.StartsWith(A(1)) == true); if (i == null) log.Add("no item " + A(1)); else { Pop.Close(); i.Do?.Invoke(); } break; }
                    case "type": { var b = Pop.Current == null ? null : All<TextBox>(Pop.Current.Child).FirstOrDefault(); if (b == null) log.Add("no box"); else { b.Text = A(1); b.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(b)!, 0, Key.Enter) { RoutedEvent = Keyboard.KeyDownEvent }); } break; }
                    case "popkey": { var r = (UIElement)((Border)Pop.Current!.Child).Child; r.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(r)!, 0, Enum.Parse<Key>(A(1))) { RoutedEvent = Keyboard.PreviewKeyDownEvent }); break; }
                    case "popbutton": { var b = All<FlatButton>(Pop.Current!.Child).FirstOrDefault(b => b.Text == A(1)); if (b == null) log.Add("no popup button " + A(1)); else b.Press(); break; }
                    case "tilt": V(A(1)).ScrollX(double.Parse(A(2))); break;
                    case "close": Pop.Close(); break;
                    case "tone": w.E.SetTone(w.E.Sel!, int.Parse(A(1)), int.Parse(A(2))); w.E.Commit(); break;
                    case "midifile": w.E.Commit(); File.WriteAllBytes(Path.GetFullPath(A(1), dir), Smf.Export(w.E.P)); break;
                    case "wav": { w.E.Commit(); string o = Path.GetFullPath(A(1), dir); await Task.Run(() => WavExport.Write(w.E.P, o, 48000, null)); break; }
                    case "stems": await w.WriteTracks(Path.GetFullPath(A(1), dir)); break;
                    case "keys": log.Add(Keys()); break;
                    case "song": log.Add($"tempo {string.Join(" ", w.E.P.Tempos.Select(t => $"{t.Tick}:{t.Bpm}"))} sig {string.Join(" ", w.E.P.Sigs.Select(t => $"{t.Tick}:{t.Num}/{t.Den}"))} mark {string.Join(" ", w.E.P.Markers.Select(t => $"{t.Tick}:{t.Text}"))} loop {w.E.P.Loop} {w.E.P.LoopStart}-{w.E.P.LoopEnd}"); break;
                    case "lane": w.Roll.Lane = int.Parse(A(1)); w.Roll.Redraw(); break;
                    case "size": w.Width = int.Parse(A(1)); w.Height = int.Parse(A(2)); break;
                    case "notes": log.Add($"{line[5..].Trim()}: sel {w.E.Notes.Count} | " + string.Join(" ", w.E.Sel!.Clips.OrderBy(c => c.Start).Select(c => $"[{c.Start}+{c.Len}: " + string.Join(" ", c.Notes.OrderBy(n => n.Tick).ThenBy(n => n.Key).Take(40).Select(n => $"{c.Start + n.Tick}/{n.Len}/{n.Key}/{n.Vel}" + (n.X.Any ? "*" : ""))) + $" ev{c.Evs.Count}]"))); break;
                    case "state": log.Add($"out {w.E.Hub.DefaultName} playing {w.E.Seq.Playing} rec {w.E.Seq.Recording} pos {w.E.Seq.Position} voices {w.E.Hub.Builtin.State.Voices} err {w.E.Hub.Builtin.Error} in {string.Join("|", w.E.Inputs.Open)} tracks {w.E.P.Tracks.Count} clips {w.E.Clips.Count} dirty {w.E.Dirty}"); break;
                    case "shot": await w.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle); Shot((FrameworkElement)w.Content, A(1)); if (Pop.Current?.Child is FrameworkElement p2) Shot(p2, A(1).Replace(".png", "_pop.png")); break;
                    default: log.Add("? " + line); break;
                }
                await w.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Loaded);
            }
        }
        catch (Exception x) { log.Add(x.ToString()); }
        File.WriteAllLines(Path.ChangeExtension(file, ".log"), log); w.Close();
    }
    unsafe string Keys() { var s = w.E.Hub.Builtin.State; string r = "keys"; for (int c = 0; c < 16; c++) for (int k = 0; k < 128; k++) if ((s.Keys[c * 16 + (k >> 3)] >> (k & 7) & 1) != 0) r += $" {c + 1}:{k}"; return r; }
    void Shot(FrameworkElement f, string name)
    {
        var r = new RenderTargetBitmap((int)f.ActualWidth, (int)f.ActualHeight, 96, 96, PixelFormats.Pbgra32); var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.DrawRectangle(Theme.Bg, null, new(0, 0, f.ActualWidth, f.ActualHeight)); d.DrawRectangle(new VisualBrush(f) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, new(0, 0, f.ActualWidth, f.ActualHeight)); }
        r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var o = File.Create(Path.Combine(dir, name)); e.Save(o);
    }
}
