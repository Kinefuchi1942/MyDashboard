using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using MyDashboard.Info;

namespace MyDashboard.Controls;

/// <summary>
/// 南を向いて見た空（東〜西、地平線〜頭の真上）の星図。月・惑星・明るい星・星座の線を描く。
/// 空なので、テーマによらず暗い色で描く。中身は Show で渡されたときだけ描き直す（1分ごと）。
/// </summary>
public sealed class SkyMap : FrameworkElement
{
    private const double AzFrom = 75, AzTo = 285;   // 真南が中央
    private const double Ground = 24;                // 下の方角の帯
    private const double Corner = 23;

    private static readonly Brush Sky = Freeze(new LinearGradientBrush(Color.FromRgb(0x0B, 0x12, 0x30), Color.FromRgb(0x26, 0x35, 0x6B), 90));
    private static readonly Brush GroundFill = Solid(0xB3, 0x070A12);
    private static readonly Pen LinePen = FreezePen(new Pen(Solid(0x73, 0xA9B8F0), 1));
    private static readonly Brush MoonLit = Solid(0xFF, 0xE9DFB8), MoonDark = Solid(0xFF, 0x3A3F5C), MoonHalo = Solid(0x1E, 0xE9DFB8);
    private static readonly Brush TextStar = Solid(0xB8, 0xF4F7FB), TextLine = Solid(0xA8, 0xB9C5F4);

    private SkyReport? _sky;
    private double _lat, _lon;

    public void Show(SkyReport sky, double lat, double lon)
    {
        _sky = sky;
        _lat = lat;
        _lon = lon;
        InvalidateVisual();
    }

    public static (string Name, uint Rgb) PlanetStyle(SkyBody b, bool light) => b switch
    {
        SkyBody.Venus => ("金星", light ? 0x8E7A10u : 0xFFF1B8u),
        SkyBody.Mars => ("火星", light ? 0xC9422Au : 0xFF8A6Bu),
        SkyBody.Jupiter => ("木星", light ? 0xB8652Au : 0xF0B98Cu),
        _ => ("土星", light ? 0xA07A1Eu : 0xE3C78Au),
    };

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (_sky is not { } sky || w < 50 || h < 50) return;

        // 左の角だけカードの丸みに合わせる
        var clip = new StreamGeometry();
        using (var g = clip.Open())
        {
            g.BeginFigure(new Point(Corner, 0), true, true);
            g.LineTo(new Point(w, 0), false, false);
            g.LineTo(new Point(w, h), false, false);
            g.LineTo(new Point(Corner, h), false, false);
            g.ArcTo(new Point(0, h - Corner), new Size(Corner, Corner), 0, false, SweepDirection.Clockwise, false, false);
            g.LineTo(new Point(0, Corner), false, false);
            g.ArcTo(new Point(Corner, 0), new Size(Corner, Corner), 0, false, SweepDirection.Clockwise, false, false);
        }
        clip.Freeze();
        dc.PushClip(clip);
        dc.DrawRectangle(Sky, null, new Rect(0, 0, w, h));

        double horizon = h - Ground;
        Point At(SkyPos p) => new((p.Az - AzFrom) / (AzTo - AzFrom) * w, horizon - p.Alt / 90 * (horizon - 6));
        static bool Seen(SkyPos p) => p.Alt > 0 && p.Az > AzFrom && p.Az < AzTo;

        // ---- 星座の線と星
        var pos = StarCatalog.Stars.ToDictionary(s => s.Key, s => SkyCalc.StarPos(s.Value.Ra, s.Value.Dec, sky.At, _lat, _lon));
        foreach (var line in StarCatalog.Constellations.SelectMany(c => c.Lines))
        {
            var keys = line.Split(' ');
            for (int i = 1; i < keys.Length; i++)
            {
                var (a, b) = (pos[keys[i - 1]], pos[keys[i]]);
                // 頭の真上の近くでは方角が大きく飛ぶので、横に長すぎる線は引かない
                if (Seen(a) && Seen(b) && Math.Abs(a.Az - b.Az) < 60) dc.DrawLine(LinePen, At(a), At(b));
            }
        }
        foreach (var (key, star) in StarCatalog.Stars)
        {
            if (!Seen(pos[key])) continue;
            double r = Math.Max(1.1, 3.4 - star.Mag * 0.8);
            dc.DrawEllipse(Solid(0xFF, star.Rgb), null, At(pos[key]), r, r);
        }

        // ---- 地平線と方角
        dc.DrawRectangle(GroundFill, null, new Rect(0, horizon, w, Ground));
        foreach (var (name, az) in new[] { ("東", 90), ("南東", 135), ("南", 180), ("南西", 225), ("西", 270) })
        {
            var t = Text(name, 14, TextStar);
            dc.DrawText(t, new Point(At(new SkyPos(0, az)).X - t.Width / 2, horizon + (Ground - t.Height) / 2));
        }

        // ---- 名前：大事な順に置き、重なるものは出さない
        var used = new List<Rect>();
        void Label(string name, Point p, double gap, Brush brush, double size = 14, bool must = false)
        {
            var t = Text(name, size, brush);
            var right = new Rect(p.X + gap, p.Y - t.Height / 2, t.Width, t.Height);
            var left = new Rect(p.X - gap - t.Width, p.Y - t.Height / 2, t.Width, t.Height);
            foreach (var r in new[] { right, left })
            {
                if (r.Left < 6 || r.Right > w - 6 || r.Top < 2 || r.Bottom > horizon) continue;
                if (used.Any(u => u.IntersectsWith(r))) continue;
                used.Add(r);
                dc.DrawText(t, r.TopLeft);
                return;
            }
            if (must) dc.DrawText(t, new Point(Math.Clamp(right.X, 6, w - 6 - t.Width), Math.Clamp(right.Y, 2, horizon - t.Height)));
        }

        // 右上：いつの空か
        var when = Text(sky.Preview ? $"今夜 {sky.At.Hour}:{sky.At.Minute:00} の空" : "いまの空", 14, TextStar);
        var corner = new Rect(w - when.Width - 14, 8, when.Width, when.Height);
        used.Add(corner);
        dc.DrawText(when, corner.TopLeft);

        // 月・惑星は印の場所も先に押さえてから名前を置く
        var planets = sky.Planets.Where(p => Seen(p.Pos)).ToList();
        foreach (var p in planets) used.Add(Around(At(p.Pos), 6));
        if (Seen(sky.Moon))
        {
            var c = At(sky.Moon);
            used.Add(Around(c, 11));
            DrawMoon(dc, c, 10, sky.MoonElongation);
            Label("月", c, 17, MoonLit, must: true);
        }
        foreach (var p in planets)
        {
            var (name, rgb) = PlanetStyle(p.Body, false);
            var c = At(p.Pos);
            dc.DrawEllipse(Solid(0x33, rgb), null, c, 9, 9);
            dc.DrawEllipse(Solid(0xFF, rgb), null, c, 5, 5);
            Label(name, c, 12, Solid(0xFF, rgb), must: p.Pos.Alt >= 5);   // 地平線すれすれは右の一覧に任せる
        }
        foreach (var c in StarCatalog.Constellations)
            if (c.Name is "オリオン座" or "しし座" or "さそり座" or "ペガスス座" && Seen(pos[c.At])) Label(c.Name, At(pos[c.At]), 24, TextLine, 13);
        foreach (var (key, star) in StarCatalog.Stars.OrderBy(s => s.Value.Mag))
            if (star.Label != null && Seen(pos[key])) Label(star.Label, At(pos[key]), 9, TextStar, 13);
        // ほかの星座名は、星の上にかからない所にだけ置く
        foreach (var key in StarCatalog.Stars.Keys)
            if (Seen(pos[key])) used.Add(Around(At(pos[key]), 2.5));
        foreach (var c in StarCatalog.Constellations)
            if (c.Name is not ("オリオン座" or "しし座" or "さそり座" or "ペガスス座") && Seen(pos[c.At])) Label(c.Name, At(pos[c.At]), 12, TextLine, 13);

        dc.Pop();
    }

    /// <summary>月を満ち欠けの形で描く（満ちていくときは右、欠けていくときは左が光る）。</summary>
    private static void DrawMoon(DrawingContext dc, Point c, double r, double elongation)
    {
        dc.DrawEllipse(MoonHalo, null, c, r * 1.7, r * 1.7);
        dc.DrawEllipse(MoonDark, null, c, r, r);
        bool waxing = elongation < 180;
        double k = Math.Cos(elongation * Math.PI / 180);   // 1＝新月、0＝半月、-1＝満月
        var g = new StreamGeometry();
        using (var s = g.Open())
        {
            // 光っている側の外周（上→下）と、欠け際の半楕円（下→上）
            s.BeginFigure(new Point(c.X, c.Y - r), true, true);
            s.ArcTo(new Point(c.X, c.Y + r), new Size(r, r), 0, false,
                waxing ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, false, false);
            bool bulge = k < 0;   // 半月より太い
            s.ArcTo(new Point(c.X, c.Y - r), new Size(Math.Max(0.01, Math.Abs(k) * r), r), 0, false,
                waxing == bulge ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, false, false);
        }
        g.Freeze();
        dc.DrawGeometry(MoonLit, null, g);
    }

    private static Rect Around(Point p, double r) => new(p.X - r, p.Y - r, r * 2, r * 2);

    private FormattedText Text(string s, double size, Brush brush) =>
        new(s, CultureInfo.GetCultureInfo("ja-JP"), FlowDirection.LeftToRight,
            new Typeface((FontFamily)Application.Current.FindResource("UiFont"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
            size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    private static Brush Solid(byte a, uint rgb) =>
        Freeze(new SolidColorBrush(Color.FromArgb(a, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb)));
    private static Brush Freeze(Brush b) { b.Freeze(); return b; }
    private static Pen FreezePen(Pen p) { p.Freeze(); return p; }
}
