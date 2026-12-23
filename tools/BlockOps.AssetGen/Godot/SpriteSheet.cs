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
/// The frames of a set of animations, packed into one image: a row for each animation, the frames side by side, a clear
/// pixel around each one so that none bleeds into its neighbours. A frame drawn twice, in one animation or two, is packed
/// once.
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

    /// <summary>Where each packed frame lies.</summary>
    public IReadOnlyList<Region> Regions { get; }

    /// <summary>For each animation, in order, the index in <see cref="Regions"/> of each of its frames.</summary>
    public IReadOnlyList<IReadOnlyList<int>> FrameRegions { get; }

    public static SpriteSheet Pack(IReadOnlyList<Animation> animations)
    {
        var packed = new List<Canvas>();
        var regions = new List<Region>();
        var frameRegions = new List<IReadOnlyList<int>>();
        int width = 0, top = 0;
        foreach (var animation in animations)
        {
            var indices = new List<int>();
            int left = 0, rowHeight = 0;
            foreach (var frame in animation.Frames)
            {
                var index = packed.FindIndex(image => image.SamePixels(frame.Image));
                if (index < 0)
                {
                    index = packed.Count;
                    packed.Add(frame.Image);
                    regions.Add(new Region(left + Padding, top + Padding, frame.Image.Width, frame.Image.Height));
                    left += frame.Image.Width + (2 * Padding);
                    rowHeight = Math.Max(rowHeight, frame.Image.Height + (2 * Padding));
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
