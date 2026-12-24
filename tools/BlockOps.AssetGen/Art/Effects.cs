using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The effects around the fighting, built of blocks: the chunks a broken body bursts into, and the mark over an enemy
/// who spots the player.
/// </summary>
internal static class Effects
{
    /// <summary>Pieces of a Rifleman: his helmet, his uniform, his face, his rifle.</summary>
    public const string RiflemanDebrisPath = "art/effects/debris_rifleman.png";

    /// <summary>Pieces of a target dummy: its wooden post, its board and the rings on it.</summary>
    public const string DummyDebrisPath = "art/effects/debris_dummy.png";

    /// <summary>The "!" over an enemy who spots the player.</summary>
    public const string AlertPath = "art/effects/alert.png";

    /// <summary>
    /// Side of a cell of a debris sheet. Each cell holds one piece, outlined, with clear pixels around it: the sheet
    /// is cut into <see cref="DebrisFrames"/> cells side by side, and a particle shows one.
    /// </summary>
    public const int DebrisCell = 8;

    /// <summary>Pieces in a debris sheet.</summary>
    public const int DebrisFrames = 5;

    // Seeds of the mottled chunks, one for each material.
    private const int TanSeed = 41;
    private const int BrownSeed = 42;

    public static void AddTo(AssetSet assets)
    {
        var red = Paints.Solid(Palette.RedRamp);
        var tan = Paints.Mottled(Palette.TanRamp, TanSeed);
        var brown = Paints.Mottled(Palette.BrownRamp, BrownSeed);
        var cream = Paints.Solid(Palette.CreamRamp);
        assets.AddImage(
            RiflemanDebrisPath,
            Debris(
                [Scenery.Block(-2, 0, 4, 1, red, depth: 2), Scenery.Block(-2, -2, 3, 2, red, depth: 2)],
                [Scenery.Block(-2, -1, 4, 3, tan, depth: 2)],
                [Scenery.Block(-1, -1, 3, 2, tan, depth: 2)],
                [Scenery.Block(-1, -1, 3, 3, Goggles, depth: 2)],
                [
                    Scenery.Block(-3, 0, 3, 1, Paints.Solid(Palette.SteelRamp), depth: 1),
                    Scenery.Block(0, 0, 2, 2, brown, depth: 1),
                ]));
        assets.AddImage(
            DummyDebrisPath,
            Debris(
                [Scenery.Block(-2, -1, 4, 2, brown, depth: 2)],
                [Scenery.Block(-1, -1, 3, 3, brown, depth: 2)],
                [Scenery.Block(-2, -1, 4, 3, Ring, depth: 2)],
                [Scenery.Block(-1, -1, 3, 2, red, depth: 1)],
                [Scenery.Block(-1, -2, 2, 4, cream, depth: 2)]));
        assets.AddImage(AlertPath, Alert());
    }

    /// <summary>
    /// A sheet of debris: each of the <paramref name="pieces"/>, built of <see cref="Scenery.Block"/>s, outlined and
    /// centred in its cell.
    /// </summary>
    private static Canvas Debris(params Box[][] pieces)
    {
        if (pieces.Length != DebrisFrames)
        {
            throw new ArgumentException($"A debris sheet holds {DebrisFrames} pieces.", nameof(pieces));
        }

        var sheet = new Canvas(DebrisCell * DebrisFrames, DebrisCell);
        for (var i = 0; i < pieces.Length; i++)
        {
            var piece = new Canvas(DebrisCell * 2, DebrisCell * 2, DebrisCell, DebrisCell);
            Scenery.Draw(piece, new Model().Add(Place.Origin, pieces[i]));
            piece.Outline(Palette.Ink, corners: true);
            var cropped = piece.Cropped();
            if (cropped.Width > DebrisCell || cropped.Height > DebrisCell)
            {
                throw new InvalidOperationException($"Debris piece {i} is larger than its cell.");
            }

            sheet.Draw(
                cropped,
                (i * DebrisCell) + ((DebrisCell - cropped.Width) / 2) - cropped.Left,
                ((DebrisCell - cropped.Height) / 2) - cropped.Top);
        }

        return sheet;
    }

    /// <summary>A piece of a Rifleman's head: skin, the frame and the glass of his goggles across it.</summary>
    private static Texel Goggles(Face face, int u, int v, int width, int height) =>
        face is Face.Top or Face.Bottom || v != 1 ? new Texel(Palette.SkinRamp)
        : face == Face.Near && u > 0 ? new Texel(Palette.SteelRamp, Ramp.ShineTone)
        : new Texel(Palette.SteelRamp, Ramp.DeepTone);

    /// <summary>A piece of a dummy's board: cream, a red ring across it.</summary>
    private static Texel Ring(Face face, int u, int v, int width, int height) =>
        new(face is Face.Near or Face.Front && v == 1 ? Palette.RedRamp : Palette.CreamRamp);

    /// <summary>A "!" of glowing blocks, outlined, 5 pixels wide and 13 high: a yellow bar and dot, white-hot on top.</summary>
    private static Canvas Alert()
    {
        var mark = new Canvas(5, 13, 1, 2);
        var glow = Paints.Solid(Palette.FireRamp, Ramp.LightTone);
        Scenery.Draw(
            mark,
            new Model().Add(
                Place.Origin, Scenery.Block(0, 0, 2, 6, glow, depth: 1), Scenery.Block(0, 8, 2, 2, glow, depth: 1)),
            glows: true);
        mark.Outline(Palette.Ink, corners: true);
        return mark;
    }
}
