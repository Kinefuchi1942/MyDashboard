using System;
using System.Collections.Generic;
using System.Linq;

namespace MyDashboard.Info;

public enum SkyBody { Sun, Moon, Venus, Mars, Jupiter, Saturn }

/// <summary>空での位置（度）。Az は北＝0・東＝90・南＝180・西＝270。</summary>
public readonly record struct SkyPos(double Alt, double Az);

/// <summary>惑星1つの表示内容。Where＝今の位置（または昇る時刻）、Next＝沈む時刻や一番高くなる時刻。</summary>
public sealed record SkyPlanet(SkyBody Body, SkyPos Pos, string Where, string Next);

/// <summary>
/// 星空カードの内容。At＝星図の時刻。Preview＝日中で、今夜の空を先に見せている。
/// Stars＝観測条件（1〜5。雲量が分からなければ 0）、Verdict＝その言葉、Window＝見ごろ、Clouds＝見ごろの雲量。
/// </summary>
public sealed record SkyReport(
    DateTime At, bool Preview,
    SkyPos Moon, double MoonAge, double MoonElongation, string MoonName,
    IReadOnlyList<SkyPlanet> Planets,
    int Stars, string Verdict, string Window, string Clouds);

/// <summary>
/// 月・惑星・星の位置の計算（通信なし）。Paul Schlyter の簡略式で、誤差は惑星で 0.1 度前後、月で 0.2 度ほど。
/// 地点は設定の緯度・経度、時刻は PC の現地時刻を使う。
/// </summary>
public static class SkyCalc
{
    private const double RiseSun = -0.833, RiseStar = -0.57;
    private static double Sin(double d) => Math.Sin(d * Math.PI / 180);
    private static double Cos(double d) => Math.Cos(d * Math.PI / 180);
    private static double Deg(double r) => r * 180 / Math.PI;
    private static double Norm(double d) => (d % 360 + 360) % 360;

    private static double Days(DateTime local) =>
        (local.ToUniversalTime() - new DateTime(1999, 12, 31, 0, 0, 0, DateTimeKind.Utc)).TotalDays;

    // =========================================================== 黄道座標

    private static (double X, double Y, double Z) Orbit(double node, double incl, double peri, double a, double e, double m)
    {
        m = Norm(m);
        double ea = m + Deg(e * Sin(m) * (1 + e * Cos(m)));
        for (int i = 0; i < 6; i++) ea -= (ea - Deg(e * Sin(ea)) - m) / (1 - e * Cos(ea));
        double x = a * (Cos(ea) - e), y = a * Math.Sqrt(1 - e * e) * Sin(ea);
        double r = Math.Sqrt(x * x + y * y), u = Deg(Math.Atan2(y, x)) + peri;
        return (r * (Cos(node) * Cos(u) - Sin(node) * Sin(u) * Cos(incl)),
                r * (Sin(node) * Cos(u) + Cos(node) * Sin(u) * Cos(incl)),
                r * Sin(u) * Sin(incl));
    }

    private static double SunAnomaly(double d) => 356.0470 + 0.9856002585 * d;
    private static double SunPeri(double d) => 282.9404 + 4.70935e-5 * d;

    private static (double X, double Y, double Z) Ecliptic(SkyBody body, double d)
    {
        var sun = Orbit(0, 0, SunPeri(d), 1, 0.016709 - 1.151e-9 * d, SunAnomaly(d));
        if (body == SkyBody.Sun) return sun;
        if (body == SkyBody.Moon) return MoonEcliptic(d);
        var p = body switch
        {
            SkyBody.Venus => Orbit(76.6799 + 2.46590e-5 * d, 3.3946, 54.8910 + 1.38374e-5 * d, 0.723330, 0.006773, 48.0052 + 1.6021302244 * d),
            SkyBody.Mars => Orbit(49.5574 + 2.11081e-5 * d, 1.8497, 286.5016 + 2.92961e-5 * d, 1.523688, 0.093405, 18.6021 + 0.5240207766 * d),
            SkyBody.Jupiter => Orbit(100.4542 + 2.76854e-5 * d, 1.3030, 273.8777 + 1.64505e-5 * d, 5.20256, 0.048498, 19.8950 + 0.0830853001 * d),
            _ => Orbit(113.6634 + 2.38980e-5 * d, 2.4886, 339.3939 + 2.97661e-5 * d, 9.55475, 0.055546, 316.9670 + 0.0334442282 * d),
        };
        return (p.X + sun.X, p.Y + sun.Y, p.Z + sun.Z);
    }

    private static (double X, double Y, double Z) MoonEcliptic(double d)
    {
        double n = 125.1228 - 0.0529538083 * d, w = 318.0634 + 0.1643573223 * d, m = 115.3654 + 13.0649929509 * d;
        var (x, y, z) = Orbit(n, 5.1454, w, 60.2666, 0.0549, m);
        double r = Math.Sqrt(x * x + y * y + z * z);
        double lon = Deg(Math.Atan2(y, x)), lat = Deg(Math.Asin(z / r));
        double ms = SunAnomaly(d), l = m + w + n, dm = l - ms - SunPeri(d), f = l - n;
        lon += -1.274 * Sin(m - 2 * dm) + 0.658 * Sin(2 * dm) - 0.186 * Sin(ms) - 0.059 * Sin(2 * m - 2 * dm)
             - 0.057 * Sin(m - 2 * dm + ms) + 0.053 * Sin(m + 2 * dm) + 0.046 * Sin(2 * dm - ms) + 0.041 * Sin(m - ms)
             - 0.035 * Sin(dm) - 0.031 * Sin(m + ms);
        lat += -0.173 * Sin(f - 2 * dm) - 0.055 * Sin(m - f - 2 * dm) - 0.046 * Sin(m + f - 2 * dm) + 0.033 * Sin(f + 2 * dm);
        return (r * Cos(lon) * Cos(lat), r * Sin(lon) * Cos(lat), r * Sin(lat));
    }

    // =========================================================== 地平座標

    /// <summary>赤経・赤緯（度）の星の、その時刻・地点での位置。</summary>
    public static SkyPos StarPos(double ra, double dec, DateTime local, double lat, double lon)
    {
        double d = Days(local), hours = local.ToUniversalTime().TimeOfDay.TotalHours;
        double h = SunAnomaly(d) + SunPeri(d) + 180 + hours * 15 + lon - ra;
        double alt = Deg(Math.Asin(Sin(lat) * Sin(dec) + Cos(lat) * Cos(dec) * Cos(h)));
        double az = Deg(Math.Atan2(Cos(dec) * Sin(h), Cos(h) * Sin(lat) * Cos(dec) - Sin(dec) * Cos(lat))) + 180;
        return new SkyPos(alt, Norm(az));
    }

    public static SkyPos Position(SkyBody body, DateTime local, double lat, double lon)
    {
        double d = Days(local), ob = 23.4393 - 3.563e-7 * d;
        var (x, y, z) = Ecliptic(body, d);
        double ye = y * Cos(ob) - z * Sin(ob), ze = y * Sin(ob) + z * Cos(ob);
        var p = StarPos(Deg(Math.Atan2(ye, x)), Deg(Math.Atan2(ze, Math.Sqrt(x * x + ye * ye))), local, lat, lon);
        // 月は近いので、地上から見ると地平線側に最大1度ほどずれる
        return body == SkyBody.Moon ? p with { Alt = p.Alt - 0.95 * Cos(p.Alt) } : p;
    }

    /// <summary>太陽が出ているか（日の出・日の入りの境目の判定）。</summary>
    public static bool IsSunUp(DateTime local, double lat, double lon) => Position(SkyBody.Sun, local, lat, lon).Alt > RiseSun;

    /// <summary>月と太陽の黄経の差（0＝新月、90＝上弦、180＝満月、270＝下弦）。</summary>
    private static double Elongation(DateTime local)
    {
        double d = Days(local);
        var m = Ecliptic(SkyBody.Moon, d);
        var s = Ecliptic(SkyBody.Sun, d);
        return Norm(Deg(Math.Atan2(m.Y, m.X) - Math.Atan2(s.Y, s.X)));
    }

    /// <summary>直前の新月からの日数。</summary>
    private static double MoonAge(DateTime local, double elongation)
    {
        var t = local.AddDays(-elongation / 12.19);
        for (int i = 0; i < 6; i++)
        {
            double e = Elongation(t);
            t = t.AddDays(-(e > 180 ? e - 360 : e) / 12.19);
        }
        return Math.Max(0, (local - t).TotalDays);
    }

    private static string MoonName(double e) => e switch
    {
        < 12 or > 348 => "新月",
        < 55 => "三日月",
        < 80 => "満ちていく月",
        <= 100 => "上弦の月",
        < 168 => "満ちていく月",
        <= 192 => "ほぼ満月",
        < 260 => "欠けていく月",
        <= 280 => "下弦の月",
        _ => "明け方の細い月",
    };

    private static readonly string[] Directions = { "北", "北東", "東", "南東", "南", "南西", "西", "北西" };
    public static string Direction(double az) => Directions[(int)Math.Round(Norm(az) / 45) % 8];

    // =========================================================== カードの内容

    private static string Clock(DateTime t) => $"{t.Hour}:{t.Minute:00}";

    /// <summary>星空カードの内容を作る。clouds は1時間ごとの雲量（％）。取れていなければ空でよい。</summary>
    public static SkyReport Report(DateTime now, double lat, double lon, IReadOnlyDictionary<DateTime, double> clouds)
    {
        // ---- 日中は今夜の空（20時。日が長い時期は日の入りの1時間半後）を先に見せる
        var step = TimeSpan.FromMinutes(5);
        bool preview = IsSunUp(now, lat, lon);
        var at = now;
        if (preview)
        {
            var set = now;
            while (set < now.AddHours(24) && IsSunUp(set, lat, lon)) set += step;
            var eight = now.Date.AddHours(20);
            var dusk = set.AddMinutes(90);
            at = eight > dusk ? eight : dusk;
        }
        var dawn = at;
        while (dawn < at.AddHours(20) && !IsSunUp(dawn, lat, lon)) dawn += step;

        // ---- 惑星：出ているものを先に、残りは昇る順
        var up = new List<SkyPlanet>();
        var later = new List<(DateTime Rise, SkyPlanet Planet)>();
        foreach (var body in new[] { SkyBody.Venus, SkyBody.Jupiter, SkyBody.Saturn, SkyBody.Mars })
        {
            var pos = Position(body, at, lat, lon);
            DateTime? rise = null, set = null;
            DateTime topAt = at;
            double top = pos.Alt, last = pos.Alt, prev = pos.Alt;
            for (var t = at + step; t <= dawn; t += step)
            {
                double alt = last = Position(body, t, lat, lon).Alt;
                if (prev <= RiseStar && alt > RiseStar) rise ??= t - step * ((alt - RiseStar) / (alt - prev));
                if (prev > RiseStar && alt <= RiseStar) set ??= t - step * ((alt - RiseStar) / (alt - prev));
                if (alt > top) { top = alt; topAt = t; }
                prev = alt;
            }
            if (top < 5) continue;   // 今夜はほとんど見えない

            // 夜明けまで昇り続けるなら、時刻でなく「夜明け前」とする
            string peak = topAt > dawn - TimeSpan.FromMinutes(20)
                ? $"夜明け前 {top:0}°" : $"{Clock(topAt)} に {top:0}°";
            if (pos.Alt > RiseStar)
            {
                bool climbing = topAt > at + TimeSpan.FromMinutes(10);
                string where = pos.Alt < 5 ? (climbing ? "昇るところ" : "沈むところ") : $"{Direction(pos.Az)} {pos.Alt:0}°";
                string next = climbing ? peak : set is { } s ? $"{Clock(s)} に沈む" : "夜明けまで";
                up.Add(new SkyPlanet(body, pos, where, next));
            }
            else if (rise is { } r)
            {
                later.Add((r, new SkyPlanet(body, pos, $"{Clock(r)} に昇る", peak)));
            }
        }
        var planets = up.Concat(later.OrderBy(x => x.Rise).Select(x => x.Planet)).ToList();

        // ---- 観測条件：暗い時間を1時間ごとに、雲と月明かりで点を付ける
        double elong = Elongation(at);
        double lit = (1 - Cos(elong)) / 2;
        var hours = new List<(DateTime Hour, double Cloud, double Score)>();
        // 日中は今夜ぜんぶ、夜は今から後だけを見る
        var from = preview ? at.AddHours(-4) : now;
        var first = from.Date.AddHours(from.Hour);
        double SunAt(DateTime t) => Position(SkyBody.Sun, t, lat, lon).Alt;
        bool anyDark = false;
        for (var t = first; t <= dawn; t = t.AddHours(1)) anyDark |= SunAt(t.AddMinutes(30)) < -18;
        for (var t = first; t <= dawn; t = t.AddHours(1))
        {
            // 夏の高緯度などで真っ暗にならない夜は、薄明の終わりごろで代える
            if (SunAt(t.AddMinutes(30)) > (anyDark ? -18 : -6)) continue;
            if (!clouds.TryGetValue(t, out var cloud)) continue;
            bool moonUp = Position(SkyBody.Moon, t.AddMinutes(30), lat, lon).Alt > 0;
            hours.Add((t, cloud, (1 - cloud / 100) * (moonUp ? 1 - 0.5 * lit * lit : 1)));
        }

        int stars = 0;
        string verdict = "", window, range = "";
        if (hours.Count == 0)
        {
            window = clouds.Count == 0 ? "雲の予報を取得中" : "まもなく夜明け";
        }
        else
        {
            double score = hours.OrderByDescending(h => h.Score).Take(3).Average(h => h.Score);
            (stars, verdict) = score switch
            {
                >= 0.8 => (5, "絶好"),
                >= 0.6 => (4, "良い"),
                >= 0.4 => (3, "まずまず"),
                >= 0.2 => (2, "いまひとつ"),
                _ => (1, "見えにくい"),
            };
            int best = hours.FindIndex(h => h.Score == hours.Max(x => x.Score));
            bool Good(int i) => hours[i].Score >= hours[best].Score * 0.75;
            int a = best, b = best;
            while (a > 0 && Good(a - 1)) a--;
            while (b < hours.Count - 1 && Good(b + 1)) b++;
            var part = hours.GetRange(a, b - a + 1);
            double lo = Math.Round(part.Min(h => h.Cloud)), hi = Math.Round(part.Max(h => h.Cloud));
            window = stars == 1 ? "雲が多い夜" : $"見ごろ {hours[a].Hour.Hour}–{hours[b].Hour.AddHours(1).Hour}時";
            range = lo == hi ? $"雲 {lo:0}%" : $"雲 {lo:0}–{hi:0}%";
        }

        return new SkyReport(at, preview, Position(SkyBody.Moon, at, lat, lon), MoonAge(at, elong), elong, MoonName(elong),
            planets, stars, verdict, window, range);
    }
}
