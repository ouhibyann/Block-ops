using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;

namespace BlockOps.AssetGen.Tests.Godot;

public class SpriteSheetTests
{
    [Test]
    public void Pack_FrameDrawnTwice_PacksItOnce()
    {
        var red = Square(Palette.Red);
        var turf = Square(Palette.Turf);

        var sheet = SpriteSheet.Pack(
        [
            Animation.Of("one", 1, true, red, turf, Square(Palette.Red)),
            Animation.Of("two", 1, false, turf),
        ]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sheet.Regions, Has.Count.EqualTo(2));
            Assert.That(sheet.FrameRegions[0], Is.EqualTo(new[] { 0, 1, 0 }));
            Assert.That(sheet.FrameRegions[1], Is.EqualTo(new[] { 1 }));
        }
    }

    [Test]
    public void Pack_TwoAnimations_PacksARowEachWithAClearPixelAroundEveryFrame()
    {
        // The origin of a frame doesn't move it in the sheet.
        var feet = new Canvas(2, 2, 1, 2);
        feet.Fill(-1, -2, 2, 2, Palette.Red);

        var sheet = SpriteSheet.Pack(
        [
            Animation.Of("one", 1, true, feet, Square(Palette.Turf)),
            Animation.Of("two", 1, true, Square(Palette.Ink)),
        ]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sheet.Regions, Is.EqualTo(new[]
            {
                new Region(1, 1, 2, 2),
                new Region(5, 1, 2, 2),
                new Region(1, 5, 2, 2),
            }));
            Assert.That(Rows(sheet.Image), Is.EqualTo(new[]
            {
                "........",
                ".rr..tt.",
                ".rr..tt.",
                "........",
                "........",
                ".ii.....",
                ".ii.....",
                "........",
            }));
        }
    }

    private static Canvas Square(Rgba colour)
    {
        var square = new Canvas(2, 2);
        square.Fill(0, 0, 2, 2, colour);
        return square;
    }

    private static IEnumerable<string> Rows(Canvas image) =>
        Enumerable.Range(0, image.Height).Select(row => string.Concat(Enumerable.Range(0, image.Width).Select(column =>
            image.PixelAt(column, row) switch
            {
                { IsClear: true } => '.',
                var pixel when pixel == Palette.Red => 'r',
                var pixel when pixel == Palette.Turf => 't',
                var pixel when pixel == Palette.Ink => 'i',
                _ => '?',
            })));
}
