using BlockOps.AssetGen.Audio;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Sounds;

/// <summary>
/// The sounds of the levels: bricks scattering, the target dummies, the checkpoints, the GO prompt and the countdown to
/// continue.
/// </summary>
internal static class LevelSounds
{
    private const string Folder = AssetFolders.Sounds + "/level";

    /// <summary>When each brick of a burst lands, how high it clacks and how loud.</summary>
    private static readonly (double Time, double Pitch, double Volume)[] Clacks =
    [
        (0, 900, 1),
        (0.05, 760, 0.85),
        (0.11, 1040, 0.7),
        (0.19, 820, 0.55),
        (0.28, 700, 0.42),
        (0.4, 960, 0.3),
    ];

    public static void AddTo(AssetSet assets)
    {
        assets.AddSound($"{Folder}/bricks.wav", Bricks());
        assets.AddSound($"{Folder}/dummy_hit.wav", DummyHit());
        assets.AddSound($"{Folder}/checkpoint.wav", Checkpoint());
        assets.AddSound($"{Folder}/go.wav", Go());
        assets.AddSound($"{Folder}/countdown.wav", Countdown());
    }

    /// <summary>
    /// Plastic bricks clattering down, each a tok and a tick, fewer and softer as they settle. It ends before the
    /// bricks fade out of sight.
    /// </summary>
    private static Sound Bricks() => new(
        0.45,
        [
            .. Clacks.SelectMany(clack => new[]
            {
                new Voice(Wave.Triangle, clack.Pitch)
                {
                    Slide = -4,
                    Delay = clack.Time,
                    Hold = 0.003,
                    Release = 0.05,
                    ReleaseCurve = 2,
                    Volume = clack.Volume,
                },
                new Voice(Wave.Noise, 4000)
                {
                    Delay = clack.Time,
                    Hold = 0.002,
                    Release = 0.012,
                    Volume = clack.Volume * 0.5,
                },
            }),
        ]);

    /// <summary>A wooden knock: a low tok, and the tick of the hit.</summary>
    private static Sound DummyHit() => new(
        0.45,
        new Voice(Wave.Triangle, 300) { Slide = -3, Hold = 0.005, Punch = 0.5, Release = 0.09, ReleaseCurve = 2 },
        new Voice(Wave.Noise, 2500) { Hold = 0.003, Release = 0.02, ReleaseCurve = 2, Volume = 0.4 });

    /// <summary>A bell-like chime, G then C, each note ringing with its octave.</summary>
    private static Sound Checkpoint() => new(
        0.45,
        Chime(Notes.G5, 0, 0.25, 1),
        Chime(Notes.G6, 0, 0.25, 0.3),
        Chime(Notes.C6, 0.1, 0.45, 1),
        Chime(Notes.C7, 0.1, 0.45, 0.3));

    /// <summary>Two beeps, the second longer, as the GO prompt flashes.</summary>
    private static Sound Go() => new(
        0.22,
        new Voice(Wave.Square, Notes.C6) { Hold = 0.08, Release = 0.02 },
        new Voice(Wave.Square, Notes.C6) { Delay = 0.15, Hold = 0.15, Release = 0.08, ReleaseCurve = 2 });

    /// <summary>A beep, lower than those of the GO prompt, for each second left to continue.</summary>
    private static Sound Countdown() => new(
        0.22,
        new Voice(Wave.Square, Notes.G5) { Hold = 0.06, Release = 0.06, ReleaseCurve = 2 });

    private static Voice Chime(double pitch, double delay, double release, double volume) => new(Wave.Sine, pitch)
    {
        Delay = delay,
        Attack = 0.002,
        Hold = 0.02,
        Release = release,
        ReleaseCurve = 2,
        Volume = volume,
    };
}
