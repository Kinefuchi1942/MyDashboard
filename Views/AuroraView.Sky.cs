using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using MyDashboard.Controls;
using MyDashboard.Info;

namespace MyDashboard.Views;

/// <summary>
/// 天気カードの「天気｜星空」の切り替えと、星空の表示。
/// 日の入りで星空、日の出で天気に自動で変わる。ボタンで選んだときは、次の日の出・日の入りまでそのまま。
/// </summary>
public partial class AuroraView
{
    private static readonly IReadOnlyDictionary<DateTime, double> NoClouds = new Dictionary<DateTime, double>();
    private IReadOnlyDictionary<DateTime, double> _clouds = NoClouds;
    private DateTime _skyMinute;      // 最後に計算した時刻（分）
    private DateTime _skyNow = DateTime.Now;
    private bool _night;
    private bool? _skyPick;           // 手動で選んだ側（true＝星空）。null なら自動
    private bool _skyShown;

    private void InitSky()
    {
        OnClick(SkyTabWeather, () => PickSky(false));
        OnClick(SkyTabSky, () => PickSky(true));
        foreach (var (tab, sky) in new[] { (SkyTabWeather, false), (SkyTabSky, true) })
        {
            tab.MouseEnter += (s, _) => ((Border)s).Background = _line;
            tab.MouseLeave += (s, _) => ((Border)s).Background = _skyShown == sky ? _line : Brushes.Transparent;
        }
        if (!_ctx.Settings.EnableWeather) SkySeg.Visibility = Visibility.Collapsed;
        ApplySkyMode(animate: false);
    }

    private void PickSky(bool sky)
    {
        // 自動と同じ側を選んだら自動に戻す（次の境目でどちらにしても自動に戻る）
        _skyPick = sky == _night ? null : sky;
        ApplySkyMode(animate: true);
    }

    /// <summary>1分ごとに昼夜を確かめ、星空が出ていれば位置を計算し直す。</summary>
    private void TickSky(DateTime now)
    {
        if (!_ctx.Settings.EnableWeather) return;
        var minute = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);
        if (minute == _skyMinute) return;
        _skyMinute = minute;
        _skyNow = now;

        bool night = !SkyCalc.IsSunUp(now, _ctx.Settings.WeatherLatitude, _ctx.Settings.WeatherLongitude);
        if (night != _night)
        {
            _night = night;
            _skyPick = null;
        }
        if ((_skyPick ?? _night) != _skyShown) ApplySkyMode(animate: true);
        else if (_skyShown) RenderSky();
    }

    private void SetClouds(IReadOnlyDictionary<DateTime, double>? clouds)
    {
        if (clouds == null) return;   // 取得に失敗したときは前の予報のまま
        _clouds = clouds;
        if (_skyShown) RenderSky();
    }

    private void ApplySkyMode(bool animate)
    {
        _skyShown = _skyPick ?? _night;
        WeatherPane.Visibility = _skyShown ? Visibility.Collapsed : Visibility.Visible;
        SkyPane.Visibility = _skyShown ? Visibility.Visible : Visibility.Collapsed;
        SkyTabWeather.Background = _skyShown ? Brushes.Transparent : _line;
        SkyTabSky.Background = _skyShown ? _line : Brushes.Transparent;
        SkyTabWeatherText.Foreground = _skyShown ? _t60 : _text;
        SkyTabSkyText.Foreground = _skyShown ? _text : _t60;
        if (_skyShown) RenderSky();
        if (animate) Fx.FadeIn(_skyShown ? SkyPane : WeatherPane);
    }

    private void RenderSky()
    {
        var (lat, lon) = (_ctx.Settings.WeatherLatitude, _ctx.Settings.WeatherLongitude);
        var sky = SkyCalc.Report(_skyNow, lat, lon, _clouds);
        SkyChart.Show(sky, lat, lon);

        bool light = _palette?.Light == true;
        SkyStarsOn.Text = new string('★', sky.Stars);
        SkyStarsOn.Foreground = light ? new SolidColorBrush(Color.FromRgb(0xB3, 0x6B, 0x00)) : _amber;
        SkyStarsOff.Text = sky.Stars == 0 ? "" : new string('★', 5 - sky.Stars);
        SkyVerdict.Text = sky.Verdict;
        SkyRating.Visibility = sky.Stars == 0 ? Visibility.Collapsed : Visibility.Visible;
        SkyMoonAge.Text = sky.MoonAge.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        SkyMoonName.Text = sky.MoonName;
        SkyWindow.Text = sky.Clouds.Length > 0 ? $"{sky.Window}　{sky.Clouds}" : sky.Window;

        SkyPlanets.Children.Clear();
        var ui = (FontFamily)Application.Current.FindResource("UiFont");
        if (sky.Planets.Count == 0)
            SkyPlanets.Children.Add(new TextBlock { Text = "今夜見える明るい惑星はありません", FontFamily = ui, FontSize = 15, Foreground = _t60 });
        for (int i = 0; i < sky.Planets.Count && i < 3; i++)
        {
            var p = sky.Planets[i];
            var (name, rgb) = SkyMap.PlanetStyle(p.Body, light);
            var row = new Grid { Height = 24 };
            row.Children.Add(new Ellipse
            {
                Width = 10, Height = 10, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
                Fill = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb)),
            });
            TextBlock Cell(string text, double size, Brush color, double x, HorizontalAlignment align) => new()
            {
                Text = text, FontFamily = ui, FontSize = size, Foreground = color, Margin = new Thickness(x, 0, 0, 0),
                HorizontalAlignment = align, VerticalAlignment = VerticalAlignment.Center,
            };
            row.Children.Add(Cell(name, 16, _text, 18, HorizontalAlignment.Left));
            row.Children.Add(Cell(p.Where, 15, _t70, 58, HorizontalAlignment.Left));
            row.Children.Add(Cell(p.Next, 15, _t70, 0, HorizontalAlignment.Right));
            SkyPlanets.Children.Add(row);
        }
    }
}
