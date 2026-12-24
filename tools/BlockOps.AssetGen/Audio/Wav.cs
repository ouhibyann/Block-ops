using System.Buffers.Binary;

namespace BlockOps.AssetGen.Audio;

/// <summary>Writes WAV files: PCM, 16-bit, mono, at <see cref="Synth.SampleRate"/> samples a second.</summary>
internal static class Wav
{
    private const int HeaderSize = 44;
    private const int FormatSize = 16;
    private const short Pcm = 1;
    private const short Channels = 1;
    private const short BitsPerSample = 16;
    private const short BytesPerFrame = Channels * BitsPerSample / 8;

    public static byte[] Encode(ReadOnlySpan<short> samples)
    {
        var dataSize = samples.Length * BytesPerFrame;
        var file = new byte[HeaderSize + dataSize];
        var span = file.AsSpan();
        "RIFF"u8.CopyTo(span);
        BinaryPrimitives.WriteInt32LittleEndian(span[4..], HeaderSize - 8 + dataSize);
        "WAVE"u8.CopyTo(span[8..]);
        "fmt "u8.CopyTo(span[12..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[16..], FormatSize);
        BinaryPrimitives.WriteInt16LittleEndian(span[20..], Pcm);
        BinaryPrimitives.WriteInt16LittleEndian(span[22..], Channels);
        BinaryPrimitives.WriteInt32LittleEndian(span[24..], Synth.SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(span[28..], Synth.SampleRate * BytesPerFrame);
        BinaryPrimitives.WriteInt16LittleEndian(span[32..], BytesPerFrame);
        BinaryPrimitives.WriteInt16LittleEndian(span[34..], BitsPerSample);
        "data"u8.CopyTo(span[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[40..], dataSize);
        for (var i = 0; i < samples.Length; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(span[(HeaderSize + (i * BytesPerFrame))..], samples[i]);
        }

        return file;
    }
}
