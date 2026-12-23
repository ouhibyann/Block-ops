namespace BlockOps.AssetGen.Audio;

/// <summary>
/// One layer of a sound: a wave at a pitch, through an envelope and filters. The voice is silent for its
/// <see cref="Delay"/>, rises over its <see cref="Attack"/>, stays up over its <see cref="Hold"/>, then fades out over
/// its <see cref="Release"/>. Times are in seconds, pitches and cut-offs in hertz.
/// </summary>
internal sealed record Voice(Wave Wave, double Pitch)
{
    /// <summary>How fast the pitch moves, in octaves a second: up when positive, down when negative.</summary>
    public double Slide { get; init; }

    /// <summary>The pitch a downward slide stops at.</summary>
    public double MinPitch { get; init; }

    /// <summary>The share of a square wave's period spent high: a half sounds hollow, less sounds thinner.</summary>
    public double Duty { get; init; } = 0.5;

    /// <summary>How far the vibrato moves the pitch either way, as a share of it.</summary>
    public double VibratoDepth { get; init; }

    /// <summary>The vibrato's wobbles a second.</summary>
    public double VibratoRate { get; init; }

    public double Delay { get; init; }

    public double Attack { get; init; }

    public double Hold { get; init; }

    /// <summary>
    /// The kick of a hit: how much louder than the hold the voice starts it, as a share of the hold's level. The extra
    /// fades away over the hold.
    /// </summary>
    public double Punch { get; init; }

    public double Release { get; init; }

    /// <summary>The bend of the fade-out: 1 fades evenly; the higher, the faster it drops, then trails off.</summary>
    public int ReleaseCurve { get; init; } = 1;

    /// <summary>The cut-off of the low-pass filter, which dulls the voice above it; 0 for none.</summary>
    public double LowPass { get; init; }

    /// <summary>How fast the low-pass cut-off moves, in octaves a second.</summary>
    public double LowPassSlide { get; init; }

    /// <summary>The cut-off of the high-pass filter, which thins the voice below it; 0 for none.</summary>
    public double HighPass { get; init; }

    /// <summary>The level of the voice in the mix, against the other voices.</summary>
    public double Volume { get; init; } = 1;

    /// <summary>The time from the start of the sound to the end of the voice.</summary>
    public double End => Delay + Attack + Hold + Release;
}
