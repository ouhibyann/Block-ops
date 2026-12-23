using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Tests.Output;

public class AssetSetTests
{
    [TestCase("levels/thing.png")]
    [TestCase("artwork/thing.png")]
    public void Add_PathOutsideTheAssetFolders_Throws(string path)
    {
        var assets = new AssetSet();

        Assert.That(() => assets.Add(new GeneratedText(path, "Text.\n")), Throws.ArgumentException);
    }
}
