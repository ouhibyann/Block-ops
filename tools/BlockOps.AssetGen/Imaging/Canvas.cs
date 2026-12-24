namespace BlockOps.AssetGen.Imaging;

/// <summary>
/// An image being drawn. Drawing calls take coordinates from the canvas origin, as Godot places a sprite: the frames of
/// a character put their origin at its feet, so that every frame shares that point. Pixel (x, y) covers the square from
/// (x, y) to (x + 1, y + 1), and drawing outside the canvas is ignored.
/// </summary>
internal sealed class Canvas
{
    private readonly Rgba[] _pixels;

    /// <param name="width">Width in pixels.</param>
    /// <param name="height">Height in pixels.</param>
    /// <param name="originX">Column of the origin, from the left edge.</param>
    /// <param name="originY">Row of the origin, from the top edge.</param>
    public Canvas(int width, int height, int originX = 0, int originY = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        Width = width;
        Height = height;
        OriginX = originX;
        OriginY = originY;
        _pixels = new Rgba[width * height];
    }

    public int Width { get; }

    public int Height { get; }

    public int OriginX { get; }

    public int OriginY { get; }

    /// <summary>Leftmost x, from the origin.</summary>
    public int Left => -OriginX;

    /// <summary>Topmost y, from the origin.</summary>
    public int Top => -OriginY;

    /// <summary>The pixel at (<paramref name="x"/>, <paramref name="y"/>) from the origin: clear outside the canvas.</summary>
    public Rgba this[int x, int y]
    {
        get => Contains(x, y) ? _pixels[Index(x, y)] : Rgba.Clear;
        set
        {
            if (Contains(x, y))
            {
                _pixels[Index(x, y)] = value;
            }
        }
    }

    public bool Contains(int x, int y) =>
        x + OriginX >= 0 && x + OriginX < Width && y + OriginY >= 0 && y + OriginY < Height;

    /// <summary>The pixel in <paramref name="column"/> and <paramref name="row"/>, from the top-left corner.</summary>
    public Rgba PixelAt(int column, int row) => _pixels[(row * Width) + column];

    /// <summary>Fills a rectangle, its top-left corner at (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public void Fill(int x, int y, int width, int height, Rgba colour)
    {
        for (var row = y; row < y + height; row++)
        {
            for (var column = x; column < x + width; column++)
            {
                this[column, row] = colour;
            }
        }
    }

    /// <summary>
    /// Draws the pixels of <paramref name="other"/> that are not clear, its origin at (<paramref name="x"/>,
    /// <paramref name="y"/>) from this one's.
    /// </summary>
    public void Draw(Canvas other, int x = 0, int y = 0)
    {
        for (var row = other.Top; row < other.Top + other.Height; row++)
        {
            for (var column = other.Left; column < other.Left + other.Width; column++)
            {
                var pixel = other[column, row];
                if (!pixel.IsClear)
                {
                    this[column + x, row + y] = pixel;
                }
            }
        }
    }

    /// <summary>Replaces every pixel of colour <paramref name="from"/> with <paramref name="to"/>.</summary>
    public void Replace(Rgba from, Rgba to)
    {
        for (var i = 0; i < _pixels.Length; i++)
        {
            if (_pixels[i] == from)
            {
                _pixels[i] = to;
            }
        }
    }

    /// <summary>
    /// Draws a line of <paramref name="colour"/> around the shapes: on each clear pixel next to one drawn, above, below or
    /// to a side, or at a corner too if <paramref name="corners"/> says so, unless <paramref name="skip"/> says to leave
    /// it clear.
    /// </summary>
    public void Outline(Rgba colour, Func<int, int, bool>? skip = null, bool corners = false)
    {
        var edge = new List<(int X, int Y)>();
        for (var row = Top; row < Top + Height; row++)
        {
            for (var column = Left; column < Left + Width; column++)
            {
                if (this[column, row].IsClear
                    && (!this[column - 1, row].IsClear || !this[column + 1, row].IsClear
                        || !this[column, row - 1].IsClear || !this[column, row + 1].IsClear
                        || (corners
                            && (!this[column - 1, row - 1].IsClear || !this[column + 1, row - 1].IsClear
                                || !this[column - 1, row + 1].IsClear || !this[column + 1, row + 1].IsClear)))
                    && !(skip?.Invoke(column, row) ?? false))
                {
                    edge.Add((column, row));
                }
            }
        }

        foreach (var (x, y) in edge)
        {
            this[x, y] = colour;
        }
    }

    /// <summary>A copy, mirrored left to right around the origin.</summary>
    public Canvas MirroredX()
    {
        // Pixel x covers x to x + 1, which the mirror sends to -x - 1 to -x.
        var mirrored = new Canvas(Width, Height, Width - OriginX, OriginY);
        for (var row = Top; row < Top + Height; row++)
        {
            for (var column = Left; column < Left + Width; column++)
            {
                mirrored[-column - 1, row] = this[column, row];
            }
        }

        return mirrored;
    }

    /// <summary>Whether both canvases have the same size and pixels, wherever their origins are.</summary>
    public bool SamePixels(Canvas other) =>
        Width == other.Width && Height == other.Height && _pixels.AsSpan().SequenceEqual(other._pixels);

    /// <summary>A copy cut down to the smallest rectangle that holds every pixel drawn, its origin where it was.</summary>
    public Canvas Cropped()
    {
        int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
        for (var row = Top; row < Top + Height; row++)
        {
            for (var column = Left; column < Left + Width; column++)
            {
                if (!this[column, row].IsClear)
                {
                    left = Math.Min(left, column);
                    top = Math.Min(top, row);
                    right = Math.Max(right, column);
                    bottom = Math.Max(bottom, row);
                }
            }
        }

        if (right < left)
        {
            throw new InvalidOperationException("Nothing is drawn on the canvas.");
        }

        var cropped = new Canvas(right - left + 1, bottom - top + 1, -left, -top);
        cropped.Draw(this);
        return cropped;
    }

    /// <summary>A copy, each pixel <paramref name="factor"/> pixels wide and high.</summary>
    public Canvas Enlarged(int factor)
    {
        var enlarged = new Canvas(Width * factor, Height * factor);
        for (var row = 0; row < enlarged.Height; row++)
        {
            for (var column = 0; column < enlarged.Width; column++)
            {
                enlarged[column, row] = PixelAt(column / factor, row / factor);
            }
        }

        return enlarged;
    }

    /// <summary>Every pixel, row by row from the top-left corner.</summary>
    public ReadOnlySpan<Rgba> Pixels => _pixels;

    private int Index(int x, int y) => ((y + OriginY) * Width) + x + OriginX;
}
