namespace BlockOps.AssetGen.Audio;

/// <summary>
/// Renders sounds into 16-bit samples, the way the sfxr family of game-sound makers does: simple waves, slid in pitch,
/// shaped by an envelope and by one-pole filters. It only adds, multiplies, divides and rounds, and calls
/// <see cref="PortableMath"/>, so it renders the same samples on every machine.
/// </summary>
internal static class Synth
{
    public const int SampleRate = 44100;

    /// <summary>Steps of the wave in each sample, averaged into it: they soften the edges of the square and the saw.</summary>
    private const int Oversampling = 8;

    /// <summary>Random levels a noise wave takes in each period.</summary>
    private const int NoiseSteps = 32;

    public static short[] Render(Sound sound)
    {
        if (sound.Peak is <= 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sound), $"The peak of a sound is above 0 and at most 1, not {sound.Peak}.");
        }

        var mix = new double[(int)Math.Ceiling(sound.Length * SampleRate)];
        for (var i = 0; i < sound.Voices.Count; i++)
        {
            Add(mix, sound.Voices[i], seed: i);
        }

        var loudest = mix.Max(level => Math.Abs(level));
        if (loudest == 0)
        {
            throw new ArgumentException("The sound is silent.", nameof(sound));
        }

        var scale = sound.Peak * short.MaxValue / loudest;
        return [.. mix.Select(level => (short)Math.Round(level * scale))];
    }

    /// <summary>Renders <paramref name="voice"/> onto <paramref name="mix"/>, its noise drawn from <paramref name="seed"/>.</summary>
    private static void Add(double[] mix, Voice voice, int seed)
    {
        // Times and lengths in samples.
        var start = (int)Math.Round(voice.Delay * SampleRate);
        var attack = voice.Attack * SampleRate;
        var hold = voice.Hold * SampleRate;
        var release = voice.Release * SampleRate;
        var end = Math.Min(mix.Length, start + (int)Math.Ceiling(attack + hold + release));

        // Each sample multiplies the pitch and the cut-off by these.
        var slide = PortableMath.Exp2(voice.Slide / SampleRate);
        var lowPassSlide = PortableMath.Exp2(voice.LowPassSlide / SampleRate);
        var highPassKeep = 1 / (1 + (Math.Tau * voice.HighPass / SampleRate));

        var noise = new Noise(seed);
        var noiseLevel = 0.0;
        var noiseStep = -1;
        var pitch = voice.Pitch;
        var cutOff = voice.LowPass;
        var phase = 0.0;
        var vibrato = 0.0;
        var lowPassed = 0.0;
        var highPassed = 0.0;
        var lastInput = 0.0;
        for (var i = start; i < end; i++)
        {
            var advance = pitch * (1 + (voice.VibratoDepth * PortableMath.SinTurns(vibrato)))
                / (SampleRate * Oversampling);
            var sum = 0.0;
            for (var step = 0; step < Oversampling; step++)
            {
                phase += advance;
                if (phase >= 1)
                {
                    phase -= 1;
                }

                if (voice.Wave == Wave.Noise && (int)(phase * NoiseSteps) != noiseStep)
                {
                    noiseStep = (int)(phase * NoiseSteps);
                    noiseLevel = noise.Next();
                }

                sum += Oscillate(voice, phase, noiseLevel);
            }

            var sample = sum / Oversampling;
            if (voice.LowPass > 0)
            {
                var w = Math.Tau * cutOff / SampleRate;
                lowPassed += w / (1 + w) * (sample - lowPassed);
                sample = lowPassed;
                cutOff *= lowPassSlide;
            }

            if (voice.HighPass > 0)
            {
                highPassed = highPassKeep * (highPassed + sample - lastInput);
                lastInput = sample;
                sample = highPassed;
            }

            mix[i] += sample * Envelope(voice, i - start, attack, hold, release) * voice.Volume;
            pitch = Math.Max(voice.MinPitch, pitch * slide);
            vibrato += voice.VibratoRate / SampleRate;
            vibrato -= Math.Floor(vibrato);
        }
    }

    /// <summary>The wave of <paramref name="voice"/> at <paramref name="phase"/>, a share of its period.</summary>
    private static double Oscillate(Voice voice, double phase, double noiseLevel) => voice.Wave switch
    {
        Wave.Square => phase < voice.Duty ? 2 - (2 * voice.Duty) : -2 * voice.Duty,
        Wave.Saw => 1 - (2 * phase),
        Wave.Triangle => phase < 0.5 ? (4 * phase) - 1 : 3 - (4 * phase),
        Wave.Sine => PortableMath.SinTurns(phase),
        Wave.Noise => noiseLevel,
        _ => throw new ArgumentOutOfRangeException(nameof(voice), $"Unknown wave: {voice.Wave}."),
    };

    /// <summary>The level of <paramref name="voice"/>, <paramref name="at"/> samples after it starts.</summary>
    private static double Envelope(Voice voice, double at, double attack, double hold, double release)
    {
        if (at < attack)
        {
            return at / attack;
        }

        at -= attack;
        if (at < hold)
        {
            return 1 + (voice.Punch * (1 - (at / hold)));
        }

        at -= hold;
        if (at >= release)
        {
            return 0;
        }

        var left = 1 - (at / release);
        var level = 1.0;
        for (var power = 0; power < voice.ReleaseCurve; power++)
        {
            level *= left;
        }

        return level;
    }

    /// <summary>A xorshift generator: cheap random levels, the same on every machine.</summary>
    private struct Noise(int seed)
    {
        private uint _state = 0x9E3779B9u * (uint)(seed + 1);

        /// <summary>The next level, from -1 up to 1.</summary>
        public double Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return (_state / 2147483648.0) - 1;
        }
    }
}
