using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Tests.Output;

public class ArtFolderTests
{
    private const string ImagePath = "art/thing.png";
    private const string TextPath = "art/README.md";

    private string _gameFolder = null!;

    [SetUp]
    public void CreateGameFolder()
    {
        _gameFolder = Path.Combine(Path.GetTempPath(), "BlockOps.AssetGen.Tests", Path.GetRandomFileName());
        Directory.CreateDirectory(Path.Combine(_gameFolder, ArtFolder.Folder));
    }

    [TearDown]
    public void DeleteGameFolder() => Directory.Delete(_gameFolder, recursive: true);

    [Test]
    public void Compare_EmptyFolder_FindsEveryFileMissing()
    {
        var drifts = ArtFolder.Compare(Assets(Palette.Red), _gameFolder);

        Assert.That(drifts, Is.EqualTo(new[]
        {
            new Drift(TextPath, DriftKind.Missing),
            new Drift(ImagePath, DriftKind.Missing),
        }));
    }

    [Test]
    public void Apply_EveryDrift_LeavesTheFolderUpToDate()
    {
        WriteFile("art/old.png", [1, 2, 3]);
        var assets = Assets(Palette.Red);

        ArtFolder.Apply(assets, _gameFolder, ArtFolder.Compare(assets, _gameFolder));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ArtFolder.Compare(assets, _gameFolder), Is.Empty);
            Assert.That(File.Exists(FullPath("art/old.png")), Is.False);
        }
    }

    [Test]
    public void Compare_ImageWithOtherPixels_FindsItChanged()
    {
        var assets = Assets(Palette.Red);
        ArtFolder.Apply(assets, _gameFolder, ArtFolder.Compare(assets, _gameFolder));

        var drifts = ArtFolder.Compare(Assets(Palette.Turf), _gameFolder);

        Assert.That(drifts, Is.EqualTo(new[] { new Drift(ImagePath, DriftKind.Changed) }));
    }

    [Test]
    public void Compare_ImageThatIsNotAPng_FindsItChanged()
    {
        var assets = Assets(Palette.Red);
        ArtFolder.Apply(assets, _gameFolder, ArtFolder.Compare(assets, _gameFolder));
        WriteFile(ImagePath, [1, 2, 3]);

        var drifts = ArtFolder.Compare(assets, _gameFolder);

        Assert.That(drifts, Is.EqualTo(new[] { new Drift(ImagePath, DriftKind.Changed) }));
    }

    [Test]
    public void Compare_TextWithWindowsLineEnds_IsUpToDate()
    {
        var assets = Assets(Palette.Red);
        ArtFolder.Apply(assets, _gameFolder, ArtFolder.Compare(assets, _gameFolder));
        File.WriteAllText(FullPath(TextPath), "Generated.\r\nDo not edit.\r\n");

        var drifts = ArtFolder.Compare(assets, _gameFolder);

        Assert.That(drifts, Is.Empty);
    }

    [Test]
    public void Compare_ImportSettings_AreStaleOnlyWithoutTheirImage()
    {
        var assets = Assets(Palette.Red);
        ArtFolder.Apply(assets, _gameFolder, ArtFolder.Compare(assets, _gameFolder));
        WriteFile(ImagePath + ".import", [1]);
        WriteFile("art/gone.png.import", [1]);

        var drifts = ArtFolder.Compare(assets, _gameFolder);

        Assert.That(drifts, Is.EqualTo(new[] { new Drift("art/gone.png.import", DriftKind.Stale) }));
    }

    private static AssetSet Assets(Rgba colour)
    {
        var image = new Canvas(2, 1);
        image[0, 0] = colour;
        var assets = new AssetSet();
        assets.Add(new GeneratedText(TextPath, "Generated.\nDo not edit.\n"));
        assets.AddImage(ImagePath, image);
        return assets;
    }

    private string FullPath(string path) => Path.Combine(_gameFolder, path);

    private void WriteFile(string path, byte[] bytes) => File.WriteAllBytes(FullPath(path), bytes);
}
