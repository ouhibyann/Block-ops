using BlockOps.AssetGen.Imaging;

namespace BlockOps.AssetGen.Godot;

/// <summary>One frame of an animation, and how long it shows, relative to the frames around it.</summary>
internal sealed record Frame(Canvas Image, double Duration = 1);

/// <summary>An animation of a SpriteFrames resource: its frames, its speed in frames a second, and whether it loops.</summary>
internal sealed record Animation(string Name, double Speed, bool Loop, IReadOnlyList<Frame> Frames)
{
    public static Animation Of(string name, double speed, bool loop, params IEnumerable<Canvas> frames) =>
        new(name, speed, loop, [.. frames.Select(frame => new Frame(frame))]);
}

/// <summary>Where a frame lies in its sheet, in pixels.</summary>
internal readonly record struct Region(int X, int Y, int Width, int Height);

/// <summary>
/// Images packed into one image, such as the frames of a set of animations or the glyphs of a font: a row for each row
/// of images given, the images side by side, a clear pixel around each one so that none bleeds into its neighbours. An
/// image given twice, in one row or two, is packed once.
/// </summary>
internal sealed class SpriteSheet
{
    private const int Padding = 1;

    private SpriteSheet(Canvas image, IReadOnlyList<Region> regions, IReadOnlyList<IReadOnlyList<int>> frameRegions)
    {
        Image = image;
        Regions = regions;
        FrameRegions = frameRegions;
    }

    public Canvas Image { get; }

    /// <summary>Where each packed image lies.</summary>
    public IReadOnlyList<Region> Regions { get; }

    /// <summary>For each row of images, in order, the index in <see cref="Regions"/> of each of its images.</summary>
    public IReadOnlyList<IReadOnlyList<int>> FrameRegions { get; }

    /// <summary>Packs the frames of <paramref name="animations"/>, a row for each animation.</summary>
    public static SpriteSheet Pack(IReadOnlyList<Animation> animations) =>
        Pack([.. animations.Select(animation => animation.Frames.Select(frame => frame.Image).ToList())]);

    public static SpriteSheet Pack(IReadOnlyList<IReadOnlyList<Canvas>> rows)
    {
        var packed = new List<Canvas>();
        var regions = new List<Region>();
        var frameRegions = new List<IReadOnlyList<int>>();
        int width = 0, top = 0;
        foreach (var row in rows)
        {
            var indices = new List<int>();
            int left = 0, rowHeight = 0;
            foreach (var frame in row)
            {
                var index = packed.FindIndex(image => image.SamePixels(frame));
                if (index < 0)
                {
                    index = packed.Count;
                    packed.Add(frame);
                    regions.Add(new Region(left + Padding, top + Padding, frame.Width, frame.Height));
                    left += frame.Width + (2 * Padding);
                    rowHeight = Math.Max(rowHeight, frame.Height + (2 * Padding));
                }

                indices.Add(index);
            }

            frameRegions.Add(indices);
            width = Math.Max(width, left);
            top += rowHeight;
        }

        var image = new Canvas(width, top);
        for (var i = 0; i < packed.Count; i++)
        {
            image.Draw(packed[i], regions[i].X + packed[i].OriginX, regions[i].Y + packed[i].OriginY);
        }

        return new SpriteSheet(image, regions, frameRegions);
    }
}
