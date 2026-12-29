using BlockOps.AssetGen.Audio;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Sounds;

/// <summary>
/// The weapons: the pistol, the heavy machine gun, the shotgun and the clatter of picking one up, the Rifleman's rifle,
/// the rocket, the knife and the grenade.
/// </summary>
internal static class WeaponSounds
{
    private const string Folder = AssetFolders.Sounds + "/weapons";

    public static void AddTo(AssetSet assets)
    {
        assets.AddSound($"{Folder}/pistol_shot.wav", PistolShot());
        assets.AddSound($"{Folder}/heavy_shot.wav", HeavyShot());
        assets.AddSound($"{Folder}/shotgun_blast.wav", ShotgunBlast());
        assets.AddSound($"{Folder}/flame.wav", Flame());
        assets.AddSound($"{Folder}/pick_up.wav", PickUp());
        assets.AddSound($"{Folder}/rifle_shot.wav", RifleShot());
        assets.AddSound($"{Folder}/rocket_launch.wav", RocketLaunch());
        assets.AddSound($"{Folder}/knife_slash.wav", KnifeSlash());
        assets.AddSound($"{Folder}/grenade_throw.wav", GrenadeThrow());
        assets.AddSound($"{Folder}/grenade_bounce.wav", GrenadeBounce());
        assets.AddSound($"{Folder}/explosion.wav", Explosion());
    }

    /// <summary>A bright crack, which dulls as it fades, over a short zap that drops fast.</summary>
    private static Sound PistolShot() => new(
        0.5,
        new Voice(Wave.Noise, 1800)
        {
            Hold = 0.01,
            Punch = 1,
            Release = 0.16,
            ReleaseCurve = 3,
            LowPass = 8000,
            LowPassSlide = -12,
        },
        new Voice(Wave.Square, 900)
        {
            Slide = -14,
            MinPitch = 120,
            Hold = 0.02,
            Punch = 0.5,
            Release = 0.1,
            ReleaseCurve = 2,
            Volume = 0.5,
        });

    /// <summary>Overlapping breaths of noise, with a lower rumble under the hiss of the jet.</summary>
    private static Sound Flame() => new(
        0.42,
        new Voice(Wave.Noise, 2100) { Attack = 0.02, Hold = 0.07, Release = 0.1, LowPass = 2600, LowPassSlide = -3 },
        new Voice(Wave.Noise, 240) { Hold = 0.07, Release = 0.11, LowPass = 570, Volume = 0.8 });

    /// <summary>A dry crack over a thump, both short: fifteen a second make a hammering, not a roar.</summary>
    private static Sound HeavyShot() => new(
        0.5,
        new Voice(Wave.Noise, 1300)
        {
            Hold = 0.008,
            Punch = 1,
            Release = 0.1,
            ReleaseCurve = 3,
            LowPass = 7000,
            LowPassSlide = -14,
        },
        new Voice(Wave.Square, 300)
        {
            Slide = -14,
            MinPitch = 55,
            Hold = 0.012,
            Punch = 0.8,
            Release = 0.08,
            ReleaseCurve = 2,
            Volume = 0.8,
        });

    /// <summary>A boom, all crack at first, over a deep thump, then the pump: back, and forward.</summary>
    private static Sound ShotgunBlast() => new(
        0.7,
        new Voice(Wave.Noise, 700)
        {
            Hold = 0.03,
            Punch = 1,
            Release = 0.32,
            ReleaseCurve = 3,
            LowPass = 7000,
            LowPassSlide = -9,
        },
        new Voice(Wave.Sine, 150)
        {
            Slide = -6,
            MinPitch = 40,
            Hold = 0.02,
            Punch = 0.6,
            Release = 0.22,
            ReleaseCurve = 2,
            Volume = 0.9,
        },
        new Voice(Wave.Noise, 2600) { Hold = 0.01, Release = 0.07, ReleaseCurve = 3, Volume = 0.6 },
        Rack(0.21, 2300),
        Rack(0.31, 3000));

    /// <summary>The pump of the shotgun knocking against its stop, at <paramref name="delay"/>.</summary>
    private static Voice Rack(double delay, double pitch) =>
        new(Wave.Noise, pitch) { Delay = delay, Hold = 0.008, Punch = 1, Release = 0.045, ReleaseCurve = 2, HighPass = 900, Volume = 0.4 };

    /// <summary>The bolt pulled back and let go, then a call to arms: three notes up, the last one held.</summary>
    private static Sound PickUp() => new(
        0.5,
        new Voice(Wave.Noise, 3000) { Hold = 0.006, Release = 0.04, ReleaseCurve = 2, HighPass = 700 },
        new Voice(Wave.Square, 260) { Slide = -8, Hold = 0.006, Release = 0.04, ReleaseCurve = 2, Volume = 0.6 },
        new Voice(Wave.Noise, 2000) { Delay = 0.1, Hold = 0.01, Punch = 1, Release = 0.07, ReleaseCurve = 2 },
        new Voice(Wave.Square, 180) { Slide = -8, Delay = 0.1, Hold = 0.01, Release = 0.06, ReleaseCurve = 2, Volume = 0.7 },
        Call(Notes.C5, 0.2, 0.05),
        Call(Notes.G5, 0.28, 0.05),
        Call(Notes.C6, 0.36, 0.3));

    private static Voice Call(double pitch, double delay, double release) => new(Wave.Square, pitch)
    {
        Duty = 0.25,
        Delay = delay,
        Hold = 0.05,
        Release = release,
        ReleaseCurve = 2,
        VibratoRate = 14,
        VibratoDepth = 0.008,
        Volume = 0.45,
    };

    /// <summary>Lower and longer than the pistol, so that the player tells the enemy's shots from his own.</summary>
    private static Sound RifleShot() => new(
        0.55,
        new Voice(Wave.Noise, 900)
        {
            Hold = 0.015,
            Punch = 1,
            Release = 0.22,
            ReleaseCurve = 3,
            LowPass = 6000,
            LowPassSlide = -8,
        },
        new Voice(Wave.Saw, 420)
        {
            Slide = -9,
            MinPitch = 60,
            Hold = 0.02,
            Punch = 0.5,
            Release = 0.15,
            ReleaseCurve = 2,
            Volume = 0.5,
        });

    /// <summary>A hollow thump out of the tube, then the roar of the rocket, which rises as it speeds up and flies away.</summary>
    private static Sound RocketLaunch() => new(
        0.55,
        new Voice(Wave.Sine, 190)
        {
            Slide = -5,
            MinPitch = 50,
            Hold = 0.03,
            Punch = 0.8,
            Release = 0.16,
            ReleaseCurve = 2,
            Volume = 0.9,
        },
        new Voice(Wave.Noise, 700)
        {
            Slide = 1.2,
            Attack = 0.05,
            Hold = 0.25,
            Release = 0.6,
            ReleaseCurve = 2,
            LowPass = 1800,
            LowPassSlide = 1.5,
            HighPass = 200,
            Volume = 0.7,
        });

    /// <summary>A whoosh that brightens as the blade sweeps, then the thin ring of steel.</summary>
    private static Sound KnifeSlash() => new(
        0.4,
        new Voice(Wave.Noise, 4000)
        {
            Attack = 0.04,
            Hold = 0.02,
            Release = 0.1,
            ReleaseCurve = 2,
            LowPass = 2000,
            LowPassSlide = 8,
            HighPass = 1500,
        },
        new Voice(Wave.Square, 2400)
        {
            Duty = 0.25,
            Delay = 0.03,
            Hold = 0.01,
            Release = 0.09,
            ReleaseCurve = 2,
            Volume = 0.25,
        });

    /// <summary>The click of the pin, then the grenade whooshing away.</summary>
    private static Sound GrenadeThrow() => new(
        0.35,
        new Voice(Wave.Square, 3000) { Hold = 0.004, Release = 0.012, Volume = 0.5 },
        new Voice(Wave.Noise, 2000)
        {
            Delay = 0.03,
            Attack = 0.08,
            Hold = 0.02,
            Release = 0.1,
            ReleaseCurve = 2,
            LowPass = 1200,
            LowPassSlide = 6,
            HighPass = 300,
        });

    /// <summary>A hollow tok and a tick, as the grenade knocks on the ground or a wall.</summary>
    private static Sound GrenadeBounce() => new(
        0.4,
        new Voice(Wave.Triangle, 520) { Slide = -6, Hold = 0.005, Punch = 0.5, Release = 0.07, ReleaseCurve = 2 },
        new Voice(Wave.Noise, 3000) { Hold = 0.003, Release = 0.02, ReleaseCurve = 2, Volume = 0.4 });

    /// <summary>
    /// The loudest sound of the game: a crack, a deep thump that drops, and a roar of low noise that rumbles away as
    /// it darkens.
    /// </summary>
    private static Sound Explosion() => new(
        0.85,
        new Voice(Wave.Noise, 260)
        {
            Hold = 0.05,
            Punch = 1,
            Release = 0.8,
            ReleaseCurve = 2,
            LowPass = 3000,
            LowPassSlide = -2.5,
        },
        new Voice(Wave.Sine, 110)
        {
            Slide = -3,
            MinPitch = 35,
            Hold = 0.03,
            Punch = 0.5,
            Release = 0.4,
            ReleaseCurve = 2,
            Volume = 0.8,
        },
        new Voice(Wave.Noise, 2500) { Hold = 0.01, Release = 0.08, ReleaseCurve = 3, Volume = 0.6 });
}
