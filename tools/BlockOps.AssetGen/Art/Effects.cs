using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The effects around the fighting: the bricks a broken body bursts into, and the mark over an enemy who spots the
/// player.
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

    public static void AddTo(AssetSet assets)
    {
        assets.AddImage(
            RiflemanDebrisPath,
            Debris(
                piece =>
                {
                    piece.Brick(-2, -1, 4, 3, Palette.RedRamp);
                    piece.Stud(-1, -2, Palette.RedRamp);
                },
                piece => piece.Brick(-2, -1, 4, 3, Palette.TanRamp),
                piece => piece.Slab(-1, -1, 3, 2, Palette.TanRamp),
                piece => piece.Brick(-1, -1, 3, 3, Palette.SkinRamp),
                piece => piece.Slab(-2, -1, 4, 2, Palette.GreyRamp)));
        assets.AddImage(
            DummyDebrisPath,
            Debris(
                piece => piece.Slab(-2, -1, 4, 2, Palette.BrownRamp),
                piece => piece.Brick(-1, -1, 3, 3, Palette.BrownRamp),
                piece => piece.Brick(-2, -1, 4, 3, Palette.CreamRamp),
                piece => piece.Slab(-1, -1, 3, 2, Palette.RedRamp),
                piece => piece.Slab(-1, -2, 2, 4, Palette.CreamRamp)));
        assets.AddImage(AlertPath, Alert());
    }

    /// <summary>A sheet of debris, a piece in each cell, centred on its middle.</summary>
    private static Canvas Debris(params Action<Canvas>[] pieces)
    {
        if (pieces.Length != DebrisFrames)
        {
            throw new ArgumentException($"A debris sheet holds {DebrisFrames} pieces.", nameof(pieces));
        }

        var sheet = new Canvas(DebrisCell * DebrisFrames, DebrisCell);
        for (var i = 0; i < pieces.Length; i++)
        {
            var piece = new Canvas(DebrisCell, DebrisCell, DebrisCell / 2, DebrisCell / 2);
            pieces[i](piece);
            piece.Outline(Palette.Ink);
            sheet.Draw(piece, (i * DebrisCell) + (DebrisCell / 2), DebrisCell / 2);
        }

        return sheet;
    }

    /// <summary>A yellow "!" on a dark plate, 4 pixels wide and 12 high, lit from the left.</summary>
    private static Canvas Alert()
    {
        var mark = new Canvas(4, 12);
        mark.Fill(0, 0, 4, 12, Palette.Ink);
        mark.Fill(1, 1, 2, 6, Palette.Orange);
        mark.Fill(1, 1, 1, 6, Palette.Yellow);
        mark.Fill(1, 9, 2, 2, Palette.Orange);
        mark[1, 9] = Palette.Yellow;
        return mark;
    }
}
