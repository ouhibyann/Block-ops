using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The pieces the training ground is built from. Every top surface carries a row of studs on a grid of
/// <see cref="StudPitch"/> pixels, the helmets' grid. The tiles repeat: the ground and the planks along x, the cables
/// along y. The free-standing props are outlined, the tiles are not.
/// </summary>
internal static class Props
{
    /// <summary>The ground, 32 pixels deep: turf on top of courses of stone bricks. It repeats along x.</summary>
    public const string GroundPath = "art/props/ground.png";

    /// <summary>A wooden crate, 32 pixels square.</summary>
    public const string CratePath = "art/props/crate.png";

    /// <summary>A plank platform, 8 pixels thick. It repeats along x.</summary>
    public const string PlankPath = "art/props/plank.png";

    /// <summary>A stone slab hanging low, 64 by 16 pixels.</summary>
    public const string SlabPath = "art/props/slab.png";

    /// <summary>A steel cable, 2 pixels wide. It repeats along y.</summary>
    public const string CablePath = "art/props/cable.png";

    /// <summary>The post of a target dummy, its origin at the foot of the post.</summary>
    public const string DummyPostPath = "art/props/dummy_post.png";

    /// <summary>The board of a target dummy, its origin at the foot of the post.</summary>
    public const string DummyBoardPath = "art/props/dummy_board.png";

    /// <summary>The checkpoint flag's SpriteFrames resource, without its extension, its origin at the foot of the pole.</summary>
    public const string FlagPath = "art/props/flag";

    /// <summary>Pixels between the studs of a surface.</summary>
    public const int StudPitch = 4;

    private const int Tile = 16;
    private const int CourseHeight = 4;
    private const int BrickLength = 8;
    private const double WaveSpeed = 6;

    /// <summary>The stone deep in the ground, out of the light.</summary>
    private static readonly Ramp DeepStone = new(Palette.Ink, Palette.StoneDark, Palette.Stone, Palette.StoneLight);

    public static void AddTo(AssetSet assets)
    {
        var ground = Ground();
        assets.AddImage(GroundPath, ground);
        assets.AddImage(CratePath, Crate());
        var plank = Plank();
        assets.AddImage(PlankPath, plank);
        assets.AddImage(SlabPath, Slab());
        assets.AddImage(CablePath, Cable());
        assets.AddImage(DummyPostPath, DummyPost());
        assets.AddImage(DummyBoardPath, DummyBoard());
        assets.AddSpriteFrames(
            FlagPath, [Animation.Of("wave", WaveSpeed, true, Enumerable.Range(0, 3).Select(Flag))]);
        assets.AddPreview("props-tiled", Repeated(ground, 6), Repeated(plank, 6));
    }

    /// <summary>Studs along the top row of a surface, on the grid, from column <paramref name="x"/>.</summary>
    private static void Studs(Canvas canvas, int x, int y, int length, Ramp ramp) =>
        canvas.StudRow(x + 1, y, length - 1, ramp, StudPitch);

    private static Canvas Ground()
    {
        const int turfDepth = 4;
        var ground = new Canvas(Tile, 32);
        Studs(ground, 0, 0, Tile, Palette.TurfRamp);
        ground.Fill(0, 1, Tile, 1, Palette.TurfLight);
        ground.Fill(0, 2, Tile, 1, Palette.Turf);
        ground.Fill(0, 3, Tile, 1, Palette.TurfDark);
        for (var course = 0; turfDepth + (course * CourseHeight) < ground.Height; course++)
        {
            var y = turfDepth + (course * CourseHeight);
            var offset = course % 2 * (BrickLength / 2);
            var ramp = course < 3 ? Palette.StoneRamp : DeepStone;
            for (var x = offset - BrickLength; x < Tile; x += BrickLength)
            {
                ground.Brick(x, y, BrickLength, CourseHeight, ramp);
            }
        }

        return ground;
    }

    private static Canvas Crate()
    {
        var crate = new Canvas(32, 32);
        Studs(crate, 0, 0, 32, Palette.BrownRamp);
        crate.Brick(0, 1, 32, 31, Palette.BrownRamp);
        crate.Fill(4, 5, 24, 23, Palette.Brown);
        crate.Fill(4, 5, 24, 1, Palette.BrownDark);
        crate.Fill(4, 5, 1, 23, Palette.BrownDark);
        crate.Fill(5, 27, 23, 1, Palette.BrownLight);
        crate.Fill(27, 6, 1, 22, Palette.BrownLight);
        foreach (var seam in new[] { 10, 16, 22 })
        {
            crate.Fill(seam, 6, 1, 21, Palette.BrownDark);
        }

        crate.Limb(6, 25, 25, 7, 3, Palette.BrownRamp);
        foreach (var (x, y) in new[] { (2, 3), (29, 3), (2, 29), (29, 29) })
        {
            crate[x, y] = Palette.GreyLight;
        }

        return crate;
    }

    private static Canvas Plank()
    {
        var plank = new Canvas(Tile, 8);
        Studs(plank, 0, 0, Tile, Palette.BrownRamp);
        plank.Brick(0, 1, Tile, 7, Palette.BrownRamp);
        return plank;
    }

    private static Canvas Slab()
    {
        var slab = new Canvas(64, 16);
        Studs(slab, 0, 0, 64, Palette.GreyRamp);
        for (var x = 0; x < 64; x += Tile)
        {
            slab.Brick(x, 1, Tile, 12, Palette.GreyRamp);
        }

        slab.Fill(0, 13, 64, 3, Palette.GreyDark);
        slab.Fill(0, 15, 64, 1, Palette.Ink);
        return slab;
    }

    /// <summary>A twisted cable: its strands catch the light in turn.</summary>
    private static Canvas Cable()
    {
        var cable = new Canvas(2, 8);
        for (var y = 0; y < 8; y++)
        {
            var lit = y % 4 < 2;
            cable[0, y] = lit ? Palette.GreyLight : Palette.Grey;
            cable[1, y] = lit ? Palette.Grey : Palette.GreyDark;
        }

        return cable;
    }

    private static Canvas DummyPost()
    {
        var post = new Canvas(14, 18, 7, 18);
        post.Brick(-2, -16, 4, 14, Palette.BrownRamp);
        post.Brick(-6, -3, 12, 3, Palette.BrownRamp);
        post.Stud(-5, -4, Palette.BrownRamp);
        post.Stud(3, -4, Palette.BrownRamp);
        post.Outline(Palette.Ink);
        return post;
    }

    private static Canvas DummyBoard()
    {
        var board = new Canvas(18, 21, 9, 36);
        Studs(board, -8, -35, 16, Palette.CreamRamp);
        board.Brick(-8, -34, 16, 18, Palette.CreamRamp);
        board.Brick(-6, -32, 12, 14, Palette.RedRamp);
        board.Brick(-4, -30, 8, 10, Palette.CreamRamp);
        board.Brick(-2, -27, 4, 4, Palette.RedRamp);
        board.Outline(Palette.Ink);
        return board;
    }

    /// <summary>
    /// The checkpoint flag at frame <paramref name="frame"/> of its wave: a red banner with a cream stripe, rippling
    /// more the further it flies from the pole.
    /// </summary>
    private static Canvas Flag(int frame)
    {
        var flag = new Canvas(19, 44, 3, 44);
        flag.Fill(-1, -40, 1, 40, Palette.GreyLight);
        flag.Fill(0, -40, 1, 40, Palette.Grey);
        flag.Fill(-1, -42, 2, 2, Palette.Yellow);
        flag[0, -41] = Palette.Orange;
        for (var column = 0; column < 13; column++)
        {
            var reach = column / 12.0;
            var dy = (int)Math.Round(Math.Sin((column * 0.6) - (frame * 2.1)) * 1.5 * reach);
            var x = column + 1;
            var top = -39 + dy;
            flag.Fill(x, top, 1, 9, Palette.Red);
            flag[x, top] = Palette.RedLight;
            flag[x, top + 4] = Palette.Cream;
            flag[x, top + 8] = Palette.RedDark;
        }

        flag.Outline(Palette.Ink);
        return flag;
    }

    /// <summary>A tile repeated <paramref name="count"/> times along x, to check that it joins up.</summary>
    private static Canvas Repeated(Canvas tile, int count)
    {
        var row = new Canvas(tile.Width * count, tile.Height);
        for (var i = 0; i < count; i++)
        {
            row.Draw(tile, i * tile.Width, 0);
        }

        return row;
    }
}
