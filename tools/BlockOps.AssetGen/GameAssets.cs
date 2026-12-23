using BlockOps.AssetGen.Art;
using BlockOps.AssetGen.Output;
using BlockOps.AssetGen.Sounds;

namespace BlockOps.AssetGen;

/// <summary>Everything the generator makes: the art and the sounds of the game.</summary>
internal static class GameAssets
{
    public static AssetSet Build()
    {
        var assets = new AssetSet();
        GameArt.AddTo(assets);
        GameSounds.AddTo(assets);
        return assets;
    }
}
