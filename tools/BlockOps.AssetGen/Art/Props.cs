using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The pieces the training ground is built from, of blocks, as <see cref="Scenery"/> builds them. The ground and the
/// planks are nine-patches, cut by <see cref="Scenery.NinePatch"/>: a piece of either is drawn as wide as its collision
/// shape, a whole number of <see cref="Tile"/>s, plus <see cref="Scenery.Depth"/> pixels for its right end, and as high
/// as its collision shape plus as many for its top, the ground a course of earth more. The cable repeats along y. The
/// free-standing props are outlined, the tiles are not.
/// </summary>
internal static class Props
{
    /// <summary>
    /// The ground: grass over courses of earth cubes, 32 pixels down to the bottom of the screen, and a course more,
    /// which shows as the screen shakes. A nine-patch.
    /// </summary>
    public const string GroundPath = "art/props/ground.png";

    /// <summary>A wooden crate, 32 pixels square, its origin at its centre.</summary>
    public const string CratePath = "art/props/crate.png";

    /// <summary>A platform, 8 pixels thick: a deck of planks on a steel beam. A nine-patch.</summary>
    public const string PlankPath = "art/props/plank.png";

    /// <summary>A stone slab hanging low, 64 by 16 pixels, its origin at its centre.</summary>
    public const string SlabPath = "art/props/slab.png";

    /// <summary>A steel cable, 2 pixels wide. It repeats along y.</summary>
    public const string CablePath = "art/props/cable.png";

    /// <summary>The post of a target dummy, its origin at the foot of the post.</summary>
    public const string DummyPostPath = "art/props/dummy_post.png";

    /// <summary>The board of a target dummy, its origin at the foot of the post.</summary>
    public const string DummyBoardPath = "art/props/dummy_board.png";

    /// <summary>The checkpoint flag's SpriteFrames resource, without its extension, its origin at the foot of the pole.</summary>
    public const string FlagPath = "art/props/flag";

    /// <summary>The width of the tile that the ground and the planks repeat, in pixels: each piece is a whole number of them wide.</summary>
    public const int Tile = 16;

    // The ground is built of cubes this many pixels on a side.
    private const int Cube = 8;
    private const int GroundHeight = 32 + Cube;
    private const int PlankHeight = 8;
    private const int DeckHeight = 3;
    private const int PlankWidth = 4;
    private const int CrateSize = 32;
    private const int CrateBoard = 4;
    private const int SlabWidth = 64;
    private const int SlabHeight = 16;
    private const int StoneLength = 16;
    private const int CableTwist = 4;
    private const int BannerLength = 12;
    private const int BannerHeight = 9;
    private const double WaveSpeed = 6;

    // Seeds of the scattered details, one for each kind.
    private const int GrassSeed = 11;
    private const int SoilSeed = 12;
    private const int DripSeed = 13;
    private const int PebbleSeed = 14;
    private const int WoodSeed = 15;
    private const int StoneSeed = 16;

    /// <summary>Where the cables hang from the slab: the x of each, from its centre, as the slab's blocks are.</summary>
    private static readonly int[] CableXs = [-30, 26];

    public static void AddTo(AssetSet assets)
    {
        var ground = Ground();
        var plank = Scenery.NinePatch(Run(PlankHeight, Planks), Tile, Scenery.Depth);
        var crate = Crate();
        var post = DummyPost();
        var board = DummyBoard();
        var flag = Scenery.Trimmed([.. Enumerable.Range(0, 3).Select(Flag)]);
        assets.AddImage(GroundPath, ground);
        assets.AddImage(CratePath, crate);
        assets.AddImage(PlankPath, plank);
        assets.AddImage(SlabPath, Slab());
        assets.AddImage(CablePath, Cable());
        assets.AddImage(DummyPostPath, post);
        assets.AddImage(DummyBoardPath, board);
        assets.AddSpriteFrames(FlagPath, [Animation.Of("wave", WaveSpeed, true, flag)]);

        // The pieces put together as in a level, to look at them side by side.
        var scene = new Canvas(208, 112);
        scene.Draw(Scenery.Stretched(plank, Tile, Scenery.Depth, 80 + Scenery.Depth), 72, 36);
        scene.Draw(Scenery.Stretched(ground, Tile, Scenery.Depth, 160 + Scenery.Depth), 0, 72);
        scene.Draw(crate, 32, 64);
        scene.Draw(post, 120, 80);
        scene.Draw(board, 120, 80);
        scene.Draw(flag[0], 176, 80);
        assets.AddPreview("props-scene", scene);
    }

    /// <summary>The nine-patch of the ground: grass on top, its turf hanging over the first course of earth cubes.</summary>
    public static Canvas Ground() => Scenery.NinePatch(
        Run(GroundHeight, width => [Scenery.Block(0, 0, width, GroundHeight, Soil)]), Tile, Scenery.Depth);

    /// <summary>
    /// A piece two tiles wide, built by <paramref name="boxes"/> for that width, <paramref name="height"/> pixels high,
    /// to cut a nine-patch from: its origin at the top-left corner of its near side.
    /// </summary>
    private static Canvas Run(int height, Func<int, IEnumerable<Box>> boxes)
    {
        const int width = 2 * Tile;
        var run = new Canvas(width + Scenery.Depth, Scenery.Depth + height, 0, Scenery.Depth);
        Scenery.Draw(run, new Model().Add(Place.Origin, boxes(width)));
        return run;
    }

    /// <summary>The faces of the ground: grass on top; at the sides, the earth under it, its tiles running on round the end.</summary>
    private static Texel Soil(Face face, int u, int v, int width, int height) => face switch
    {
        Face.Top => new(Palette.TurfRamp, Ramp.MidTone + Paints.Speckle(GrassSeed, u % Tile, v, 4)),
        Face.Front => Earth(u + Tile, v),
        _ => Earth(u % Tile, v),
    };

    /// <summary>
    /// The side of the ground at <paramref name="column"/>, <paramref name="row"/> pixels down from its top: turf over
    /// cubes of earth, each with a pebble or not, the courses darker the deeper they lie.
    /// </summary>
    private static Texel Earth(int column, int row)
    {
        if (row < TurfDepth(column))
        {
            return new(Palette.TurfRamp, Ramp.MidTone + Paints.Speckle(GrassSeed + 1, column, row, 4));
        }

        if (Pebble(column, row) is { } pebble)
        {
            return pebble;
        }

        var tone = Ramp.MidTone + Paints.Speckle(SoilSeed, column, row, 5) - (row >= 2 * Cube ? 1 : 0);
        if (row % Cube == Cube - 1 || column % Cube == Cube - 1)
        {
            tone--;
        }

        return new(Palette.EarthRamp, tone);
    }

    /// <summary>How far the turf hangs down the side of the ground at <paramref name="column"/>.</summary>
    private static int TurfDepth(int column) => 2 + Scenery.Pick(DripSeed, column, 0, 8) switch
    {
        < 4 => 0,
        < 7 => 1,
        _ => 2,
    };

    /// <summary>The texel of the pebble in the cube of earth at <paramref name="column"/> and <paramref name="row"/>, if it shows there.</summary>
    private static Texel? Pebble(int column, int row)
    {
        var (cubeX, cubeY) = (column / Cube, row / Cube);
        if (cubeY == 0 || Scenery.Pick(PebbleSeed, cubeX, cubeY, 3) == 0)
        {
            return null;
        }

        var dx = (column % Cube) - 1 - Scenery.Pick(PebbleSeed + 1, cubeX, cubeY, 5);
        var dy = (row % Cube) - 1 - Scenery.Pick(PebbleSeed + 2, cubeX, cubeY, 5);
        return dx is 0 or 1 && dy is 0 or 1
            ? (Texel?)new Texel(Palette.StoneRamp, Ramp.MidTone + (dx + dy == 0 ? 1 : dx + dy == 2 ? -1 : 0))
            : null;
    }

    /// <summary>A platform: a deck of planks on a steel beam set back under it.</summary>
    private static IEnumerable<Box> Planks(int width) =>
    [
        Scenery.Block(0, 0, width, DeckHeight, Deck),
        Scenery.Block(0, DeckHeight, width, PlankHeight - DeckHeight, Beam, recess: 1, depth: Scenery.Depth - 2),
    ];

    /// <summary>The planks of a deck, laid across it, a dark gap between each two, nailed at both ends.</summary>
    private static Texel Deck(Face face, int u, int v, int width, int height)
    {
        if (face == Face.Front)
        {
            return new(Palette.BrownRamp, Ramp.MidTone + Paints.Speckle(WoodSeed, u / 2, v, 4));
        }

        var column = u % Tile;
        var plank = column / PlankWidth;
        if (face == Face.Top && column % PlankWidth == 1 && (v == 1 || v == height - 2))
        {
            return new(Palette.SteelRamp, Ramp.DarkTone);
        }

        var tone = Ramp.MidTone - (Scenery.Pick(WoodSeed, plank, 0, 3) == 0 ? 1 : 0)
            + Paints.Speckle(WoodSeed + (int)face, column, v / 2, 6)
            - (column % PlankWidth == PlankWidth - 1 ? 1 : 0);
        return new(Palette.BrownRamp, tone);
    }

    /// <summary>A steel beam: flanges along its top and its bottom, rivets along its web.</summary>
    private static Texel Beam(Face face, int u, int v, int width, int height)
    {
        if (face == Face.Near && v == height / 2 && u % Cube == 3)
        {
            return new(Palette.SteelRamp, Ramp.LightTone);
        }

        return new(Palette.GreyRamp, v == 0 || v == height - 1 ? Ramp.MidTone : Ramp.DarkTone);
    }

    /// <summary>
    /// A crate: a frame of boards round its near side, braced across, steel at its corners; the panel inside set back,
    /// in the boards' shadow.
    /// </summary>
    private static Canvas Crate()
    {
        const int half = CrateSize / 2;
        const int inner = half - CrateBoard;
        var crate = new Canvas(CrateSize + Scenery.Depth + 2, CrateSize + Scenery.Depth + 2, half + 1, half + Scenery.Depth + 1);
        var model = new Model()
            .Add(
                Place.Origin,
                Scenery.Block(-half, -half, CrateBoard, CrateSize, Bolted, depth: 1),
                Scenery.Block(inner, -half, CrateBoard, CrateSize, Bolted, depth: 1),
                Scenery.Block(-inner, -half, 2 * inner, CrateBoard, Grain(WoodSeed), depth: 1),
                Scenery.Block(-inner, inner, 2 * inner, CrateBoard, Grain(WoodSeed + 1), depth: 1),
                Scenery.Block(-half, -half, CrateSize, CrateSize, CrateBody, recess: 1, depth: Scenery.Depth - 1))
            .Add(
                new Place(Turn.Swing(45), new Vector(2 - inner, -inner, 0)),
                Box.Of(0, -CrateBoard / 2, 1, 34, CrateBoard, 1, Grain(WoodSeed + 2)));
        Scenery.Draw(crate, model);
        crate.Outline(Palette.Ink);
        return crate;
    }

    /// <summary>
    /// The body of a crate: on its near side, the planks inside the frame, standing; on its top and its right end, a
    /// frame of boards painted round planks laid along it.
    /// </summary>
    private static Texel CrateBody(Face face, int u, int v, int width, int height)
    {
        var (rim, seam) = face switch
        {
            Face.Top => (u < CrateBoard || u >= width - CrateBoard || v == 0, u % 6 == 5),
            Face.Front => (v < CrateBoard || v >= height - CrateBoard || u == width - 1, v % 6 == 5),
            _ => (false, u % 6 == 5),
        };
        var tone = Ramp.MidTone + Paints.Speckle(WoodSeed + (int)face, u, v / 3, 5)
            - (rim ? 0 : face == Face.Near ? 0 : 1)
            - (!rim && seam ? 1 : 0);
        return new(Palette.BrownRamp, tone);
    }

    /// <summary>An upright board of a crate's frame, a steel plate bolted at each end of its near side.</summary>
    private static Texel Bolted(Face face, int u, int v, int width, int height)
    {
        var end = v < 3 ? v : v >= height - 3 ? v - (height - 3) : -1;
        if (face == Face.Near && end is 1 or 2 && u is 1 or 2)
        {
            return new(Palette.SteelRamp, u == 1 && end == 1 ? Ramp.LightTone : Ramp.MidTone);
        }

        return Grain(WoodSeed + 3, upright: true)(face, u, v, width, height);
    }

    /// <summary>Wood, its grain in streaks along u, or along v if <paramref name="upright"/>.</summary>
    private static Paint Grain(int seed, bool upright = false) => (face, u, v, _, _) =>
        new(Palette.BrownRamp, Ramp.MidTone + (upright
            ? Paints.Speckle(seed + (int)face, u, v / 3, 4)
            : Paints.Speckle(seed + (int)face, u / 3, v, 4)));

    /// <summary>A slab of four stones hanging low, an eye-bolt on its top for each cable.</summary>
    private static Canvas Slab()
    {
        const int halfWidth = SlabWidth / 2;
        const int halfHeight = SlabHeight / 2;
        var slab = new Canvas(SlabWidth + Scenery.Depth + 2, SlabHeight + Scenery.Depth + 8, halfWidth + 1, halfHeight + Scenery.Depth + 6);
        var model = new Model().Add(
            Place.Origin, Scenery.Block(-halfWidth, -halfHeight, SlabWidth, SlabHeight, Masonry));
        foreach (var x in CableXs)
        {
            model.Add(Place.Origin, Box.Of(x - 1, halfHeight, -4, 3, 1, 3, Paints.Solid(Palette.SteelRamp)));
        }

        Scenery.Draw(slab, model);
        slab.Outline(Palette.Ink);
        return slab.Cropped();
    }

    /// <summary>Stones <see cref="StoneLength"/> pixels long, their edges dressed: lit along the top and the left, shaded along the bottom and the right.</summary>
    private static Texel Masonry(Face face, int u, int v, int width, int height)
    {
        var along = face == Face.Front ? u : u % StoneLength;
        var length = face == Face.Front ? width : StoneLength;
        var tone = Ramp.MidTone + Paints.Speckle(StoneSeed + (int)face, u, v, 8);
        if (along == 0 || v == 0)
        {
            tone++;
        }
        else if (along == length - 1 || v == height - 1)
        {
            tone--;
        }

        return new(Palette.StoneRamp, tone);
    }

    /// <summary>A twisted steel cable: its near side and its right side, the strands catching the light in turn.</summary>
    private static Canvas Cable()
    {
        const int tile = 2 * CableTwist;
        var run = new Canvas(2, 5 * tile, 0, 5 * tile);
        Scenery.Draw(run, new Model().Add(
            Place.Origin,
            Box.Of(0, 0, -1, 1, 5 * tile, 1, (_, _, v, _, _) =>
                new(Palette.SteelRamp, v % CableTwist < CableTwist / 2 ? Ramp.MidTone : Ramp.DarkTone))));
        var cable = new Canvas(2, tile);
        cable.Draw(run, 0, 3 * tile);
        return cable;
    }

    /// <summary>The post of a target dummy: a plank for a foot, the post standing on it, set back.</summary>
    private static Canvas DummyPost()
    {
        var post = new Canvas(32, 32, 12, 28);
        Scenery.Draw(post, new Model().Add(
            Place.Origin,
            Scenery.Block(-6, -2, 12, 2, Grain(WoodSeed), depth: 6),
            Scenery.Block(-2, -20, 4, 18, Grain(WoodSeed + 1, upright: true), recess: 1, depth: 4)));
        post.Outline(Palette.Ink);
        return post.Cropped();
    }

    /// <summary>The board of a target dummy, on top of its post: rings of cream and red round a red bull's-eye.</summary>
    private static Canvas DummyBoard()
    {
        var board = new Canvas(32, 32, 12, 40);
        Scenery.Draw(board, new Model().Add(Place.Origin, Scenery.Block(-8, -34, 16, 18, Rings, depth: 2)));
        board.Outline(Palette.Ink);
        return board.Cropped();
    }

    private static Texel Rings(Face face, int u, int v, int width, int height)
    {
        var ring = Math.Min(Math.Min(u, width - 1 - u), Math.Min(v, height - 1 - v)) / 2;
        return face == Face.Near && ring % 2 == 1
            ? new(Palette.RedRamp, Ramp.MidTone)
            : new(Palette.CreamRamp, Ramp.MidTone);
    }

    /// <summary>
    /// The checkpoint flag at frame <paramref name="frame"/> of its wave: a red banner with a cream stripe on a steel
    /// pole, rippling to and from the viewer the more the further it flies from the pole.
    /// </summary>
    private static Canvas Flag(int frame)
    {
        var flag = new Canvas(40, 64, 12, 56);
        var banner = Enumerable.Range(0, BannerLength).Select(column =>
        {
            var reach = column / (double)(BannerLength - 1);
            var (sin, _) = Turn.SinCos((column * 34) - (frame * 120));
            var dz = (int)Math.Round(sin * 1.4 * reach);
            return Box.Of(1 + column, 30, dz, 1, BannerHeight, 1, Cloth);
        });
        Scenery.Draw(flag, new Model()
            .Add(
                Place.Origin,
                Box.Of(-1, 0, -1, 3, 2, 3, Paints.Mottled(Palette.StoneRamp, StoneSeed)),
                Box.Of(0, 2, 0, 1, 38, 1, Paints.Solid(Palette.SteelRamp)),
                Box.Of(-1, 40, -1, 3, 2, 3, Paints.Solid(Palette.FireRamp, Ramp.LightTone)))
            .Add(Place.Origin, banner));
        flag.Outline(Palette.Ink);
        return flag;
    }

    private static Texel Cloth(Face face, int u, int v, int width, int height) =>
        face == Face.Near && v == height / 2
            ? new(Palette.CreamRamp, Ramp.MidTone)
            : new(Palette.RedRamp, Ramp.MidTone);
}
