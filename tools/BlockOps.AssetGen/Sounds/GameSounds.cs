using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Sounds;

/// <summary>
/// All the sound effects of the game, and the note that tells whoever opens their folder where they come from. The
/// peaks of the sounds set their balance: the explosion is the loudest, then the prompts and the deaths, and the
/// sounds heard all the time, the shots, the steps and the hits, are the quietest. A held tone sounds louder than a
/// hit of the same peak, so it gets a lower one.
/// </summary>
internal static class GameSounds
{
    private const string Readme = """
        # Generated sounds

        Every sound in this folder is made by `tools/BlockOps.AssetGen`, from code:
        nothing is recorded or borrowed. Do not edit it, nor add files to it: change
        the generator, then bring the folder up to date with

            dotnet run --project tools/BlockOps.AssetGen

        and import the new files into Godot. A test fails while this folder differs
        from what the generator makes.

        """;

    public static void AddTo(AssetSet assets)
    {
        assets.Add(new GeneratedText($"{AssetFolders.Sounds}/README.md", Readme.ReplaceLineEndings("\n")));
        TrooperSounds.AddTo(assets);
        WeaponSounds.AddTo(assets);
        PickupSounds.AddTo(assets);
        EnemySounds.AddTo(assets);
        LevelSounds.AddTo(assets);
        VehicleSounds.AddTo(assets);
    }
}
