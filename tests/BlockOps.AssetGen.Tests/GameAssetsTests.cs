using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Tests;

public class GameAssetsTests
{
    [Test]
    public void AssetFolders_ComparedWithTheGenerator_AreUpToDate()
    {
        var gameFolder = Repository.GameFolder(TestContext.CurrentContext.TestDirectory);

        var drifts = AssetFolders.Compare(GameAssets.Build(), gameFolder);

        Assert.That(
            drifts.Select(drift => $"{drift.Kind}: {drift.Path}"),
            Is.Empty,
            "Run dotnet run --project tools/BlockOps.AssetGen, then import the new files into Godot.");
    }

    [Test]
    public void Build_EverySound_NeverClips()
    {
        var clipping = GameAssets.Build().Files.OfType<GeneratedSound>()
            .Where(sound => sound.Samples.Any(sample => sample is short.MaxValue or short.MinValue))
            .Select(sound => sound.Path);

        Assert.That(clipping, Is.Empty);
    }

    [Test]
    public void Build_EveryImage_UsesOnlyThePalette()
    {
        var images = GameAssets.Build().Files.OfType<GeneratedImage>();

        var strays = images.SelectMany(image => image.Image.Pixels.ToArray()
            .Where(pixel => !pixel.IsClear && !Palette.All.Contains(pixel))
            .Distinct()
            .Select(pixel => $"{image.Path}: {pixel}"));

        Assert.That(strays, Is.Empty);
    }
}
