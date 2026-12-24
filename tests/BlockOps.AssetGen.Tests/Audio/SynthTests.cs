using BlockOps.AssetGen.Audio;

namespace BlockOps.AssetGen.Tests.Audio;

public class SynthTests
{
    [Test]
    public void Render_DelayedVoice_IsSilentForItsDelayThenLastsItsEnvelope()
    {
        // Times exact in binary, so that they add up to exactly half a second.
        var voice = new Voice(Wave.Sine, 440) { Delay = 0.25, Attack = 0.125, Hold = 0.0625, Release = 0.0625 };

        var samples = Synth.Render(new Sound(0.5, voice));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(samples, Has.Length.EqualTo(Synth.SampleRate / 2));
            Assert.That(samples[..(Synth.SampleRate / 4)], Is.All.Zero);
            Assert.That(samples[(Synth.SampleRate / 4)..], Has.Some.Not.Zero);
        }
    }

    [Test]
    public void Render_Envelope_RisesOverTheAttackThenFadesOverTheRelease()
    {
        var voice = new Voice(Wave.Sine, 1000) { Attack = 0.1, Hold = 0.1, Release = 0.1 };

        var samples = Synth.Render(new Sound(0.5, voice));

        // The loudest sample of each hundredth of a second: ten for the attack, ten for the hold, ten for the release.
        var levels = samples.Chunk(Synth.SampleRate / 100).Take(30)
            .Select(chunk => chunk.Max(sample => Math.Abs((int)sample)))
            .ToArray();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(levels[..10], Is.Ordered.Ascending);
            Assert.That(levels[20..], Is.Ordered.Descending);
            Assert.That(levels[0], Is.LessThan(levels[15] / 5));
            Assert.That(levels[29], Is.LessThan(levels[15] / 5));
        }
    }

    [Test]
    public void Render_Sound_PeaksAtItsShareOfFullScale()
    {
        var sound = new Sound(
            0.25,
            new Voice(Wave.Noise, 3000) { Hold = 0.05, Punch = 1, Release = 0.05 },
            new Voice(Wave.Saw, 200) { Hold = 0.1, Volume = 0.5 });

        var samples = Synth.Render(sound);

        Assert.That(samples.Max(sample => Math.Abs((int)sample)), Is.EqualTo(8192));
    }

    [Test]
    public void Render_NarrowSquare_HasNoOffset()
    {
        var samples = Synth.Render(new Sound(0.5, new Voice(Wave.Square, 440) { Duty = 0.25, Hold = 1 }));

        Assert.That(samples.Average(sample => (double)sample), Is.EqualTo(0).Within(100));
    }

    [Test]
    public void Render_EveryPitchedWave_CrossesZeroTwiceInEachPeriod()
    {
        using (Assert.EnterMultipleScope())
        {
            foreach (var wave in new[] { Wave.Square, Wave.Saw, Wave.Triangle, Wave.Sine })
            {
                var samples = Synth.Render(new Sound(0.5, new Voice(wave, 440) { Duty = 0.25, Hold = 1 }));

                var signs = samples.Where(sample => sample != 0).Select(Math.Sign).ToArray();
                var crossings = signs.Zip(signs.Skip(1)).Count(pair => pair.First != pair.Second);

                Assert.That(crossings, Is.InRange(878, 882), $"{wave} at 440 Hz for a second");
            }
        }
    }
}
