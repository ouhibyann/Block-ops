namespace BlockOps.AssetGen.Imaging;

/// <summary>Shades of one material, from the shadow to the shine. Bricks are lit from the top left.</summary>
internal sealed record Ramp(Rgba Dark, Rgba Mid, Rgba Light, Rgba Shine);

/// <summary>
/// Every colour the art uses. Keeping to a small palette keeps the sprites consistent: a test checks that each pixel of
/// the generated images is clear or one of these.
/// </summary>
internal static class Palette
{
    public static readonly Rgba Ink = new(24, 20, 28);

    public static readonly Rgba OliveDark = new(46, 58, 30);
    public static readonly Rgba Olive = new(76, 94, 46);
    public static readonly Rgba OliveLight = new(110, 132, 66);
    public static readonly Rgba OliveShine = new(150, 170, 96);

    public static readonly Rgba TanDark = new(110, 86, 52);
    public static readonly Rgba Tan = new(160, 128, 82);
    public static readonly Rgba TanLight = new(200, 170, 116);

    public static readonly Rgba RedDark = new(110, 24, 22);
    public static readonly Rgba Red = new(170, 40, 34);
    public static readonly Rgba RedLight = new(220, 80, 60);

    public static readonly Rgba SkinDark = new(176, 120, 84);
    public static readonly Rgba Skin = new(226, 170, 124);

    public static readonly Rgba BrownDark = new(60, 40, 24);
    public static readonly Rgba Brown = new(100, 68, 38);
    public static readonly Rgba BrownLight = new(144, 102, 58);

    public static readonly Rgba GreyDark = new(44, 46, 52);
    public static readonly Rgba Grey = new(84, 88, 96);
    public static readonly Rgba GreyLight = new(140, 146, 156);
    public static readonly Rgba Steel = new(200, 206, 214);

    public static readonly Rgba White = new(255, 255, 255);
    public static readonly Rgba Cream = new(240, 236, 220);

    public static readonly Rgba Yellow = new(255, 236, 120);
    public static readonly Rgba Orange = new(255, 160, 48);
    public static readonly Rgba Ember = new(220, 90, 30);

    public static readonly Rgba TurfDark = new(40, 92, 40);
    public static readonly Rgba Turf = new(64, 140, 56);
    public static readonly Rgba TurfLight = new(110, 190, 80);

    public static readonly Rgba StoneDark = new(70, 62, 54);
    public static readonly Rgba Stone = new(108, 96, 82);
    public static readonly Rgba StoneLight = new(146, 132, 112);

    public static readonly Ramp OliveRamp = new(OliveDark, Olive, OliveLight, OliveShine);
    public static readonly Ramp TanRamp = new(TanDark, Tan, TanLight, Cream);
    public static readonly Ramp RedRamp = new(RedDark, Red, RedLight, Orange);
    public static readonly Ramp SkinRamp = new(SkinDark, Skin, Skin, Cream);
    public static readonly Ramp BrownRamp = new(BrownDark, Brown, BrownLight, TanLight);
    public static readonly Ramp GreyRamp = new(GreyDark, Grey, GreyLight, Steel);
    public static readonly Ramp SteelRamp = new(Grey, GreyLight, Steel, White);
    public static readonly Ramp CreamRamp = new(TanLight, Cream, White, White);
    public static readonly Ramp TurfRamp = new(TurfDark, Turf, TurfLight, Yellow);
    public static readonly Ramp StoneRamp = new(StoneDark, Stone, StoneLight, Cream);
    public static readonly Ramp FireRamp = new(Ember, Orange, Yellow, White);

    /// <summary>The whole palette, clear excepted.</summary>
    public static readonly IReadOnlyList<Rgba> All =
    [
        Ink,
        OliveDark, Olive, OliveLight, OliveShine,
        TanDark, Tan, TanLight,
        RedDark, Red, RedLight,
        SkinDark, Skin,
        BrownDark, Brown, BrownLight,
        GreyDark, Grey, GreyLight, Steel,
        White, Cream,
        Yellow, Orange, Ember,
        TurfDark, Turf, TurfLight,
        StoneDark, Stone, StoneLight,
    ];
}
