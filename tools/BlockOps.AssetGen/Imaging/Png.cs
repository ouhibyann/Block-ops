using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace BlockOps.AssetGen.Imaging;

/// <summary>
/// Reads and writes PNG files: 8-bit RGBA, not interlaced. Writing gives the same bytes for the same pixels with the
/// same zlib, which ships with the .NET runtime; reading takes any filter, so a file saved by another tool still reads.
/// </summary>
internal static class Png
{
    private const byte ColourTypeRgba = 6;
    private const int BytesPerPixel = 4;

    private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];

    public static byte[] Encode(Canvas canvas)
    {
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, canvas.Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), canvas.Height);
        header[8] = 8;
        header[9] = ColourTypeRgba;

        // Each row starts with its filter, 0 for none: the pixels are flat colours, which zlib packs well as they are.
        var rows = new byte[canvas.Height * ((canvas.Width * 4) + 1)];
        var at = 0;
        var pixels = canvas.Pixels;
        for (var row = 0; row < canvas.Height; row++)
        {
            rows[at++] = 0;
            foreach (var pixel in pixels.Slice(row * canvas.Width, canvas.Width))
            {
                rows[at++] = pixel.R;
                rows[at++] = pixel.G;
                rows[at++] = pixel.B;
                rows[at++] = pixel.A;
            }
        }

        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            zlib.Write(rows);
        }

        using var file = new MemoryStream();
        file.Write(Signature);
        WriteChunk(file, "IHDR", header);
        WriteChunk(file, "IDAT", compressed.ToArray());
        WriteChunk(file, "IEND", []);
        return file.ToArray();
    }

    public static Canvas Decode(ReadOnlySpan<byte> file)
    {
        if (file.Length < Signature.Length || !file[..Signature.Length].SequenceEqual(Signature))
        {
            throw new InvalidDataException("Not a PNG file.");
        }

        int width = 0, height = 0;
        using var data = new MemoryStream();
        var at = Signature.Length;
        while (true)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(file[at..]);
            var type = Encoding.ASCII.GetString(file.Slice(at + 4, 4));
            var body = file.Slice(at + 8, length);
            at += 12 + length;
            if (type == "IHDR")
            {
                width = BinaryPrimitives.ReadInt32BigEndian(body);
                height = BinaryPrimitives.ReadInt32BigEndian(body[4..]);
                if (body[8] != 8 || body[9] != ColourTypeRgba || body[12] != 0)
                {
                    throw new InvalidDataException("Only 8-bit RGBA PNG files without interlacing are read.");
                }
            }
            else if (type == "IDAT")
            {
                data.Write(body);
            }
            else if (type == "IEND")
            {
                break;
            }
        }

        data.Position = 0;
        using var zlib = new ZLibStream(data, CompressionMode.Decompress);
        using var rows = new MemoryStream();
        zlib.CopyTo(rows);
        return Unfilter(rows.GetBuffer().AsSpan(0, (int)rows.Length), width, height);
    }

    private static Canvas Unfilter(ReadOnlySpan<byte> rows, int width, int height)
    {
        var stride = width * BytesPerPixel;
        var canvas = new Canvas(width, height);
        var previous = new byte[stride];
        var current = new byte[stride];
        for (var row = 0; row < height; row++)
        {
            var line = rows.Slice(row * (stride + 1), stride + 1);
            var filter = line[0];
            for (var i = 0; i < stride; i++)
            {
                int left = i >= BytesPerPixel ? current[i - BytesPerPixel] : 0;
                int up = previous[i];
                int upLeft = i >= BytesPerPixel ? previous[i - BytesPerPixel] : 0;
                var predicted = filter switch
                {
                    0 => 0,
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => Paeth(left, up, upLeft),
                    _ => throw new InvalidDataException($"Unknown PNG filter {filter}."),
                };
                current[i] = (byte)(line[i + 1] + predicted);
            }

            for (var column = 0; column < width; column++)
            {
                var pixel = current.AsSpan(column * BytesPerPixel, BytesPerPixel);
                canvas[column, row] = new Rgba(pixel[0], pixel[1], pixel[2], pixel[3]);
            }

            (previous, current) = (current, previous);
        }

        return canvas;
    }

    private static int Paeth(int left, int up, int upLeft)
    {
        var estimate = left + up - upLeft;
        var toLeft = Math.Abs(estimate - left);
        var toUp = Math.Abs(estimate - up);
        var toUpLeft = Math.Abs(estimate - upLeft);
        return toLeft <= toUp && toLeft <= toUpLeft ? left : toUp <= toUpLeft ? up : upLeft;
    }

    private static void WriteChunk(Stream file, string type, ReadOnlySpan<byte> body)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, body.Length);
        file.Write(number);
        var typeBytes = Encoding.ASCII.GetBytes(type);
        file.Write(typeBytes);
        file.Write(body);
        BinaryPrimitives.WriteUInt32BigEndian(number, Crc32.Of(typeBytes, body));
        file.Write(number);
    }
}
