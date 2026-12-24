namespace BlockOps.AssetGen.Imaging;

/// <summary>
/// How the camera sees block models: how far a step of a block along each axis of a model moves its picture,
/// <see cref="Right"/> and <see cref="Down"/> the screen, in pixels.
/// </summary>
internal sealed record View(Vector Right, Vector Down)
{
    /// <summary>
    /// The model seen from its near side, each block farther away drawn <paramref name="slide"/> pixels to the right
    /// and <paramref name="rise"/> up: its top and its front show, as slanted as those are.
    /// </summary>
    public static View Oblique(double slide, double rise) => new(new(1, 0, -slide), new(0, -1, rise));

    /// <summary>
    /// The model seen from its near side, the camera turned <paramref name="yaw"/> degrees round toward its front and
    /// raised <paramref name="pitch"/> degrees above it.
    /// </summary>
    public static View Turned(double yaw, double pitch)
    {
        var (sinYaw, cosYaw) = Turn.SinCos(yaw);
        var (sinPitch, cosPitch) = Turn.SinCos(pitch);
        return new(new(cosYaw, 0, -sinYaw), new(sinPitch * sinYaw, -cosPitch, sinPitch * cosYaw));
    }

    /// <summary>The way toward the viewer: the points along it fall on one pixel.</summary>
    public Vector Toward => new(
        (Down.Y * Right.Z) - (Down.Z * Right.Y),
        (Down.Z * Right.X) - (Down.X * Right.Z),
        (Down.X * Right.Y) - (Down.Y * Right.X));
}

/// <summary>
/// Draws block models as pixel art. Each pixel shows the face of the box nearest the viewer through its centre, in the
/// shade its texel is painted, made lighter or darker by the light: a top in the light is a tone lighter than a side
/// that faces the viewer, a front turned from it a tone darker, the faces in a shadow a tone darker again. A part in
/// front of another casts a dark edge on it.
/// </summary>
internal static class Rendering
{
    /// <summary>The way to the light: above, behind and toward the viewer.</summary>
    public static readonly Vector Light = new Vector(-0.5, 1, 0.6).Unit();

    // Two ways square to the light and to each other: a point keeps its place along both on its way to the light.
    private static readonly Vector LightAcross = new Vector(Light.Y, -Light.X, 0).Unit();
    private static readonly Vector LightUp = new(
        (Light.Y * LightAcross.Z) - (Light.Z * LightAcross.Y),
        (Light.Z * LightAcross.X) - (Light.X * LightAcross.Z),
        (Light.X * LightAcross.Y) - (Light.Y * LightAcross.X));

    // How far a part must stand in front of the one next to it, in blocks, to cast an edge on it: a block will do.
    private const double EdgeDepth = 0.5;

    // Leeway for rounding, in blocks.
    private const double Epsilon = 1e-6;

    // Leeway for the reach of a box, in blocks: a ray this close outside it is tested against it all the same.
    private const double Leeway = 1e-3;

    /// <summary>
    /// Draws <paramref name="model"/> onto <paramref name="canvas"/>, the model's origin at (<paramref name="x"/>,
    /// <paramref name="y"/>) from the canvas's, as <paramref name="view"/> sees it, a pixel to a block. With
    /// <paramref name="edges"/>, a part casts an edge on the part behind it; with <paramref name="shadows"/>, the parts
    /// cast shadows on each other.
    /// </summary>
    public static void Draw(
        this Canvas canvas, Model model, View view, double x = 0, double y = 0, bool edges = true, bool shadows = true)
    {
        var boxes = model.Boxes;
        var toward = view.Toward;
        var rays = boxes.Select(placed => placed.Place.Turn.Undo(toward)).ToArray();
        var lights = boxes.Select(placed => placed.Place.Turn.Undo(Light)).ToArray();
        var right = view.Right;
        var down = view.Down;

        // What each box covers of the screen, and of the sky seen from the light: a ray elsewhere misses it.
        var spans = boxes.Select(placed => Span.Of(placed, right, down)).ToArray();
        var shades = shadows ? boxes.Select(placed => Span.Of(placed, LightAcross, LightUp)).ToArray() : [];

        var width = canvas.Width;
        var height = canvas.Height;
        var depths = new double[width * height];
        var parts = new int[width * height];
        var texels = new Texel?[width * height];

        // The point of the pixel's ray at depth 0: R·p = sx and D·p = sy, with z = 0.
        var determinant = (right.X * down.Y) - (right.Y * down.X);
        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                var screenX = column - canvas.OriginX + 0.5 - x;
                var screenY = row - canvas.OriginY + 0.5 - y;
                var start = new Vector(
                    ((screenX * down.Y) - (right.Y * screenY)) / determinant,
                    ((right.X * screenY) - (down.X * screenX)) / determinant,
                    0);

                var nearest = -1;
                var nearestDepth = double.NegativeInfinity;
                var nearestFace = Face.Near;
                for (var i = 0; i < boxes.Count; i++)
                {
                    if (!spans[i].Holds(screenX, screenY))
                    {
                        continue;
                    }

                    var placed = boxes[i];
                    var origin = placed.Place.Turn.Undo(start - placed.Place.Offset);
                    if (Exit(origin, rays[i], placed.Box, out var depth, out var face) && depth > nearestDepth)
                    {
                        nearest = i;
                        nearestDepth = depth;
                        nearestFace = face;
                    }
                }

                if (nearest < 0)
                {
                    continue;
                }

                var hit = boxes[nearest];
                var local = hit.Place.Turn.Undo(start - hit.Place.Offset) + (rays[nearest] * nearestDepth);
                var texel = Paint(hit.Box, nearestFace, local);
                var tone = texel.Tone + hit.Shade + Lit(nearestFace, lights[nearest]);
                if (shadows && Facing(nearestFace, lights[nearest]) > 0
                    && Shadowed(boxes, shades, nearest, hit.Place.Apply(local)))
                {
                    tone--;
                }

                var index = (row * width) + column;
                depths[index] = nearestDepth;
                parts[index] = hit.Part;
                texels[index] = texel with { Tone = tone };
            }
        }

        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                var index = (row * width) + column;
                if (texels[index] is not { } texel)
                {
                    continue;
                }

                var tone = texel.Tone;
                if (edges && Behind(index, column, row))
                {
                    tone -= 2;
                }

                canvas[column - canvas.OriginX, row - canvas.OriginY] = texel.Ramp[tone];
            }
        }

        // Whether a 4-neighbour of the pixel belongs to another part, standing in front of it.
        bool Behind(int index, int column, int row) =>
            (column > 0 && InFront(index - 1, index))
            || (column < width - 1 && InFront(index + 1, index))
            || (row > 0 && InFront(index - width, index))
            || (row < height - 1 && InFront(index + width, index));

        bool InFront(int neighbour, int index) =>
            texels[neighbour] is not null
            && parts[neighbour] != parts[index]
            && depths[neighbour] > depths[index] + EdgeDepth;
    }

    /// <summary>
    /// Where the ray from <paramref name="origin"/> along <paramref name="ray"/>, in the box's blocks, last leaves
    /// <paramref name="box"/>: the distance along the ray, and the face.
    /// </summary>
    private static bool Exit(Vector origin, Vector ray, Box box, out double distance, out Face face)
    {
        var enter = double.NegativeInfinity;
        distance = double.PositiveInfinity;
        face = Face.Near;
        var min = box.Min;
        var max = box.Max;
        return Slab(origin.X, ray.X, min.X, max.X, Face.Back, Face.Front, ref enter, ref distance, ref face)
            && Slab(origin.Y, ray.Y, min.Y, max.Y, Face.Bottom, Face.Top, ref enter, ref distance, ref face)
            && Slab(origin.Z, ray.Z, min.Z, max.Z, Face.Far, Face.Near, ref enter, ref distance, ref face)
            && enter < distance - Epsilon;
    }

    /// <summary>Narrows the stretch of a ray inside a box to the stretch between two of its opposite faces.</summary>
    private static bool Slab(
        double origin, double ray, double low, double high, Face lowFace, Face highFace,
        ref double enter, ref double exit, ref Face face)
    {
        if (Math.Abs(ray) < Epsilon)
        {
            return origin > low && origin < high;
        }

        var toLow = (low - origin) / ray;
        var toHigh = (high - origin) / ray;
        var (inside, outside, side) = ray > 0 ? (toLow, toHigh, highFace) : (toHigh, toLow, lowFace);
        enter = Math.Max(enter, inside);
        if (outside < exit)
        {
            exit = outside;
            face = side;
        }

        return true;
    }

    /// <summary>Whether a box other than <paramref name="lit"/> stands between <paramref name="point"/> and the light.</summary>
    private static bool Shadowed(IReadOnlyList<Placed> boxes, Span[] shades, int lit, Vector point)
    {
        var across = LightAcross.Dot(point);
        var up = LightUp.Dot(point);
        for (var i = 0; i < boxes.Count; i++)
        {
            var placed = boxes[i];
            if (i == lit || !shades[i].Holds(across, up))
            {
                continue;
            }

            var origin = placed.Place.Turn.Undo(point - placed.Place.Offset);
            if (Exit(origin, placed.Place.Turn.Undo(Light), placed.Box, out var distance, out _) && distance > Epsilon)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How much the face turns to the light, given in the box's blocks: 1 square on, -1 away.</summary>
    private static double Facing(Face face, Vector light) => face switch
    {
        Face.Top => light.Y,
        Face.Bottom => -light.Y,
        Face.Front => light.X,
        Face.Back => -light.X,
        Face.Near => light.Z,
        _ => -light.Z,
    };

    /// <summary>Tones the light adds to the face.</summary>
    private static int Lit(Face face, Vector light) => Facing(face, light) switch
    {
        >= 0.7 => 1,
        >= 0.15 => 0,
        >= -0.5 => -1,
        _ => -2,
    };

    /// <summary>The texel of <paramref name="box"/> at <paramref name="point"/> of its <paramref name="face"/>.</summary>
    private static Texel Paint(Box box, Face face, Vector point)
    {
        var from = point - box.Min;
        var size = box.Size;
        var (u, v, width, height) = face switch
        {
            Face.Near => (from.X, size.Y - from.Y, size.X, size.Y),
            Face.Far => (size.X - from.X, size.Y - from.Y, size.X, size.Y),
            Face.Front => (size.Z - from.Z, size.Y - from.Y, size.Z, size.Y),
            Face.Back => (from.Z, size.Y - from.Y, size.Z, size.Y),
            Face.Top => (from.X, from.Z, size.X, size.Z),
            _ => (from.X, size.Z - from.Z, size.X, size.Z),
        };

        var columns = Texels(width);
        var rows = Texels(height);
        return box.Paint(face, Math.Clamp(Floor(u), 0, columns - 1), Math.Clamp(Floor(v), 0, rows - 1), columns, rows);
    }

    private static int Texels(double length) => Math.Max(1, (int)Math.Ceiling(length - Epsilon));

    private static int Floor(double value) => (int)Math.Floor(value + Epsilon);

    /// <summary>
    /// The least and the greatest reach of a box along two ways, a little widened for rounding: a ray square to both
    /// meets the box only where its reach along each falls between them.
    /// </summary>
    private readonly record struct Span(double MinA, double MaxA, double MinB, double MaxB)
    {
        public static Span Of(Placed placed, Vector a, Vector b)
        {
            var (min, max) = (placed.Box.Min, placed.Box.Max);
            var span = new Span(double.PositiveInfinity, double.NegativeInfinity, double.PositiveInfinity, double.NegativeInfinity);
            for (var corner = 0; corner < 8; corner++)
            {
                var point = placed.Place.Apply(new Vector(
                    (corner & 1) == 0 ? min.X : max.X,
                    (corner & 2) == 0 ? min.Y : max.Y,
                    (corner & 4) == 0 ? min.Z : max.Z));
                var (alongA, alongB) = (a.Dot(point), b.Dot(point));
                span = new(
                    Math.Min(span.MinA, alongA), Math.Max(span.MaxA, alongA),
                    Math.Min(span.MinB, alongB), Math.Max(span.MaxB, alongB));
            }

            return new(span.MinA - Leeway, span.MaxA + Leeway, span.MinB - Leeway, span.MaxB + Leeway);
        }

        public bool Holds(double a, double b) => a >= MinA && a <= MaxA && b >= MinB && b <= MaxB;
    }
}
