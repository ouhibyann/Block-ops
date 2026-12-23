using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Tests.Output;

public class AssetFoldersTests
{
    private const string ImagePath = "art/thing.png";
    private const string TextPath = "art/README.md";
    private const string SoundPath = "sounds/thing.wav";

    private string _gameFolder = null!;

    [SetUp]
    public void CreateGameFolder()
    {
        _gameFolder = Directory.CreateTempSubdirectory("BlockOps.AssetGen.Tests-").FullName;
        foreach (var folder in AssetFolders.Folders)
        {
            Directory.CreateDirectory(Path.Combine(_gameFolder, folder));
        }
    }

    [TearDown]
    public void DeleteGameFolder() => Directory.Delete(_gameFolder, recursive: true);

    [Test]
    public void Compare_EmptyFolder_FindsEveryFileMissing()
    {
        var drifts = AssetFolders.Compare(Assets(Palette.Red), _gameFolder);

        Assert.That(drifts, Is.EqualTo(new[]
        {
            new Drift(TextPath, DriftKind.Missing),
            new Drift(ImagePath, DriftKind.Missing),
            new Drift(SoundPath, DriftKind.Missing),
        }));
    }

    [Test]
    public void Apply_EveryDrift_LeavesTheFolderUpToDate()
    {
        WriteFile("art/old.png", [1, 2, 3]);
        WriteFile("sounds/old.wav", [1, 2, 3]);
        var assets = Assets(Palette.Red);

        AssetFolders.Apply(assets, _gameFolder, AssetFolders.Compare(assets, _gameFolder));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(AssetFolders.Compare(assets, _gameFolder), Is.Empty);
            Assert.That(File.Exists(FullPath("art/old.png")), Is.False);
            Assert.That(File.Exists(FullPath("sounds/old.wav")), Is.False);
        }
    }

    [Test]
    public void Compare_ImageWithOtherPixels_FindsItChanged()
    {
        var assets = Assets(Palette.Red);
        AssetFolders.Apply(assets, _gameFolder, AssetFolders.Compare(assets, _gameFolder));

        var drifts = AssetFolders.Compare(Assets(Palette.Turf), _gameFolder);

        Assert.That(drifts, Is.EqualTo(new[] { new Drift(ImagePath, DriftKind.Changed) }));
    }

    [Test]
    public void Compare_ImageThatIsNotAPng_FindsItChanged()
    {
        var assets = Assets(Palette.Red);
        AssetFolders.Apply(assets, _gameFolder, AssetFolders.Compare(assets, _gameFolder));
        WriteFile(ImagePath, [1, 2, 3]);

        var drifts = AssetFolders.Compare(assets, _gameFolder);

        Assert.That(drifts, Is.EqualTo(new[] { new Drift(ImagePath, DriftKind.Changed) }));
    }

    [Test]
    public void Compare_SoundWithOtherSamples_FindsItChanged()
    {
        var assets = Assets(Palette.Red);
        AssetFolders.Apply(assets, _gameFolder, AssetFolders.Compare(assets, _gameFolder));

        var drifts = AssetFolders.Compare(Assets(Palette.Red, level: 200), _gameFolder);

        Assert.That(drifts, Is.EqualTo(new[] { new Drift(SoundPath, DriftKind.Changed) }));
    }

    [Test]
    public void Compare_TextWithWindowsLineEnds_IsUpToDate()
    {
        var assets = Assets(Palette.Red);
        AssetFolders.Apply(assets, _gameFolder, AssetFolders.Compare(assets, _gameFolder));
        File.WriteAllText(FullPath(TextPath), "Generated.\r\nDo not edit.\r\n");

        var drifts = AssetFolders.Compare(assets, _gameFolder);

        Assert.That(drifts, Is.Empty);
    }

    [Test]
    public void Compare_ImportSettings_AreStaleOnlyWithoutTheirImage()
    {
        var assets = Assets(Palette.Red);
        AssetFolders.Apply(assets, _gameFolder, AssetFolders.Compare(assets, _gameFolder));
        WriteFile(ImagePath + ".import", [1]);
        WriteFile("art/gone.png.import", [1]);

        var drifts = AssetFolders.Compare(assets, _gameFolder);

        Assert.That(drifts, Is.EqualTo(new[] { new Drift("art/gone.png.import", DriftKind.Stale) }));
    }

    private static AssetSet Assets(Rgba colour, short level = 100)
    {
        var image = new Canvas(2, 1);
        image[0, 0] = colour;
        var assets = new AssetSet();
        assets.Add(new GeneratedText(TextPath, "Generated.\nDo not edit.\n"));
        assets.AddImage(ImagePath, image);
        assets.Add(new GeneratedSound(SoundPath, [0, level, (short)-level, 0]));
        return assets;
    }

    private string FullPath(string path) => Path.Combine(_gameFolder, path);

    private void WriteFile(string path, byte[] bytes) => File.WriteAllBytes(FullPath(path), bytes);
}
