using BlockOps.AssetGen.Imaging;

namespace BlockOps.AssetGen.Tests.Imaging;

public class CanvasTests
{
    [Test]
    public void Outline_WithCorners_SurroundsAPixelOnAllEightSides()
    {
        var canvas = new Canvas(3, 3, 1, 1);
        canvas[0, 0] = Palette.White;

        canvas.Outline(Palette.Ink, corners: true);

        Assert.That(canvas.Pixels.ToArray().Count(pixel => pixel == Palette.Ink), Is.EqualTo(8));
    }

    [Test]
    public void Cropped_PixelsAwayFromTheOrigin_KeepsTheirPlaceFromTheOrigin()
    {
        var canvas = new Canvas(6, 6, 3, 5);
        canvas[-1, -4] = Palette.Red;
        canvas[1, -3] = Palette.Turf;

        var cropped = canvas.Cropped();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((cropped.Left, cropped.Top, cropped.Width, cropped.Height), Is.EqualTo((-1, -4, 3, 2)));
            Assert.That(cropped[-1, -4], Is.EqualTo(Palette.Red));
            Assert.That(cropped[1, -3], Is.EqualTo(Palette.Turf));
        }
    }
}
