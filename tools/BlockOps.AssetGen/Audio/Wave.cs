namespace BlockOps.AssetGen.Audio;

/// <summary>The shape of a voice's wave, which gives it its colour.</summary>
internal enum Wave
{
    /// <summary>
    /// Hollow and buzzing, the sound of old consoles: high for a share of each period and low for the rest. It is
    /// centred on zero, so that a narrow pulse does not thump as it starts and stops.
    /// </summary>
    Square,

    /// <summary>Bright and harsh: a ramp down in each period.</summary>
    Saw,

    /// <summary>Soft and round, between the sine and the square.</summary>
    Triangle,

    /// <summary>A pure tone.</summary>
    Sine,

    /// <summary>A hiss: a new random level 32 times a period, so that the higher the pitch, the brighter the hiss.</summary>
    Noise,
}
