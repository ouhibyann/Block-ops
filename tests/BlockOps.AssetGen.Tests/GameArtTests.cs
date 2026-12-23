using BlockOps.AssetGen.Art;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Tests;

public class GameArtTests
{
    [Test]
    public void ArtFolder_ComparedWithTheGenerator_IsUpToDate()
    {
        var gameFolder = Repository.GameFolder(TestContext.CurrentContext.TestDirectory);

        var drifts = ArtFolder.Compare(GameArt.Build(), gameFolder);

        Assert.That(
            drifts.Select(drift => $"{drift.Kind}: {drift.Path}"),
            Is.Empty,
            "Run dotnet run --project tools/BlockOps.AssetGen, then import the art into Godot.");
    }

    [Test]
    public void Build_EveryImage_UsesOnlyThePalette()
    {
        var images = GameArt.Build().Files.OfType<GeneratedImage>();

        var strays = images.SelectMany(image => image.Image.Pixels.ToArray()
            .Where(pixel => !pixel.IsClear && !Palette.All.Contains(pixel))
            .Distinct()
            .Select(pixel => $"{image.Path}: {pixel}"));

        Assert.That(strays, Is.Empty);
    }
}
