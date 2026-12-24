using BlockOps.AssetGen.Audio;

namespace BlockOps.AssetGen.Tests.Audio;

public class WavTests
{
    [Test]
    public void Encode_TwoSamples_WritesTheHeaderThenTheSamples()
    {
        var file = Wav.Encode([1, -2]);

        byte[] expected =
        [
            .. "RIFF"u8, 40, 0, 0, 0, .. "WAVE"u8,
            .. "fmt "u8, 16, 0, 0, 0, 1, 0, 1, 0, 0x44, 0xAC, 0, 0, 0x88, 0x58, 1, 0, 2, 0, 16, 0,
            .. "data"u8, 4, 0, 0, 0, 1, 0, 0xFE, 0xFF,
        ];
        Assert.That(file, Is.EqualTo(expected));
    }
}
