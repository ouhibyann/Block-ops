using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The backdrop of the levels: the sky, the hills and the jungle, each a picture the size of the screen that repeats
/// along x. Godot draws them behind the level from the screen's top-left corner, each scrolled the slower the farther
/// back it is. They are built of blocks as the scenery is, but without outlines, and stand behind the ground, on the
/// line of its near edge.
/// </summary>
internal static class Backdrop
{
    /// <summary>The sky: shades of blue, lighter toward the horizon, and clouds.</summary>
    public const string SkyPath = "art/backdrop/sky.png";

    /// <summary>Hills of stepped blocks, pale with distance.</summary>
    public const string HillsPath = "art/backdrop/hills.png";

    /// <summary>The edge of a jungle, in the shade: trees and bushes.</summary>
    public const string JunglePath = "art/backdrop/jungle.png";

    /// <summary>The width of every picture of the backdrop, the screen's: each repeats along x at this width.</summary>
    public const int Width = 384;

    /// <summary>The height of every picture of the backdrop, the screen's.</summary>
    public const int Height = 216;

    // The y of the ground's near edge, from the top of the screen.
    private const int GroundLine = 184;

    private const int StepHeight = 8;
    private const int HillDepth = 4;
    private const int TrunkWidth = 6;
    private const int TrunkDepth = 6;
    private const int CrownDepth = TrunkDepth + 4;

    // How many rows the sky takes to turn from one shade to the next.
    private const int SkyBlend = 16;

    private const int HillSeed = 22;
    private const int LeafSeed = 23;
    private const int BarkSeed = 24;
    private const int VineSeed = 25;

    // The rows round which the sky turns a shade lighter, toward the horizon.
    private static readonly int[] SkyBands = [64, 120, 168];

    // The order in which the cells of a 4 by 4 square fill in, to blend two shades evenly.
    private static readonly int[] Bayer = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];

    // The clouds: the left and the top of the near side of each one's lowest tier, and its width.
    private static readonly (int X, int Y, int Width)[] Clouds =
        [(16, 30, 56), (118, 66, 36), (196, 22, 48), (286, 50, 64), (362, 92, 28)];

    // The hills: the x of the middle of each one's top, and the y of its top.
    private static readonly (int X, int Top)[] FarHills = [(70, 96), (252, 84)];
    private static readonly (int X, int Top)[] NearHills = [(6, 132), (150, 124), (296, 136)];

    // The trees: the x of each one's trunk, the y of the top of its crown, and how far back it stands.
    private static readonly (int X, int Top, int Recess)[] Trees = [(24, 44, 8), (118, 70, 4), (214, 34, 12), (302, 60, 6)];

    // The bushes along the foot of the trees: the x of each one, its width and its height.
    private static readonly (int X, int Width, int Height)[] Bushes =
        [(0, 28, 20), (40, 20, 14), (84, 32, 24), (150, 24, 16), (196, 30, 22), (252, 18, 12), (290, 34, 26), (348, 22, 16)];

    public static void AddTo(AssetSet assets)
    {
        var sky = Sky();
        var hills = Hills();
        var jungle = Jungle();
        assets.AddImage(SkyPath, sky);
        assets.AddImage(HillsPath, hills);
        assets.AddImage(JunglePath, jungle);

        // The pictures over each other, as a level shows them before it scrolls, the ground in front.
        var view = new Canvas(Width, Height);
        view.Draw(sky);
        view.Draw(hills);
        view.Draw(jungle);
        view.Draw(Scenery.Stretched(Props.Ground(), Props.Tile, Scenery.Depth, Width + Scenery.Depth), 0, GroundLine - Scenery.Depth);
        assets.AddPreview("backdrop", view);
    }

    /// <summary>The sky: bands of blue, blended, lighter toward the horizon, and clouds of stacked slabs.</summary>
    private static Canvas Sky()
    {
        var sky = new Canvas(Width, Height);
        for (var row = 0; row < Height; row++)
        {
            for (var column = 0; column < Width; column++)
            {
                var cell = Bayer[((row % 4) * 4) + (column % 4)];
                sky[column, row] = Palette.SkyRamp[SkyBands.Count(band => (row - band + (SkyBlend / 2)) * 16 / SkyBlend > cell)];
            }
        }

        var clouds = new Model();
        foreach (var (x, y, width) in Clouds)
        {
            clouds.Add(
                Place.Origin,
                Scenery.Block(x, y, width, 5, Cloud, depth: 8),
                Scenery.Block(x + (width / 5), y - 4, width * 3 / 5, 4, Cloud, recess: 2, depth: 4),
                Scenery.Block(x + (width * 2 / 5), y - 7, width / 4, 3, Cloud, recess: 3, depth: 2));
        }

        Scenery.Draw(sky, Wrapped(clouds));
        return sky;
    }

    /// <summary>A cloud: white on top, pale blue at the sides, shaded underneath.</summary>
    private static Texel Cloud(Face face, int u, int v, int width, int height) =>
        new(Palette.SkyRamp, face == Face.Near && v == height - 1 ? Ramp.MidTone : Ramp.LightTone);

    /// <summary>The hills: a far row, paler, behind a near one, each hill a pile of slabs, narrower the higher.</summary>
    private static Canvas Hills()
    {
        var hills = new Model();
        foreach (var (x, top) in FarHills)
        {
            hills.Add(Place.Origin, 1, Hill(x, top, HillDepth + 2, HillSeed + x));
        }

        foreach (var (x, top) in NearHills)
        {
            hills.Add(Place.Origin, Hill(x, top, 0, HillSeed + x));
        }

        var picture = new Canvas(Width, Height);
        Scenery.Draw(picture, Wrapped(hills));
        return picture;
    }

    /// <summary>
    /// A hill whose top is at <paramref name="top"/>, the middle of its top at <paramref name="middle"/>, set back
    /// <paramref name="recess"/> blocks: slabs <see cref="StepHeight"/> pixels high down to the ground line, each
    /// reaching out beyond the one on it by a few pixels on each side, more or fewer, so that it shows a ledge there.
    /// </summary>
    private static IEnumerable<Box> Hill(int middle, int top, int recess, int seed)
    {
        var paint = Hillside(seed);
        var width = 16 + (4 * Scenery.Pick(seed, 0, 0, 3));
        var left = middle - (width / 2);
        // Set back, the hill is drawn as many pixels higher: its slabs go on down until they reach the ground line all
        // the same.
        for (var y = top; y - recess < GroundLine; y += StepHeight)
        {
            yield return Scenery.Block(left, y, width, StepHeight, paint, recess, HillDepth);
            var (outLeft, outRight) = (6 + Scenery.Pick(seed, y, 1, 7), 6 + Scenery.Pick(seed, y, 2, 7));
            left -= outLeft;
            width += outLeft + outRight;
        }
    }

    private static Paint Hillside(int seed) => (face, u, v, _, _) =>
        new(Palette.HazeRamp, Ramp.MidTone + Paints.Speckle(seed + (int)face, u / 2, v / 2, 6));

    /// <summary>The edge of a jungle, a tone darker for the shade: trees standing back, bushes along their feet.</summary>
    private static Canvas Jungle()
    {
        var jungle = new Model();
        foreach (var (x, top, recess) in Trees)
        {
            var leaves = Leaves(LeafSeed + x);
            jungle.Add(
                Place.Origin,
                -1,
                Scenery.Block(x, top + 18, TrunkWidth, GroundLine - top - 18, Bark, recess, TrunkDepth));

            // The crown reaches 2 blocks nearer than the trunk and 2 farther: set back 2 blocks less, it is drawn 2
            // pixels left and down of where the trunk's would be, which its rectangles make up for.
            var (left, crownTop) = (x + 2, top - 2);
            var vines = Leaves(VineSeed + x);
            jungle.Add(
                Place.Origin,
                -1,
                Scenery.Block(left - 14, crownTop + 6, 34, 14, leaves, recess - 2, CrownDepth),
                Scenery.Block(left - 6, crownTop, 18, 8, leaves, recess - 2, CrownDepth - 2),
                Scenery.Block(left - 20, crownTop + 14, 12, 8, leaves, recess - 2, CrownDepth - 2),
                Scenery.Block(left + 14, crownTop + 16, 12, 8, leaves, recess - 2, CrownDepth - 2),
                Scenery.Block(left - 17, crownTop + 22, 1, 6 + Scenery.Pick(VineSeed, x, 0, 10), vines, recess - 2, 1),
                Scenery.Block(left - 9, crownTop + 20, 1, 10 + Scenery.Pick(VineSeed, x, 1, 14), vines, recess - 2, 1),
                Scenery.Block(left + 11, crownTop + 20, 1, 4 + Scenery.Pick(VineSeed, x, 2, 8), vines, recess - 2, 1),
                Scenery.Block(left + 21, crownTop + 24, 1, 8 + Scenery.Pick(VineSeed, x, 3, 12), vines, recess - 2, 1));
        }

        foreach (var (x, width, height) in Bushes)
        {
            var leaves = Leaves(LeafSeed + x + 1);
            jungle.Add(
                Place.Origin,
                -1,
                Scenery.Block(x, GroundLine - height, width, height, leaves),
                Scenery.Block(x + 3, GroundLine - height - 5, width - 8, 5, leaves, recess: 2, depth: Scenery.Depth - 4));
        }

        var picture = new Canvas(Width, Height);
        Scenery.Draw(picture, Wrapped(jungle));
        return picture;
    }

    private static Paint Leaves(int seed) => (face, u, v, _, _) =>
        new(Palette.TurfRamp, Ramp.MidTone + Paints.Speckle(seed + (int)face, u / 2, v / 2, 3));

    /// <summary>Bark, in ridges up the trunk.</summary>
    private static Texel Bark(Face face, int u, int v, int width, int height) =>
        new(Palette.BrownRamp, Ramp.MidTone - (u % 3 == 2 ? 1 : 0) + Paints.Speckle(BarkSeed + (int)face, u, v / 4, 6));

    /// <summary>
    /// <paramref name="model"/>, with a copy a picture's width to its left and another to its right: drawn on a
    /// picture, what crosses one of its edges comes back in at the other, so that it repeats along x without a seam.
    /// </summary>
    private static Model Wrapped(Model model)
    {
        var wrapped = new Model();
        foreach (var shift in (int[])[-Width, 0, Width])
        {
            wrapped.Add(Place.At(shift, 0, 0), model);
        }

        return wrapped;
    }
}
