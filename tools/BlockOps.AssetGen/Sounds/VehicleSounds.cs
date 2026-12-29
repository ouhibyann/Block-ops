using BlockOps.AssetGen.Audio;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Sounds;

internal static class VehicleSounds
{
    public static void AddTo(AssetSet assets)
    {
        assets.AddSound("sounds/vehicle/board.wav", new Sound(
            0.52,
            new Voice(Wave.Noise, 900) { Punch = 1, Hold = 0.02, Release = 0.18, LowPass = 2300 },
            new Voice(Wave.Saw, 65) { Slide = 2.5, Attack = 0.04, Hold = 0.18, Release = 0.24, LowPass = 680 },
            new Voice(Wave.Square, Notes.E5) { Delay = 0.16, Hold = 0.04, Release = 0.12, Volume = 0.35 },
            new Voice(Wave.Square, Notes.G5) { Delay = 0.24, Hold = 0.04, Release = 0.12, Volume = 0.35 }));
        assets.AddSound("sounds/vehicle/eject.wav", new Sound(
            0.5,
            new Voice(Wave.Noise, 1400) { Punch = 1, Hold = 0.03, Release = 0.32, LowPass = 3100, LowPassSlide = -6 },
            new Voice(Wave.Sine, 240) { Slide = 6, Hold = 0.14, Release = 0.22, VibratoDepth = 0.05, VibratoRate = 12 }));
    }
}
