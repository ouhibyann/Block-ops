namespace BlockOps.AssetGen.Imaging;

/// <summary>A face of a box, named as the model sees it.</summary>
internal enum Face
{
    Top,
    Bottom,

    /// <summary>The face at the largest x, the way the model faces.</summary>
    Front,
    Back,

    /// <summary>The face at the largest z, toward the viewer.</summary>
    Near,
    Far,
}

/// <summary>What a texel of a face is painted: a shade of a ramp, before the light brightens or darkens it.</summary>
internal readonly record struct Texel(Ramp Ramp, int Tone = Ramp.MidTone)
{
    public static implicit operator Texel(Ramp ramp) => new(ramp);
}

/// <summary>
/// Paints texel (<paramref name="u"/>, <paramref name="v"/>) of a face <paramref name="width"/> by
/// <paramref name="height"/> texels: u across it, from its left edge as the face is seen from outside, the model
/// upright; v down it, from its top edge. On the top and the bottom, u runs forward and v from the far edge to the near
/// one.
/// </summary>
internal delegate Texel Paint(Face face, int u, int v, int width, int height);

/// <summary>
/// A box of a block model: its corner nearest the origin at <paramref name="Min"/>, <paramref name="Size"/> blocks
/// along each axis, a texel to each block of its faces.
/// </summary>
internal sealed record Box(Vector Min, Vector Size, Paint Paint)
{
    public Vector Max => Min + Size;

    public static Box Of(double x, double y, double z, double width, double height, double depth, Paint paint) =>
        new(new(x, y, z), new(width, height, depth), paint);
}

/// <summary>
/// A box of a model, where its part is. The boxes of a <paramref name="Part"/> join without an edge between them;
/// <paramref name="Shade"/> darkens or lightens the whole part, by tones.
/// </summary>
internal readonly record struct Placed(Box Box, Place Place, int Part, int Shade);

/// <summary>Boxes put together into a model, each part where its pose puts it.</summary>
internal sealed class Model
{
    private readonly List<Placed> _boxes = [];
    private int _parts;

    public IReadOnlyList<Placed> Boxes => _boxes;

    /// <summary>Adds a part made of <paramref name="boxes"/>, its blocks put at <paramref name="place"/>.</summary>
    public Model Add(Place place, params IEnumerable<Box> boxes) => Add(place, 0, boxes);

    /// <summary>
    /// Adds a part made of <paramref name="boxes"/>, its blocks put at <paramref name="place"/>, and
    /// <paramref name="shade"/> tones lighter: a part farther back is a tone darker.
    /// </summary>
    public Model Add(Place place, int shade, params IEnumerable<Box> boxes)
    {
        var part = _parts++;
        _boxes.AddRange(boxes.Select(box => new Placed(box, place, part, shade)));
        return this;
    }

    /// <summary>Adds every part of <paramref name="other"/>, its blocks put at <paramref name="place"/>.</summary>
    public Model Add(Place place, Model other)
    {
        var first = _parts;
        _boxes.AddRange(other._boxes.Select(placed =>
            placed with { Place = place.Then(placed.Place), Part = first + placed.Part }));
        _parts += other._parts;
        return this;
    }
}

/// <summary>Ways to paint the faces of boxes.</summary>
internal static class Paints
{
    /// <summary>Every texel in one shade of <paramref name="ramp"/>.</summary>
    public static Paint Solid(Ramp ramp, int tone = Ramp.MidTone) => (_, _, _, _, _) => new(ramp, tone);

    /// <summary>
    /// The shade of <paramref name="ramp"/>, mottled a shade lighter or darker here and there, the same way each time
    /// for the same <paramref name="seed"/>: about one texel in <paramref name="spread"/> each way.
    /// </summary>
    public static Paint Mottled(Ramp ramp, int seed, int spread = 5, int tone = Ramp.MidTone) =>
        (face, u, v, _, _) => new(ramp, tone + Speckle(seed + ((int)face * 7919), u, v, spread));

    /// <summary>The texel of <paramref name="paint"/>, except where <paramref name="over"/> paints one.</summary>
    public static Paint Over(this Paint paint, Func<Face, int, int, int, int, Texel?> over) =>
        (face, u, v, width, height) => over(face, u, v, width, height) ?? paint(face, u, v, width, height);

    /// <summary>The texel of <paramref name="paint"/>, but on <paramref name="faces"/>, that of <paramref name="other"/>.</summary>
    public static Paint On(this Paint paint, Paint other, params Face[] faces) =>
        (face, u, v, width, height) => (faces.Contains(face) ? other : paint)(face, u, v, width, height);

    /// <summary>
    /// The picture of <paramref name="rows"/> on <paramref name="faces"/>, a character to each texel from the top-left
    /// corner, which <paramref name="key"/> turns into texels; a space, or a texel beyond the rows, keeps the texel of
    /// <paramref name="paint"/>.
    /// </summary>
    public static Paint With(
        this Paint paint, IReadOnlyDictionary<char, Texel> key, string[] rows, params Face[] faces) =>
        paint.Over((face, u, v, _, _) =>
            faces.Contains(face) && v < rows.Length && u < rows[v].Length && rows[v][u] != ' '
                ? key[rows[v][u]]
                : (Texel?)null);

    /// <summary>
    /// -1, 0 or 1, scattered: about one in <paramref name="spread"/> of the texels is -1, as many are 1. The same
    /// arguments always give the same result.
    /// </summary>
    public static int Speckle(int seed, int u, int v, int spread)
    {
        var hash = Hash(seed, u, v);
        var pick = hash % (uint)(spread * 2);
        return pick == 0 ? -1 : pick == 1 ? 1 : 0;
    }

    /// <summary>A number scattered by its arguments, the same on every machine.</summary>
    public static uint Hash(int seed, int u, int v)
    {
        unchecked
        {
            var hash = (uint)seed * 2654435761u;
            hash ^= (uint)u * 2246822519u;
            hash = (hash << 13) | (hash >> 19);
            hash ^= (uint)v * 3266489917u;
            hash *= 668265263u;
            hash ^= hash >> 15;
            hash *= 2246822519u;
            return hash ^ (hash >> 13);
        }
    }
}
