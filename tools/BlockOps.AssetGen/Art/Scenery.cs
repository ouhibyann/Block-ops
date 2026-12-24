using BlockOps.AssetGen.Imaging;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// How the scenery is built: of boxes seen as the soldiers are, through <see cref="Soldier.View"/>. A box stands in the
/// level by the rectangle of its near side, in the level's pixels, y down. That side is in line with the soldiers' near
/// foot, so the rectangle drawn is the one the soldiers collide with, and they walk along its top edge. The box reaches
/// <see cref="Depth"/> blocks back from it: its top shows above the rectangle, as a band as many pixels high, and its
/// right end on its right, as a strip as many pixels wide.
/// </summary>
internal static class Scenery
{
    /// <summary>How far back the scenery reaches from its near side, in blocks.</summary>
    public const int Depth = 8;

    // The depth of the near side: that of the soldiers' near foot.
    private const double NearZ = 2;

    /// <summary>
    /// A box whose near side covers the rectangle from (<paramref name="left"/>, <paramref name="top"/>),
    /// <paramref name="width"/> by <paramref name="height"/> pixels, <paramref name="depth"/> blocks deep. Set back
    /// <paramref name="recess"/> blocks, it shows that many pixels to the right and up.
    /// </summary>
    public static Box Block(
        double left, double top, double width, double height, Paint paint, double recess = 0, double depth = Depth) =>
        Box.Of(left + NearZ, -(top + height), NearZ - recess - depth, width, height, depth, paint);

    /// <summary>
    /// Draws <paramref name="model"/>, built of <see cref="Block"/>s, onto <paramref name="canvas"/>. A model that
    /// <paramref name="glows"/>, such as fire, still takes the light on its faces, but its parts cast neither edges nor
    /// shadows on each other.
    /// </summary>
    public static void Draw(Canvas canvas, Model model, bool glows = false) =>
        canvas.Draw(model, Soldier.View, Soldier.FrameX, Soldier.FrameY, edges: !glows, shadows: !glows);

    /// <summary>
    /// The nine-patch of a surface that repeats every <paramref name="tile"/> pixels along x, cut from
    /// <paramref name="run"/>, a piece of it whose near side starts at the left edge and is a whole number of tiles
    /// wide, two at least: its first <paramref name="margin"/> columns, the left end; the tile after them; then its last
    /// <paramref name="margin"/> columns, the right end. Godot draws it with patch margins of
    /// <paramref name="margin"/> on the left and the right, the tile repeated between: as wide as the near side of the
    /// piece it draws, a whole number of tiles, plus <paramref name="margin"/>.
    /// </summary>
    public static Canvas NinePatch(Canvas run, int tile, int margin)
    {
        var patch = new Canvas(margin + tile + margin, run.Height);
        Copy(run, 0, margin + tile, patch, 0);
        Copy(run, run.Width - margin, margin, patch, margin + tile);
        return patch;
    }

    /// <summary>
    /// <paramref name="patch"/>, cut by <see cref="NinePatch"/>, drawn <paramref name="width"/> pixels wide as Godot
    /// draws it, to look at how its pieces join up.
    /// </summary>
    public static Canvas Stretched(Canvas patch, int tile, int margin, int width)
    {
        var stretched = new Canvas(width, patch.Height);
        Copy(patch, 0, margin, stretched, 0);
        for (var x = margin; x < width - margin; x++)
        {
            Copy(patch, margin + ((x - margin) % tile), 1, stretched, x);
        }

        Copy(patch, margin + tile, margin, stretched, width - margin);
        return stretched;
    }

    /// <summary>
    /// The frames, cut down alike to the smallest rectangle that holds every pixel drawn on any of them, their origin
    /// where it was: the frames of an animation, which Godot draws at one offset.
    /// </summary>
    public static IReadOnlyList<Canvas> Trimmed(IReadOnlyList<Canvas> frames)
    {
        var crops = frames.Select(frame => frame.Cropped()).ToList();
        var left = crops.Min(crop => crop.Left);
        var top = crops.Min(crop => crop.Top);
        var right = crops.Max(crop => crop.Left + crop.Width);
        var bottom = crops.Max(crop => crop.Top + crop.Height);
        return [.. crops.Select(crop =>
        {
            var trimmed = new Canvas(right - left, bottom - top, -left, -top);
            trimmed.Draw(crop);
            return trimmed;
        })];
    }

    /// <summary>A number from 0 to <paramref name="count"/> - 1, scattered by the other arguments, the same on every machine.</summary>
    public static int Pick(int seed, int u, int v, int count) => (int)(Paints.Hash(seed, u, v) % (uint)count);

    // Copies width columns of the source, from its column left, to the target, from its column x: columns from the left edge.
    private static void Copy(Canvas source, int left, int width, Canvas target, int x)
    {
        for (var row = 0; row < source.Height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                target[target.Left + x + column, target.Top + row] = source.PixelAt(left + column, row);
            }
        }
    }
}
