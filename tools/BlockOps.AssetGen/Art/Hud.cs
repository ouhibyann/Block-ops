using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The pictures of the heads-up display, outlined in ink so that they stand out from the level behind them: the trooper's
/// head beside the lives left, the weapon in hand beside its ammunition, a grenade beside the grenades left, and the sign
/// that sends the player on.
/// </summary>
internal static class Hud
{
    /// <summary>The lives left: the trooper's head, looking right.</summary>
    public const string LifePath = "art/hud/life.png";

    /// <summary>The weapon in hand when it is the pistol, pointing right.</summary>
    public const string PistolPath = "art/hud/pistol.png";

    /// <summary>The grenades left: the grenade the trooper throws.</summary>
    public const string GrenadePath = "art/hud/grenade.png";

    /// <summary>The sign that sends the player on once the way ahead opens: GO, and an arrow pointing right.</summary>
    public const string GoPath = "art/hud/go.png";

    /// <summary>How many times larger than the font the sign's letters are.</summary>
    private const int SignScale = 2;

    // The sign's spacing and its arrow, in the sign's pixels.
    private const int LetterGap = 2;
    private const int ArrowGap = 3;
    private const int ShaftLength = 6;
    private const int ShaftWidth = 6;
    private const int HeadLength = 7;

    public static void AddTo(AssetSet assets)
    {
        assets.AddImage(LifePath, Life());
        assets.AddImage(PistolPath, Pistol());
        assets.AddImage(GrenadePath, Weapons.Grenade().Cropped());
        assets.AddImage(GoPath, Go());
    }

    /// <summary>
    /// The trooper's head, drawn as <see cref="Figure.Head"/> draws it but five pixels across: studs along the top of the
    /// helmet, its brim sticking out a pixel each way, over the face with the eye on its right.
    /// </summary>
    private static Canvas Life()
    {
        var helmet = Figure.Trooper.Helmet;
        var life = new Canvas(9, 10, 1, 1);
        life.Fill(1, 0, 5, 1, helmet.Dark);
        life.StudRow(1, 0, 5, helmet, 3);
        life.Fill(1, 1, 5, 2, helmet.Mid);
        life.Fill(1, 1, 4, 1, helmet.Light);
        life[1, 2] = helmet.Light;
        life[5, 2] = helmet.Dark;
        life.Fill(0, 3, 7, 1, helmet.Mid);
        life[0, 3] = helmet.Dark;
        life[6, 3] = helmet.Dark;
        life.Fill(1, 4, 5, 4, Palette.Skin);
        life.Fill(1, 4, 5, 1, Palette.SkinDark);
        life.Fill(5, 4, 1, 4, Palette.SkinDark);
        life.Fill(4, 5, 1, 2, Palette.Ink);
        life.Outline(Palette.Ink);
        return life;
    }

    /// <summary>The pistol: a steel slide over a trigger guard and a wooden grip that slants back.</summary>
    private static Canvas Pistol()
    {
        var pistol = new Canvas(13, 9, 1, 1);
        pistol.Slab(0, 0, 11, 3, Palette.GreyRamp);
        pistol.Fill(4, 3, 3, 2, Palette.GreyDark);
        pistol[5, 3] = Rgba.Clear;
        pistol.Limb(2, 3, 1, 6, 3, Palette.BrownRamp);
        pistol.Outline(Palette.Ink);
        return pistol;
    }

    /// <summary>
    /// The sign: GO in the letters of the font, larger, then an arrow pointing right, in yellow shaded orange along the
    /// bottom and right edges of each stroke, outlined in ink. Unlike the font's, the letters' holes are large enough to
    /// leave open.
    /// </summary>
    private static Canvas Go()
    {
        var g = Lettering.Strokes('G', Palette.Yellow).Enlarged(SignScale);
        var o = Lettering.Strokes('O', Palette.Yellow).Enlarged(SignScale);
        var arrowX = g.Width + LetterGap + o.Width + ArrowGap;
        var height = g.Height;
        var strokes = new Canvas(arrowX + ShaftLength + HeadLength, height);
        strokes.Draw(g);
        strokes.Draw(o, g.Width + LetterGap, 0);
        var shaft = (height - ShaftWidth) / 2;
        strokes.Fill(arrowX, shaft, ShaftLength, ShaftWidth, Palette.Yellow);
        for (var column = 0; column < HeadLength; column++)
        {
            strokes.Fill(arrowX + ShaftLength + column, column, 1, height - (2 * column), Palette.Yellow);
        }

        var sign = new Canvas(strokes.Width + 2, height + 2, 1, 1);
        sign.Draw(strokes);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < strokes.Width; x++)
            {
                if (!strokes[x, y].IsClear && (strokes[x + 1, y].IsClear || strokes[x, y + 1].IsClear))
                {
                    sign[x, y] = Palette.Orange;
                }
            }
        }

        sign.Outline(Palette.Ink, corners: true);
        return sign;
    }
}
