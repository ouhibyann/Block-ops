using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The Paratrooper's parachute, built of blocks: a dome of red and cream gores, its lines meeting at his shoulders. Its
/// origin is under his feet, like his. Once he has landed, it falls in a heap behind him.
/// </summary>
internal static class Parachute
{
    /// <summary>The SpriteFrames resource, without its extension.</summary>
    public const string Path = "art/enemies/parachute";

    private const int Width = 72;
    private const int Height = 80;

    /// <summary>Row of the origin, under his feet.</summary>
    private const int OriginY = 76;

    private const double CollapseSpeed = 12;

    private const int GoreWidth = 8;

    /// <summary>Height of each gore, from one edge of the dome to the other.</summary>
    private static readonly int[] Gores = [9, 15, 18, 18, 15, 9];

    /// <summary>How far each gore hangs below the middle of the dome.</summary>
    private static readonly int[] Sag = [4, 1, 0, 0, 1, 4];

    public static void AddTo(AssetSet assets) => assets.AddSpriteFrames(
        Path,
        [
            Animation.Of("open", 1, false, Dome(48, 1, true)),
            Animation.Of(
                "collapse",
                CollapseSpeed,
                false,
                Dome(38, 0.9, true),
                Dome(24, 0.7, false),
                Dome(10, 0.5, false),
                Dome(2, 0.3, false)),
        ]);

    /// <summary>
    /// The dome, its edge <paramref name="lift"/> pixels off the ground, squashed to <paramref name="fullness"/> of its
    /// height, with its <paramref name="lines"/> or, once they are slack, without.
    /// </summary>
    private static Canvas Dome(int lift, double fullness, bool lines)
    {
        var frame = new Canvas(Width, Height, Width / 2, OriginY);
        if (lines)
        {
            for (var gore = 0; gore <= Gores.Length; gore += 2)
            {
                Line(frame, (gore - (Gores.Length / 2)) * GoreWidth, -lift, gore <= Gores.Length / 2 ? -1 : 3, -20);
            }
        }

        var model = new Model();
        for (var gore = 0; gore < Gores.Length; gore++)
        {
            var height = Math.Max(3, (int)Math.Round(Gores[gore] * fullness));
            var sag = Math.Min(lift, (int)Math.Round(Sag[gore] * fullness));
            model.Add(
                Place.Origin,
                Scenery.Block(
                    ((gore - (Gores.Length / 2)) * GoreWidth) - 2,
                    -lift + sag - height,
                    GoreWidth,
                    height,
                    Paints.Solid(gore % 2 == 0 ? Palette.RedRamp : Palette.CreamRamp),
                    depth: 4));
        }

        var dome = new Canvas(Width, Height, Width / 2, OriginY);
        Scenery.Draw(dome, model);
        dome.Outline(Palette.Ink);
        frame.Draw(dome);
        return frame;
    }

    /// <summary>A line of the parachute, a pixel wide, down to his shoulders.</summary>
    private static void Line(Canvas frame, int fromX, int fromY, int toX, int toY)
    {
        for (var y = fromY; y <= toY; y++)
        {
            frame[fromX + (int)Math.Round((double)(toX - fromX) * (y - fromY) / (toY - fromY)), y] = Palette.StoneDark;
        }
    }
}
