using System.Collections.Generic;

namespace MyDashboard.Info;

/// <summary>星図に描く星（赤経・赤緯は度、J2000）。Label は名前を出す明るい星だけに付ける。</summary>
public sealed record Star(double Ra, double Dec, double Mag, string? Label = null, uint Rgb = 0xF4F7FB);

/// <summary>星座の線（星のキーを順につなぐ）と、名前を置く目安の星。</summary>
public sealed record Constellation(string Name, string At, string[] Lines);

/// <summary>南の空に見える主な星座（四季ぶん）。</summary>
public static class StarCatalog
{
    private const uint Red = 0xFFB08A, Orange = 0xFFC49A, Blue = 0xCFE0FF;

    public static readonly IReadOnlyDictionary<string, Star> Stars = new Dictionary<string, Star>
    {
        // ---- 冬
        ["OriA"] = new(88.79, 7.41, 0.5, "ベテルギウス", Red), ["OriB"] = new(78.63, -8.20, 0.1, "リゲル", Blue),
        ["OriG"] = new(81.28, 6.35, 1.6), ["OriK"] = new(86.94, -9.67, 2.1), ["OriZ"] = new(85.19, -1.94, 1.8),
        ["OriE"] = new(84.05, -1.20, 1.7), ["OriD"] = new(83.00, -0.30, 2.2),
        ["CMaA"] = new(101.29, -16.72, -1.4, "シリウス", Blue), ["CMaB"] = new(95.67, -17.96, 2.0),
        ["CMaD"] = new(107.10, -26.39, 1.8), ["CMaE"] = new(104.66, -28.97, 1.5), ["CMaH"] = new(111.02, -29.30, 2.4),
        ["CMiA"] = new(114.83, 5.22, 0.4, "プロキオン"), ["CMiB"] = new(111.79, 8.29, 2.9),
        ["TauA"] = new(68.98, 16.51, 0.9, "アルデバラン", Orange), ["TauB"] = new(81.57, 28.61, 1.7),
        ["TauZ"] = new(84.41, 21.14, 3.0), ["TauG"] = new(64.95, 15.63, 3.6), ["TauH"] = new(56.87, 24.11, 2.9, "すばる", Blue),
        ["AurA"] = new(79.17, 46.00, 0.1, "カペラ", 0xFFF1CF), ["AurB"] = new(89.88, 44.95, 1.9), ["AurT"] = new(89.93, 37.21, 2.6),
        ["AurI"] = new(74.25, 33.17, 2.7),
        ["GemA"] = new(113.65, 31.89, 1.6), ["GemB"] = new(116.33, 28.03, 1.1, "ポルックス", Orange), ["GemG"] = new(99.43, 16.40, 1.9),
        ["GemM"] = new(95.74, 22.51, 2.9), ["GemE"] = new(100.98, 25.13, 3.0), ["GemD"] = new(110.03, 21.98, 3.5), ["GemZ"] = new(106.03, 20.57, 3.8),
        ["LepA"] = new(83.18, -17.82, 2.6), ["LepB"] = new(82.06, -20.76, 2.8),
        // ---- 春
        ["LeoA"] = new(152.09, 11.97, 1.4, "レグルス", Blue), ["LeoH"] = new(151.83, 16.76, 3.5), ["LeoG"] = new(154.99, 19.84, 2.0),
        ["LeoZ"] = new(154.17, 23.42, 3.4), ["LeoM"] = new(148.19, 26.01, 3.9), ["LeoE"] = new(146.46, 23.77, 3.0),
        ["LeoD"] = new(168.53, 20.52, 2.6), ["LeoT"] = new(168.56, 15.43, 3.3), ["LeoB"] = new(177.26, 14.57, 2.1),
        ["VirA"] = new(201.30, -11.16, 1.0, "スピカ", Blue), ["VirG"] = new(190.42, -1.45, 2.7), ["VirD"] = new(193.90, 3.40, 3.4),
        ["VirE"] = new(195.54, 10.96, 2.8), ["VirZ"] = new(203.67, -0.60, 3.4), ["VirB"] = new(177.67, 1.76, 3.6), ["VirH"] = new(184.98, -0.67, 3.9),
        ["BooA"] = new(213.92, 19.18, 0.0, "アークトゥルス", Orange), ["BooE"] = new(221.25, 27.07, 2.4), ["BooD"] = new(228.88, 33.31, 3.5),
        ["BooB"] = new(225.49, 40.39, 3.5), ["BooG"] = new(218.02, 38.31, 3.0), ["BooR"] = new(217.96, 30.37, 3.6), ["BooH"] = new(208.67, 18.40, 2.7),
        ["CrBA"] = new(233.67, 26.71, 2.2),
        ["CrvG"] = new(183.95, -17.54, 2.6), ["CrvD"] = new(187.47, -16.52, 2.9), ["CrvB"] = new(188.60, -23.40, 2.7), ["CrvE"] = new(182.53, -22.62, 3.0),
        ["HyaA"] = new(141.90, -8.66, 2.0),
        // ---- 夏
        ["LibA"] = new(222.72, -16.04, 2.8), ["LibB"] = new(229.25, -9.38, 2.6), ["LibS"] = new(226.02, -25.28, 3.3),
        ["ScoA"] = new(247.35, -26.43, 1.0, "アンタレス", Red), ["ScoB"] = new(241.36, -19.81, 2.6), ["ScoD"] = new(240.08, -22.62, 2.3),
        ["ScoP"] = new(239.71, -26.11, 2.9), ["ScoS"] = new(245.30, -25.59, 2.9), ["ScoT"] = new(248.97, -28.22, 2.8),
        ["ScoE"] = new(252.54, -34.29, 2.3), ["ScoM"] = new(252.97, -38.05, 3.0), ["ScoZ"] = new(253.65, -42.36, 3.6),
        ["ScoH"] = new(258.04, -43.24, 3.3), ["ScoTh"] = new(264.33, -43.00, 1.9), ["ScoI"] = new(266.90, -40.13, 3.0),
        ["ScoK"] = new(265.62, -39.03, 2.4), ["ScoL"] = new(263.40, -37.10, 1.6),
        ["SgrG"] = new(271.45, -30.42, 3.0), ["SgrD"] = new(275.25, -29.83, 2.7), ["SgrE"] = new(276.04, -34.38, 1.8),
        ["SgrL"] = new(276.99, -25.42, 2.8), ["SgrP"] = new(281.41, -26.99, 3.2), ["SgrS"] = new(283.82, -26.30, 2.0),
        ["SgrT"] = new(286.74, -27.67, 3.3), ["SgrZ"] = new(285.65, -29.88, 2.6),
        ["LyrA"] = new(279.23, 38.78, 0.0, "ベガ", Blue), ["LyrB"] = new(282.52, 33.36, 3.5), ["LyrG"] = new(284.74, 32.69, 3.2),
        ["CygA"] = new(310.36, 45.28, 1.3, "デネブ"), ["CygG"] = new(305.56, 40.26, 2.2), ["CygE"] = new(311.55, 33.97, 2.5),
        ["CygD"] = new(296.24, 45.13, 2.9), ["CygB"] = new(292.68, 27.96, 3.1),
        ["AqlA"] = new(297.70, 8.87, 0.8, "アルタイル"), ["AqlG"] = new(296.56, 10.61, 2.7), ["AqlB"] = new(298.83, 6.41, 3.7),
        ["AqlD"] = new(291.37, 3.11, 3.4), ["AqlZ"] = new(286.35, 13.86, 3.0), ["AqlT"] = new(302.83, -0.82, 3.2), ["AqlL"] = new(286.56, -4.88, 3.4),
        ["HerZ"] = new(250.32, 31.60, 2.8), ["HerH"] = new(250.72, 38.92, 3.5), ["HerE"] = new(255.07, 30.93, 3.9),
        ["HerP"] = new(258.76, 36.81, 3.2), ["HerB"] = new(247.55, 21.49, 2.8), ["HerD"] = new(258.76, 24.84, 3.1),
        ["OphA"] = new(263.73, 12.56, 2.1), ["OphH"] = new(257.59, -15.72, 2.4), ["OphZ"] = new(249.29, -10.57, 2.5), ["OphB"] = new(265.87, 4.57, 2.8),
        // ---- 秋
        ["CapA"] = new(304.51, -12.54, 3.6), ["CapB"] = new(305.25, -14.78, 3.1), ["CapO"] = new(312.95, -26.92, 4.1),
        ["CapZ"] = new(321.67, -22.41, 3.7), ["CapG"] = new(325.02, -16.66, 3.7), ["CapD"] = new(326.76, -16.13, 2.9),
        ["AqrA"] = new(331.45, -0.32, 2.9), ["AqrB"] = new(322.89, -5.57, 2.9),
        ["PsAA"] = new(344.41, -29.62, 1.2, "フォーマルハウト"),
        ["PegA"] = new(346.19, 15.21, 2.5), ["PegB"] = new(345.94, 28.08, 2.4), ["PegG"] = new(3.31, 15.18, 2.8),
        ["PegE"] = new(326.05, 9.88, 2.4), ["PegZ"] = new(340.37, 10.83, 3.4), ["PegT"] = new(332.55, 6.20, 3.5),
        ["AndA"] = new(2.10, 29.09, 2.1), ["AndD"] = new(9.83, 30.86, 3.3), ["AndB"] = new(17.43, 35.62, 2.1), ["AndG"] = new(30.97, 42.33, 2.1),
        ["AriA"] = new(31.79, 23.46, 2.0), ["AriB"] = new(28.66, 20.81, 2.6),
        ["CetB"] = new(10.90, -17.99, 2.0), ["CetA"] = new(45.57, 4.09, 2.5),
    };

    public static readonly IReadOnlyList<Constellation> Constellations = new Constellation[]
    {
        new("オリオン座", "OriZ", new[] { "OriA OriZ OriK OriB OriD OriG OriA", "OriZ OriE OriD" }),
        new("おおいぬ座", "CMaE", new[] { "CMaB CMaA CMaD CMaE", "CMaD CMaH" }),
        new("こいぬ座", "CMiB", new[] { "CMiA CMiB" }),
        new("おうし座", "TauG", new[] { "TauZ TauA TauB", "TauA TauG TauH" }),
        new("ぎょしゃ座", "AurT", new[] { "AurA AurB AurT TauB AurI AurA" }),
        new("ふたご座", "GemE", new[] { "GemB GemA GemE GemM", "GemB GemD GemZ GemG" }),
        new("うさぎ座", "LepB", new[] { "LepA LepB" }),
        new("しし座", "LeoT", new[] { "LeoA LeoH LeoG LeoZ LeoM LeoE", "LeoG LeoD LeoB LeoT LeoA" }),
        new("おとめ座", "VirG", new[] { "VirB VirH VirG VirA VirZ VirD VirG", "VirD VirE" }),
        new("うしかい座", "BooE", new[] { "BooH BooA BooE BooD BooB BooG BooR BooA" }),
        new("からす座", "CrvB", new[] { "CrvG CrvD CrvB CrvE CrvG" }),
        new("てんびん座", "LibB", new[] { "LibS LibA LibB" }),
        new("さそり座", "ScoE", new[] { "ScoB ScoD ScoP", "ScoD ScoS ScoA ScoT ScoE ScoM ScoZ ScoH ScoTh ScoI ScoK ScoL" }),
        new("いて座", "SgrE", new[] { "SgrG SgrD SgrE SgrG", "SgrD SgrL SgrP SgrS SgrT SgrZ SgrE", "SgrP SgrZ" }),
        new("こと座", "LyrG", new[] { "LyrA LyrB LyrG" }),
        new("はくちょう座", "CygB", new[] { "CygA CygG CygB", "CygD CygG CygE" }),
        new("わし座", "AqlD", new[] { "AqlG AqlA AqlB", "AqlZ AqlA AqlT", "AqlA AqlD AqlL" }),
        new("ヘルクレス座", "HerD", new[] { "HerB HerZ HerH HerP HerE HerZ", "HerE HerD" }),
        new("へびつかい座", "OphH", new[] { "OphA OphB OphH OphZ" }),
        new("やぎ座", "CapZ", new[] { "CapA CapB CapO CapZ CapD CapG CapA" }),
        new("みずがめ座", "AqrA", new[] { "AqrA AqrB" }),
        new("ペガスス座", "PegZ", new[] { "PegA PegB AndA PegG PegA", "PegA PegZ PegT PegE" }),
        new("アンドロメダ座", "AndB", new[] { "AndA AndD AndB AndG" }),
        new("おひつじ座", "AriA", new[] { "AriA AriB" }),
        new("くじら座", "CetB", System.Array.Empty<string>()),
    };
}
