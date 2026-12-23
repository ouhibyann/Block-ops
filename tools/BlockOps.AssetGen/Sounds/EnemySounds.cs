using BlockOps.AssetGen.Audio;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Sounds;

/// <summary>The enemies' sounds: the Rifleman's alert when he spots the player, and his death.</summary>
internal static class EnemySounds
{
    private const string Folder = AssetFolders.Sounds + "/enemies";

    public static void AddTo(AssetSet assets)
    {
        assets.AddSound($"{Folder}/rifleman_alert.wav", RiflemanAlert());
        assets.AddSound($"{Folder}/rifleman_death.wav", RiflemanDeath());
    }

    /// <summary>
    /// Two quick blips, the second a fifth higher, with the "!" over his head. Riflemen spot the player often, and a
    /// held square sounds loud for its peak, so it stays low.
    /// </summary>
    private static Sound RiflemanAlert() => new(
        0.16,
        new Voice(Wave.Square, 880) { Slide = 2, Hold = 0.05, Release = 0.03 },
        new Voice(Wave.Square, 1320) { Slide = 2, Delay = 0.08, Hold = 0.06, Release = 0.05 });

    /// <summary>
    /// The hit, then a buzzing cry that falls away. It ends before his body bursts into bricks, at the game's
    /// <c>Rifleman.CorpseTime</c>.
    /// </summary>
    private static Sound RiflemanDeath() => new(
        0.5,
        new Voice(Wave.Noise, 1200) { Hold = 0.02, Punch = 1, Release = 0.15, ReleaseCurve = 3 },
        new Voice(Wave.Saw, 600)
        {
            Slide = -2.5,
            VibratoDepth = 0.06,
            VibratoRate = 14,
            Attack = 0.01,
            Hold = 0.1,
            Release = 0.5,
            ReleaseCurve = 2,
            LowPass = 3000,
            Volume = 0.6,
        });
}
