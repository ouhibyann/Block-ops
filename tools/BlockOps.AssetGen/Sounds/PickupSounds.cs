using BlockOps.AssetGen.Audio;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Sounds;

/// <summary>What the player hears as he picks things up, but for the weapons.</summary>
internal static class PickupSounds
{
    private const string Folder = AssetFolders.Sounds + "/pickups";

    public static void AddTo(AssetSet assets)
    {
        assets.AddSound($"{Folder}/ammo.wav", Ammo());
        assets.AddSound($"{Folder}/food.wav", Food());
        assets.AddSound($"{Folder}/gold.wav", Gold());
        assets.AddSound("sounds/animals/rattle.wav", Rattle());
        assets.AddSound("sounds/animals/rescue.wav", Rescue());
    }

    private static Sound Rattle() => new(
        0.36,
        new Voice(Wave.Noise, 2800) { Hold = 0.01, Release = 0.05, HighPass = 1500 },
        new Voice(Wave.Sine, 1800) { Release = 0.14 },
        new Voice(Wave.Sine, 2100) { Delay = 0.04, Release = 0.12 });

    private static Sound Rescue() => new(
        0.38,
        Note(Notes.E5, 0, 0.07),
        Note(Notes.G5, 0.06, 0.08),
        Note(Notes.C6, 0.12, 0.23),
        new Voice(Wave.Sine, Notes.C6) { Delay = 0.22, Slide = 3, Hold = 0.03, Release = 0.22 });

    /// <summary>A full magazine knocked home, twice, then a short blip up.</summary>
    private static Sound Ammo() => new(
        0.45,
        new Voice(Wave.Noise, 2600) { Hold = 0.008, Punch = 1, Release = 0.05, ReleaseCurve = 2, HighPass = 600 },
        new Voice(Wave.Square, 220) { Slide = -8, Hold = 0.01, Release = 0.05, ReleaseCurve = 2, Volume = 0.6 },
        new Voice(Wave.Noise, 1900) { Delay = 0.09, Hold = 0.01, Punch = 1, Release = 0.07, ReleaseCurve = 2 },
        Note(Notes.G5, 0.16, 0.03),
        Note(Notes.C6, 0.22, 0.14));

    /// <summary>A crunch, then a fanfare: a life.</summary>
    private static Sound Food() => new(
        0.45,
        new Voice(Wave.Noise, 1200) { Hold = 0.02, Punch = 1, Release = 0.06, ReleaseCurve = 2, LowPass = 3500 },
        Note(Notes.G5, 0.08, 0.03),
        Note(Notes.C6, 0.15, 0.03),
        Note(Notes.G5, 0.22, 0.03),
        Note(Notes.C6, 0.29, 0.03),
        Note(Notes.G6, 0.36, 0.3));

    /// <summary>The ring of gold: two bright notes, the second one held.</summary>
    private static Sound Gold() => new(0.32, Note(Notes.G6, 0, 0.03), Note(Notes.C7, 0.06, 0.28));

    private static Voice Note(double pitch, double delay, double release) =>
        new(Wave.Square, pitch) { Duty = 0.25, Delay = delay, Hold = 0.04, Release = release, ReleaseCurve = 2, Volume = 0.6 };
}
