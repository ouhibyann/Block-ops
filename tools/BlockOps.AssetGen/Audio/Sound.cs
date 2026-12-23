namespace BlockOps.AssetGen.Audio;

/// <summary>
/// A sound effect: its voices mixed, then scaled so that the loudest sample reaches <paramref name="Peak"/> of full
/// scale. The peak sets how loud the sound plays, and keeps it from clipping.
/// </summary>
internal sealed record Sound(double Peak, params IReadOnlyList<Voice> Voices)
{
    /// <summary>The time from the start of the sound to the end of its last voice, in seconds.</summary>
    public double Length => Voices.Max(voice => voice.End);
}
