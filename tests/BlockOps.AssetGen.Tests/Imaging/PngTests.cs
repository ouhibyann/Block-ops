using BlockOps.AssetGen.Imaging;

namespace BlockOps.AssetGen.Tests.Imaging;

public class PngTests
{
    [Test]
    public void Decode_EncodedCanvas_ReturnsTheSamePixels()
    {
        var canvas = new Canvas(3, 2, 1, 2);
        canvas[-1, -2] = Palette.Ink;
        canvas[0, -2] = new Rgba(10, 20, 30, 128);
        canvas[1, -1] = Palette.White;

        var decoded = Png.Decode(Png.Encode(canvas));

        Assert.That(decoded.SamePixels(canvas), Is.True);
    }

    [Test]
    public void Decode_NotAPng_ThrowsInvalidData()
    {
        Assert.That(() => Png.Decode([1, 2, 3]), Throws.TypeOf<InvalidDataException>());
    }
}
