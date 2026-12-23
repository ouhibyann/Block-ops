namespace BlockOps.AssetGen.Imaging;

/// <summary>The shapes the art is built from: bricks, studs and the plates under them.</summary>
internal static class Shapes
{
    /// <summary>
    /// Draws a brick: a block of the ramp's middle shade, lit along its top and left edges and shaded along its bottom
    /// and right ones. A brick one pixel thick shows no edge across that thickness.
    /// </summary>
    public static void Brick(this Canvas canvas, int x, int y, int width, int height, Ramp ramp)
    {
        canvas.Fill(x, y, width, height, ramp.Mid);
        if (height >= 2)
        {
            canvas.Fill(x, y, width, 1, ramp.Light);
            canvas.Fill(x, y + height - 1, width, 1, ramp.Dark);
        }

        if (width >= 3 && height >= 3)
        {
            canvas.Fill(x, y + 1, 1, height - 2, ramp.Light);
            canvas.Fill(x + width - 1, y + 1, 1, height - 2, ramp.Dark);
            canvas[x + width - 1, y] = ramp.Mid;
            canvas[x, y + height - 1] = ramp.Mid;
        }
    }

    /// <summary>
    /// Draws a slab: a block of the ramp's middle shade, lit along its top edge and shaded along its bottom one, for
    /// the parts too small for the edges of a brick.
    /// </summary>
    public static void Slab(this Canvas canvas, int x, int y, int width, int height, Ramp ramp)
    {
        canvas.Fill(x, y, width, height, ramp.Mid);
        if (height >= 2)
        {
            canvas.Fill(x, y, width, 1, ramp.Light);
        }

        if (height >= 3)
        {
            canvas.Fill(x, y + height - 1, width, 1, ramp.Dark);
        }
    }

    /// <summary>
    /// Draws a stud seen from the side, standing on the surface under row <paramref name="y"/>: a bump
    /// <paramref name="width"/> wide and one pixel high, its shine on the left.
    /// </summary>
    public static void Stud(this Canvas canvas, int x, int y, Ramp ramp, int width = 2)
    {
        canvas.Fill(x, y, width, 1, ramp.Light);
        canvas[x, y] = ramp.Shine;
    }

    /// <summary>Studs every <paramref name="spacing"/> pixels along a surface, the first one at <paramref name="x"/>.</summary>
    public static void StudRow(this Canvas canvas, int x, int y, int length, Ramp ramp, int spacing, int width = 2)
    {
        for (var at = x; at + width <= x + length; at += spacing)
        {
            canvas.Stud(at, y, ramp, width);
        }
    }

    /// <summary>
    /// Draws a straight line of <paramref name="colour"/>, <paramref name="thickness"/> pixels across, from (x0, y0) to
    /// (x1, y1), stepping along its longer axis.
    /// </summary>
    public static void Line(this Canvas canvas, int x0, int y0, int x1, int y1, Rgba colour, int thickness = 1)
    {
        var steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        var steep = Math.Abs(y1 - y0) > Math.Abs(x1 - x0);
        for (var i = 0; i <= steps; i++)
        {
            var x = x0 + (int)Math.Round((x1 - x0) * (steps == 0 ? 0 : (double)i / steps), MidpointRounding.AwayFromZero);
            var y = y0 + (int)Math.Round((y1 - y0) * (steps == 0 ? 0 : (double)i / steps), MidpointRounding.AwayFromZero);
            if (steep)
            {
                canvas.Fill(x - (thickness / 2), y, thickness, 1, colour);
            }
            else
            {
                canvas.Fill(x, y - (thickness / 2), 1, thickness, colour);
            }
        }
    }

    /// <summary>
    /// Draws a limb, a bar <paramref name="width"/> pixels across from (x0, y0) to (x1, y1), shaded like a brick: lit
    /// on its top or left side, dark on the other.
    /// </summary>
    public static void Limb(this Canvas canvas, int x0, int y0, int x1, int y1, int width, Ramp ramp)
    {
        var steep = Math.Abs(y1 - y0) >= Math.Abs(x1 - x0);
        var steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        for (var i = 0; i <= steps; i++)
        {
            var t = steps == 0 ? 0 : (double)i / steps;
            var x = x0 + (int)Math.Round((x1 - x0) * t, MidpointRounding.AwayFromZero);
            var y = y0 + (int)Math.Round((y1 - y0) * t, MidpointRounding.AwayFromZero);
            if (steep)
            {
                var left = x - (width / 2);
                canvas.Fill(left, y, width, 1, ramp.Mid);
                canvas[left, y] = ramp.Light;
                canvas[left + width - 1, y] = ramp.Dark;
            }
            else
            {
                var top = y - (width / 2);
                canvas.Fill(x, top, 1, width, ramp.Mid);
                canvas[x, top] = ramp.Light;
                canvas[x, top + width - 1] = ramp.Dark;
            }
        }
    }

    /// <summary>Fills a disc of <paramref name="colour"/> centred on (cx, cy), the centre of a pixel.</summary>
    public static void Disc(this Canvas canvas, double cx, double cy, double radius, Rgba colour)
    {
        var reach = (int)Math.Ceiling(radius) + 1;
        for (var y = (int)Math.Floor(cy) - reach; y <= (int)Math.Floor(cy) + reach; y++)
        {
            for (var x = (int)Math.Floor(cx) - reach; x <= (int)Math.Floor(cx) + reach; x++)
            {
                var dx = x + 0.5 - cx;
                var dy = y + 0.5 - cy;
                if ((dx * dx) + (dy * dy) <= radius * radius)
                {
                    canvas[x, y] = colour;
                }
            }
        }
    }

    /// <summary>
    /// A copy of <paramref name="source"/> turned by <paramref name="degrees"/>, clockwise on screen, around the point
    /// (pivotX, pivotY), onto a canvas of the size and origin given. Each pixel takes the colour of the source pixel
    /// that lands on its centre, so the turn adds no colour.
    /// </summary>
    public static Canvas Turned(
        this Canvas source, double degrees, double pivotX, double pivotY, int width, int height, int originX, int originY)
    {
        var turned = new Canvas(width, height, originX, originY);
        var radians = degrees * Math.PI / 180;
        var (sin, cos) = Math.SinCos(radians);
        for (var y = turned.Top; y < turned.Top + height; y++)
        {
            for (var x = turned.Left; x < turned.Left + width; x++)
            {
                // Turn the centre of the pixel back onto the source.
                var dx = x + 0.5 - pivotX;
                var dy = y + 0.5 - pivotY;
                var sourceX = (dx * cos) + (dy * sin) + pivotX;
                var sourceY = (-dx * sin) + (dy * cos) + pivotY;
                turned[x, y] = source[(int)Math.Floor(sourceX), (int)Math.Floor(sourceY)];
            }
        }

        return turned;
    }

    /// <summary>A copy of <paramref name="source"/>, each pixel <paramref name="factor"/> pixels wide and high.</summary>
    public static Canvas Enlarged(this Canvas source, int factor)
    {
        var enlarged = new Canvas(source.Width * factor, source.Height * factor);
        for (var row = 0; row < enlarged.Height; row++)
        {
            for (var column = 0; column < enlarged.Width; column++)
            {
                enlarged[column, row] = source.PixelAt(column / factor, row / factor);
            }
        }

        return enlarged;
    }
}
