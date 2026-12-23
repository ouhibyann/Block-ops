using BlockOps.AssetGen.Audio;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Sounds;

/// <summary>The trooper's own sounds: his jumps and landings, his death and his return.</summary>
internal static class TrooperSounds
{
    private const string Folder = AssetFolders.Sounds + "/trooper";

    public static void AddTo(AssetSet assets)
    {
        assets.AddSound($"{Folder}/jump.wav", Jump());
        assets.AddSound($"{Folder}/land.wav", Land());
        assets.AddSound($"{Folder}/death.wav", Death());
        assets.AddSound($"{Folder}/respawn.wav", Respawn());
    }

    /// <summary>A soft blip that rises with him. He jumps often, so it stays quiet.</summary>
    private static Sound Jump() => new(
        0.22,
        new Voice(Wave.Square, 300) { Slide = 5, Duty = 0.3, Hold = 0.05, Release = 0.07, ReleaseCurve = 2 });

    /// <summary>A dull thud of boots: a puff of low hiss over a low knock. Quieter still than the jump.</summary>
    private static Sound Land() => new(
        0.25,
        new Voice(Wave.Noise, 400) { Hold = 0.01, Release = 0.06, ReleaseCurve = 2, LowPass = 1500 },
        new Voice(Wave.Triangle, 120) { Slide = -2, Hold = 0.01, Release = 0.08, ReleaseCurve = 2, Volume = 0.8 });

    /// <summary>The hit, then a wailing tone that falls away.</summary>
    private static Sound Death() => new(
        0.5,
        new Voice(Wave.Noise, 1000) { Hold = 0.02, Punch = 1, Release = 0.15, ReleaseCurve = 3 },
        new Voice(Wave.Square, 520)
        {
            Slide = -1.8,
            VibratoDepth = 0.05,
            VibratoRate = 12,
            Hold = 0.15,
            Release = 0.55,
            ReleaseCurve = 2,
            LowPass = 4000,
            Volume = 0.6,
        });

    /// <summary>A rising arpeggio, C E G C, as he drops back in.</summary>
    private static Sound Respawn() => new(
        0.35,
        Note(Notes.C5, 0, 0.04),
        Note(Notes.E5, 0.07, 0.04),
        Note(Notes.G5, 0.14, 0.04),
        Note(Notes.C6, 0.21, 0.2));

    private static Voice Note(double pitch, double delay, double release) =>
        new(Wave.Square, pitch) { Duty = 0.25, Delay = delay, Hold = 0.05, Release = release, ReleaseCurve = 2 };
}
