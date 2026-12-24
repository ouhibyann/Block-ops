namespace BlockOps.AssetGen.Imaging;

/// <summary>A colour, 8 bits a channel, with straight alpha as PNG stores it.</summary>
internal readonly record struct Rgba(byte R, byte G, byte B, byte A = 255)
{
    /// <summary>Fully transparent: the colour of the pixels that nothing was drawn on.</summary>
    public static readonly Rgba Clear = new(0, 0, 0, 0);

    public bool IsClear => A == 0;

    public override string ToString() => $"#{R:x2}{G:x2}{B:x2}{A:x2}";
}
