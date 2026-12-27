using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PicoStudio;

/// <summary>The 16 channels as in the introduction video: sound, keys, level, values, voices.</summary>
public sealed class MonitorView : Grid
{
    readonly Editor e; readonly Surface back = new(), over = new() { Solid = false }; const int K0 = 21, K1 = 108;
    static readonly double[] KX = [0, .62, 1, 1.75, 2, 3, 3.58, 4, 4.68, 5, 5.8, 6];
    static readonly (string, int)[] Nums = [("音量", 7), ("定位", 10), ("明るさ", 74), ("REV", 91), ("CHO", 93), ("DLY", 94)];
    public MonitorView(Editor e) { this.e = e; Background = Theme.Bg; Children.Add(back); Children.Add(over); back.Draw = Back; over.Draw = Over; SizeChanged += (_, _) => Redraw(); }
    public void Redraw() { back.InvalidateVisual(); over.InvalidateVisual(); }
    public void Tick() => over.InvalidateVisual();
    public static unsafe double Level(in Engine.State s, int ch) { fixed (float* p = s.ChLevel) return p[ch] <= 0 ? 0 : Math.Clamp((10 * Math.Log10(p[ch]) + 48) / 48, 0, 1); }

    double Rh => Math.Max(14, (ActualHeight - 34) / 16); double Kx => 236; double Kw => Math.Max(3, (ActualWidth - Kx - Lw - 30 - 7 * Ns - 30) / 52);
    double Lx => Kx + 52 * Kw + 20; double Nx(int i) => Lx + Lw + 16 + (i + 1) * Ns; bool Small => ActualWidth < 950; double Ns => Small ? 40 : 50; double Lw => Small ? 56 : 90; double Yy(int i) => 30 + i * Rh;
    Track? Of(int ch) => e.P.Tracks.Find(t => t.Channel == ch && !t.Mute) ?? e.P.Tracks.Find(t => t.Channel == ch);
    (double x, bool black) Key(int k) { int o = Math.DivRem(k, 12, out int s); return (Kx + (o * 7 + KX[s] - 12) * Kw, Tones.Black(k)); }
    void Back(DrawingContext d, double w, double h)
    {
        d.DrawRectangle(Theme.Bg, null, new(0, 0, w, h)); Theme.Put(d, "CH", 40, 16, 12, Theme.Sub, a: 1); Theme.Put(d, "音色", 54, 16, 12, Theme.Sub); Theme.Put(d, "鍵盤", Kx, 16, 12, Theme.Sub); Theme.Put(d, "レベル", Lx, 16, 12, Theme.Sub);
        for (int i = 0; i < Nums.Length; i++) Theme.Put(d, Nums[i].Item1, Nx(i), 16, 12, Theme.Sub, a: 1); Theme.Put(d, "音数", Nx(6), 16, 12, Theme.Sub, a: 1);
        double kh = Rh - 7;
        for (int c = 0; c < 16; c++)
        {
            double y = Math.Round(Yy(c)); var t = Of(c); Brush ink = t == null || t.Mute ? Theme.Off : Theme.Ink; d.DrawRectangle(t == null ? Theme.Pale : Theme.Of(t), null, new(14, y + 1, 6, kh - 2)); Theme.Put(d, (c + 1).ToString(), 40, y + kh / 2, 14, ink, a: 1);
            if (t != null) { Theme.Put(d, Tones.Name(t), 54, y + kh / 2, 14, ink, max: Kx - 66); for (int i = 0; i < Nums.Length; i++) Theme.Put(d, t.Get(Nums[i].Item2).ToString(), Nx(i), y + kh / 2, 13, ink, a: 1); }
            d.DrawRectangle(Theme.White, Theme.EdgePen, new(Kx, y, 52 * Kw, kh)); for (int k = K0; k <= K1; k++) { var (x, b) = Key(k); if (!b && k > K0) d.DrawRectangle(Theme.Pale, null, new(Math.Round(x), y + 1, 1, kh - 2)); }
            for (int k = K0; k <= K1; k++) { var (x, b) = Key(k); if (b) d.DrawRectangle(Theme.BlackKey, null, new(x, y, .62 * Kw, kh * .6)); }
            Theme.Box(d, new(Lx, y + 1, Lw, kh - 2), Theme.White, Theme.EdgePen); d.DrawRectangle(Theme.LineC, null, new(14, y + Rh - 4, Nx(6) - 14, 1));
        }
    }
    Engine.State st;
    unsafe void Over(DrawingContext d, double w, double h)
    {
        var s = st = e.Hub.Builtin.State; double kh = Rh - 7;
        for (int c = 0; c < 16; c++)
        {
            double y = Math.Round(Yy(c)); var col = Of(c) is { } t ? Theme.Of(t) : Theme.Ch[c];
            bool Lit(int k) => k >= K0 && k <= K1 && (st.Keys[c * 16 + (k >> 3)] >> (k & 7) & 1) != 0;
            for (int k = K0; k <= K1; k++) if (!Tones.Black(k) && Lit(k)) d.DrawRectangle(col, null, new(Key(k).x + 1, y + 1, Math.Max(2, Kw - 1), kh - 2));
            for (int k = K0; k <= K1; k++) if (Tones.Black(k) && (Lit(k) || Lit(k - 1) || Lit(k + 1))) d.DrawRectangle(Lit(k) ? col : Theme.BlackKey, null, new(Key(k).x, y, .62 * Kw, kh * .6));
            double lv = Level(s, c); if (lv > 0) d.DrawRectangle(col, null, new(Lx + 2, y + 3, (Lw - 4) * lv, kh - 6)); Theme.Put(d, s.ChVoices[c].ToString(), Nx(6), y + kh / 2, 13, s.ChVoices[c] > 0 ? Theme.Ink : Theme.Off, s.ChVoices[c] > 0, 1);
        }
    }
}
