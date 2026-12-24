using BlockOps.AssetGen.Audio;

namespace BlockOps.AssetGen.Imaging;

/// <summary>
/// A point or a direction in a block model, in blocks: x forward, the way the model faces; y up; z toward the viewer,
/// so that the side of the model in view is at its largest z.
/// </summary>
internal readonly record struct Vector(double X, double Y, double Z)
{
    public static Vector operator +(Vector a, Vector b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public static Vector operator -(Vector a, Vector b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public static Vector operator -(Vector a) => new(-a.X, -a.Y, -a.Z);

    public static Vector operator *(Vector a, double factor) => new(a.X * factor, a.Y * factor, a.Z * factor);

    public double Dot(Vector other) => (X * other.X) + (Y * other.Y) + (Z * other.Z);

    /// <summary>This direction, one block long.</summary>
    public Vector Unit() => this * (1 / Math.Sqrt(Dot(this)));
}

/// <summary>A turn about a joint: where it takes each of the three axes, one block long.</summary>
internal readonly record struct Turn(Vector X, Vector Y, Vector Z)
{
    public static readonly Turn None = new(new(1, 0, 0), new(0, 1, 0), new(0, 0, 1));

    /// <summary>
    /// A turn in the plane of the screen, <paramref name="degrees"/> anticlockwise as the model faces right: a limb
    /// hanging down swings forward, one pointing forward swings up.
    /// </summary>
    public static Turn Swing(double degrees)
    {
        var (sin, cos) = SinCos(degrees);
        return new(new(cos, sin, 0), new(-sin, cos, 0), new(0, 0, 1));
    }

    /// <summary>
    /// A turn about the upright axis, <paramref name="degrees"/> from facing right toward facing the viewer.
    /// </summary>
    public static Turn Spin(double degrees)
    {
        var (sin, cos) = SinCos(degrees);
        return new(new(cos, 0, sin), new(0, 1, 0), new(-sin, 0, cos));
    }

    /// <summary>
    /// A turn about the forward axis, <paramref name="degrees"/> from upright toward leaning to the viewer: the top of
    /// the model comes closer.
    /// </summary>
    public static Turn Roll(double degrees)
    {
        var (sin, cos) = SinCos(degrees);
        return new(new(1, 0, 0), new(0, cos, sin), new(0, -sin, cos));
    }

    /// <summary><paramref name="first"/>, then this turn.</summary>
    public static Turn operator *(Turn then, Turn first) => new(then.Apply(first.X), then.Apply(first.Y), then.Apply(first.Z));

    public Vector Apply(Vector v) => (X * v.X) + (Y * v.Y) + (Z * v.Z);

    /// <summary>The turn undone: the axes are square to each other and one block long.</summary>
    public Vector Undo(Vector v) => new(X.Dot(v), Y.Dot(v), Z.Dot(v));

    /// <summary>
    /// The sine and the cosine of an angle in degrees, the same on every machine, and exact on the quarter turns.
    /// </summary>
    public static (double Sin, double Cos) SinCos(double degrees)
    {
        var turns = degrees / 360;
        var quarters = turns * 4;
        if (quarters == Math.Floor(quarters))
        {
            return ((int)(((quarters % 4) + 4) % 4)) switch
            {
                0 => (0, 1),
                1 => (1, 0),
                2 => (0, -1),
                _ => (-1, 0),
            };
        }

        return (PortableMath.SinTurns(turns), PortableMath.SinTurns(turns + 0.25));
    }
}

/// <summary>
/// Where a part of a model is: its blocks turned by <see cref="Turn"/>, then moved by <see cref="Offset"/>, from the
/// part's own blocks to the model's.
/// </summary>
internal readonly record struct Place(Turn Turn, Vector Offset)
{
    public static readonly Place Origin = new(Turn.None, default);

    public static Place At(double x, double y, double z) => new(Turn.None, new(x, y, z));

    /// <summary>
    /// The place of a part hanging from this one at <paramref name="joint"/>, in this one's blocks, and turned there
    /// by <paramref name="turn"/>.
    /// </summary>
    public Place Then(Vector joint, Turn turn) => new(Turn * turn, Offset + Turn.Apply(joint));

    /// <inheritdoc cref="Then(Vector, Turn)"/>
    public Place Then(double x, double y, double z, Turn turn) => Then(new Vector(x, y, z), turn);

    /// <summary>The place of a part hanging from this one at (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>), unturned.</summary>
    public Place Then(double x, double y, double z) => Then(new Vector(x, y, z), Turn.None);

    /// <summary>The place <paramref name="inner"/>, given in this one's blocks, in the blocks this one is given in.</summary>
    public Place Then(Place inner) => new(Turn * inner.Turn, Apply(inner.Offset));

    /// <summary>A point of the part, in the model's blocks.</summary>
    public Vector Apply(Vector point) => Turn.Apply(point) + Offset;
}
