using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>What the player picks up, built of blocks and outlined: the crates of the heavy weapons.</summary>
internal static class Pickups
{
    /// <summary>
    /// The crate of the heavy machine gun: its SpriteFrames resource, without its extension. The origin is on the ground,
    /// under its middle.
    /// </summary>
    public const string HeavyCratePath = "art/pickups/crate_h";

    private const int CrateWidth = 20;
    private const int CrateHeight = 18;
    private const int CrateDepth = 6;

    // A glint crosses the crate, then it rests as long again.
    private const double GlintSpeed = 20;
    private const int GlintFrames = 10;
    private const int RestFrames = 12;
    private const int GlintStep = 4;

    public static void AddTo(AssetSet assets)
    {
        var glint = Enumerable.Range(0, GlintFrames + RestFrames).Select(frame => WeaponCrate('H', frame)).ToList();
        assets.AddSpriteFrames(HeavyCratePath, [Animation.Of("wait", GlintSpeed, true, glint)]);
    }

    /// <summary>
    /// A weapon crate: a red box in a frame of steel, the <paramref name="letter"/> of its weapon across its near side,
    /// a glint of light on its way over it.
    /// </summary>
    private static Canvas WeaponCrate(char letter, int frame)
    {
        var strokes = Lettering.Strokes(letter, Palette.White).Enlarged(2);
        Texel Side(Face face, int u, int v, int width, int height)
        {
            var glint = face == Face.Near && u + v - (frame * GlintStep) is >= -3 and <= 0 ? 1 : 0;
            var (x, y) = (u - ((width - strokes.Width) / 2), v - ((height - strokes.Height) / 2));
            if (face == Face.Near && strokes.Contains(x, y) && !strokes[x, y].IsClear)
            {
                return new(Palette.CreamRamp, Ramp.LightTone + glint);
            }

            return u == 0 || v == 0 || u == width - 1 || v == height - 1
                ? new(Palette.SteelRamp, Ramp.MidTone + glint)
                : new(Palette.RedRamp, Ramp.MidTone + glint);
        }

        var crate = new Canvas(CrateWidth + CrateDepth + 2, CrateHeight + CrateDepth + 2, (CrateWidth / 2) + 1, CrateHeight + CrateDepth + 1);
        Scenery.Draw(crate, new Model().Add(
            Place.Origin, Scenery.Block(-CrateWidth / 2, -CrateHeight, CrateWidth, CrateHeight, Side, depth: CrateDepth)));
        crate.Outline(Palette.Ink);
        return crate;
    }
}
