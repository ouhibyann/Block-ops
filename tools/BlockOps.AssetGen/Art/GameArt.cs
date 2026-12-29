using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>All the art of the game, and the note that tells whoever opens its folder where it comes from.</summary>
internal static class GameArt
{
    private const string Readme = """
        # Generated art

        Everything in this folder is drawn by `tools/BlockOps.AssetGen`. Do not edit
        it, nor add files to it: change the generator, then bring the folder up to
        date with

            dotnet run --project tools/BlockOps.AssetGen

        and import the new files into Godot. A test fails while this folder differs
        from what the generator draws.

        """;

    public static void AddTo(AssetSet assets)
    {
        assets.Add(new GeneratedText($"{AssetFolders.Art}/README.md", Readme.ReplaceLineEndings("\n")));
        Trooper.AddTo(assets);
        Rifleman.AddTo(assets);
        KnifeRusher.AddTo(assets);
        BazookaTrooper.AddTo(assets);
        ShieldTrooper.AddTo(assets);
        Grenadier.AddTo(assets);
        HeavyGunner.AddTo(assets);
        Parachute.AddTo(assets);
        Weapons.AddTo(assets);
        Pickups.AddTo(assets);
        Animals.AddTo(assets);
        Tank.AddTo(assets);
        Effects.AddTo(assets);
        Props.AddTo(assets);
        Backdrop.AddTo(assets);
        Lettering.AddTo(assets);
        Hud.AddTo(assets);
    }
}
