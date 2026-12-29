using BlockOps.AssetGen.Audio;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Sounds;

/// <summary>
/// The enemies' sounds: the alert when one spots the player, his death, the ring of the Knife-rusher's machete, and the
/// steel of the special enemies: a hit on their armour, a shot off a shield, a minigun spinning up.
/// </summary>
internal static class EnemySounds
{
    private const string Folder = AssetFolders.Sounds + "/enemies";

    public static void AddTo(AssetSet assets)
    {
        assets.AddSound($"{Folder}/rifleman_alert.wav", RiflemanAlert());
        assets.AddSound($"{Folder}/rifleman_death.wav", RiflemanDeath());
        assets.AddSound($"{Folder}/machete_draw.wav", MacheteDraw());
        assets.AddSound($"{Folder}/armour_hit.wav", ArmourHit());
        assets.AddSound($"{Folder}/shield_clang.wav", ShieldClang());
        assets.AddSound($"{Folder}/minigun_spin.wav", MinigunSpin());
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

    /// <summary>A dull thud on steel: the shot went in.</summary>
    private static Sound ArmourHit() => new(
        0.4,
        new Voice(Wave.Noise, 1500) { Hold = 0.008, Punch = 1, Release = 0.06, ReleaseCurve = 3 },
        new Voice(Wave.Triangle, 420) { Slide = -5, Hold = 0.01, Punch = 0.5, Release = 0.1, ReleaseCurve = 2 });

    /// <summary>A bright, hollow clang, nothing like the thud of a hit: the shot bounced off.</summary>
    private static Sound ShieldClang() => new(
        0.35,
        new Voice(Wave.Noise, 6000) { Hold = 0.004, Release = 0.02, ReleaseCurve = 2, HighPass = 3000, Volume = 0.6 },
        new Voice(Wave.Triangle, 1870) { Hold = 0.01, Punch = 0.5, Release = 0.2, ReleaseCurve = 3 },
        new Voice(Wave.Square, 2790) { Duty = 0.25, Hold = 0.005, Release = 0.12, ReleaseCurve = 3, Volume = 0.3 });

    /// <summary>An electric whine that climbs for as long as the Heavy Gunner takes aim: get out of the way.</summary>
    private static Sound MinigunSpin() => new(
        0.35,
        new Voice(Wave.Saw, 110) { Slide = 3.2, Attack = 0.1, Hold = 0.55, Release = 0.1, LowPass = 2200, LowPassSlide = 1.5 },
        new Voice(Wave.Noise, 900) { Slide = 2, Attack = 0.3, Hold = 0.35, Release = 0.1, HighPass = 600, Volume = 0.35 });
}
