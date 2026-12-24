using BlockOps.AssetGen.Audio;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Sounds;

/// <summary>
/// The enemies' sounds: the alert when one spots the player, his death, and the ring of the Knife-rusher's machete.
/// </summary>
internal static class EnemySounds
{
    private const string Folder = AssetFolders.Sounds + "/enemies";

    public static void AddTo(AssetSet assets)
    {
        assets.AddSound($"{Folder}/rifleman_alert.wav", RiflemanAlert());
        assets.AddSound($"{Folder}/rifleman_death.wav", RiflemanDeath());
        assets.AddSound($"{Folder}/machete_draw.wav", MacheteDraw());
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
    /// <c>FootSoldier.CorpseTime</c>.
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

    /// <summary>A scrape of steel, then its high ring: the slash is coming.</summary>
    private static Sound MacheteDraw() => new(
        0.3,
        new Voice(Wave.Noise, 5000) { Hold = 0.02, Release = 0.05, ReleaseCurve = 2, HighPass = 2500, Volume = 0.6 },
        new Voice(Wave.Triangle, 2960) { Slide = 0.4, Delay = 0.02, Hold = 0.02, Release = 0.3, ReleaseCurve = 3 },
        new Voice(Wave.Triangle, 4430) { Delay = 0.02, Hold = 0.01, Release = 0.2, ReleaseCurve = 3, Volume = 0.5 });
}
