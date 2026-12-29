namespace BlockOps.AssetGen.Imaging;

/// <summary>
/// Five shades of one material, from the shadow to the shine. The faces of a block take them by the light: its top a
/// shade lighter than its near side, and its front a shade darker.
/// </summary>
internal sealed record Ramp(Rgba Deep, Rgba Dark, Rgba Mid, Rgba Light, Rgba Shine)
{
    public const int DeepTone = 0;
    public const int DarkTone = 1;
    public const int MidTone = 2;
    public const int LightTone = 3;
    public const int ShineTone = 4;

    /// <summary>The shade <paramref name="tone"/>, from <see cref="DeepTone"/> to <see cref="ShineTone"/>, held there.</summary>
    public Rgba this[int tone] => tone switch
    {
        <= DeepTone => Deep,
        DarkTone => Dark,
        MidTone => Mid,
        LightTone => Light,
        _ => Shine,
    };

    /// <summary>A material that the light doesn't change, such as an eye or a glow.</summary>
    public static Ramp Flat(Rgba colour) => new(colour, colour, colour, colour, colour);
}

/// <summary>
/// Every colour the art uses. Keeping to a palette keeps the sprites consistent: a test checks that each pixel of the
/// generated images is clear or one of these.
/// </summary>
internal static class Palette
{
    public static readonly Rgba Ink = new(24, 20, 28);
    public static readonly Rgba White = new(255, 255, 255);
    public static readonly Rgba Cream = new(240, 234, 214);

    public static readonly Rgba OliveDeep = new(36, 46, 26);
    public static readonly Rgba OliveDark = new(58, 72, 36);
    public static readonly Rgba Olive = new(86, 104, 50);
    public static readonly Rgba OliveLight = new(122, 142, 68);
    public static readonly Rgba OliveShine = new(166, 182, 100);

    public static readonly Rgba TanDeep = new(84, 62, 38);
    public static readonly Rgba TanDark = new(122, 94, 58);
    public static readonly Rgba Tan = new(162, 130, 84);
    public static readonly Rgba TanLight = new(198, 168, 114);
    public static readonly Rgba TanShine = new(230, 208, 158);

    public static readonly Rgba RedDeep = new(76, 18, 22);
    public static readonly Rgba RedDark = new(118, 28, 28);
    public static readonly Rgba Red = new(168, 44, 36);
    public static readonly Rgba RedLight = new(214, 82, 56);
    public static readonly Rgba RedShine = new(244, 138, 94);

    public static readonly Rgba SkinDeep = new(124, 74, 50);
    public static readonly Rgba SkinDark = new(172, 112, 78);
    public static readonly Rgba Skin = new(218, 156, 112);
    public static readonly Rgba SkinLight = new(240, 192, 146);
    public static readonly Rgba SkinShine = new(252, 224, 188);

    public static readonly Rgba BrownDeep = new(46, 30, 20);
    public static readonly Rgba BrownDark = new(76, 50, 30);
    public static readonly Rgba Brown = new(110, 76, 44);
    public static readonly Rgba BrownLight = new(148, 106, 62);
    public static readonly Rgba BrownShine = new(188, 146, 92);

    public static readonly Rgba GreyDeep = new(30, 32, 40);
    public static readonly Rgba GreyDark = new(52, 56, 66);
    public static readonly Rgba Grey = new(84, 90, 102);
    public static readonly Rgba GreyLight = new(128, 136, 148);
    public static readonly Rgba Steel = new(184, 192, 202);

    public static readonly Rgba StoneDeep = new(56, 52, 50);
    public static readonly Rgba StoneDark = new(86, 80, 74);
    public static readonly Rgba Stone = new(120, 112, 102);
    public static readonly Rgba StoneLight = new(156, 148, 134);
    public static readonly Rgba StoneShine = new(194, 186, 168);

    public static readonly Rgba TurfDeep = new(20, 52, 32);
    public static readonly Rgba TurfDark = new(32, 82, 40);
    public static readonly Rgba Turf = new(54, 120, 50);
    public static readonly Rgba TurfLight = new(92, 158, 62);
    public static readonly Rgba TurfShine = new(146, 194, 84);

    public static readonly Rgba EarthDeep = new(60, 40, 32);
    public static readonly Rgba EarthDark = new(92, 62, 44);
    public static readonly Rgba Earth = new(126, 90, 62);
    public static readonly Rgba EarthLight = new(160, 122, 84);
    public static readonly Rgba EarthShine = new(190, 154, 110);

    public static readonly Rgba HazeDeep = new(48, 86, 96);
    public static readonly Rgba HazeDark = new(64, 108, 110);
    public static readonly Rgba Haze = new(86, 132, 124);
    public static readonly Rgba HazeLight = new(116, 158, 140);
    public static readonly Rgba HazeShine = new(150, 186, 160);

    public static readonly Rgba SkyDeep = new(70, 120, 176);
    public static readonly Rgba SkyDark = new(94, 146, 198);
    public static readonly Rgba Sky = new(128, 176, 216);
    public static readonly Rgba SkyLight = new(172, 206, 230);
    public static readonly Rgba Cloud = new(230, 240, 244);

    public static readonly Rgba Ember = new(196, 64, 24);
    public static readonly Rgba Orange = new(244, 138, 36);
    public static readonly Rgba Yellow = new(255, 216, 88);
    public static readonly Rgba Flash = new(255, 248, 210);

    public static readonly Ramp OliveRamp = new(OliveDeep, OliveDark, Olive, OliveLight, OliveShine);
    public static readonly Ramp TanRamp = new(TanDeep, TanDark, Tan, TanLight, TanShine);
    public static readonly Ramp RedRamp = new(RedDeep, RedDark, Red, RedLight, RedShine);
    public static readonly Ramp SkinRamp = new(SkinDeep, SkinDark, Skin, SkinLight, SkinShine);
    public static readonly Ramp BrownRamp = new(BrownDeep, BrownDark, Brown, BrownLight, BrownShine);
    public static readonly Ramp GreyRamp = new(GreyDeep, GreyDark, Grey, GreyLight, Steel);
    public static readonly Ramp SteelRamp = new(GreyDark, Grey, GreyLight, Steel, White);
    public static readonly Ramp StoneRamp = new(StoneDeep, StoneDark, Stone, StoneLight, StoneShine);
    public static readonly Ramp TurfRamp = new(TurfDeep, TurfDark, Turf, TurfLight, TurfShine);
    public static readonly Ramp EarthRamp = new(EarthDeep, EarthDark, Earth, EarthLight, EarthShine);
    public static readonly Ramp HazeRamp = new(HazeDeep, HazeDark, Haze, HazeLight, HazeShine);
    public static readonly Ramp SkyRamp = new(SkyDeep, SkyDark, Sky, SkyLight, Cloud);
    public static readonly Ramp CreamRamp = new(TanDark, TanLight, TanShine, Cream, White);
    public static readonly Ramp FireRamp = new(RedDark, Ember, Orange, Yellow, Flash);

    /// <summary>The yellow of the special enemies: nobody else wears it.</summary>
    public static readonly Ramp GoldRamp = new(TanDark, Orange, Yellow, Yellow, Flash);

    /// <summary>The whole palette, clear excepted.</summary>
    public static readonly IReadOnlyList<Rgba> All =
    [
        Ink, White, Cream,
        OliveDeep, OliveDark, Olive, OliveLight, OliveShine,
        TanDeep, TanDark, Tan, TanLight, TanShine,
        RedDeep, RedDark, Red, RedLight, RedShine,
        SkinDeep, SkinDark, Skin, SkinLight, SkinShine,
        BrownDeep, BrownDark, Brown, BrownLight, BrownShine,
        GreyDeep, GreyDark, Grey, GreyLight, Steel,
        StoneDeep, StoneDark, Stone, StoneLight, StoneShine,
        TurfDeep, TurfDark, Turf, TurfLight, TurfShine,
        EarthDeep, EarthDark, Earth, EarthLight, EarthShine,
        HazeDeep, HazeDark, Haze, HazeLight, HazeShine,
        SkyDeep, SkyDark, Sky, SkyLight, Cloud,
        Ember, Orange, Yellow, Flash,
    ];
}
