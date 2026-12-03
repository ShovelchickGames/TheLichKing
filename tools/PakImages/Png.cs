using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace PakImages;

/// <summary>An image of 8-bit pixels, row by row from the top.</summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Rgba">Four bytes a pixel: red, green, blue and alpha, not premultiplied.</param>
/// <param name="ColorChunks">The PNG chunks that say what the colours mean, kept as they were.</param>
internal sealed record Image(int Width, int Height, byte[] Rgba, IReadOnlyList<(string Type, byte[] Data)> ColorChunks);

/// <summary>
/// Reads and writes the PNG files the game's art uses: 8 bits a channel, RGB or RGBA, not interlaced.
/// </summary>
internal static class Png
{
    private static ReadOnlySpan<byte> Signature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Reads a PNG.</summary>
    /// <param name="file">The whole file.</param>
    /// <returns>The image.</returns>
    /// <exception cref="InvalidDataException">It is not a PNG of a kind this reads.</exception>
    public static Image Read(byte[] file)
    {
        if (!file.AsSpan().StartsWith(Signature))
            throw new InvalidDataException("Not a PNG file.");

        int width = 0, height = 0, channels = 0;
        List<(string, byte[])> colors = [];
        using var packed = new MemoryStream();
        for (int at = Signature.Length; at + 12 <= file.Length;)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at));
            string type = Encoding.ASCII.GetString(file, at + 4, 4);
            ReadOnlySpan<byte> data = file.AsSpan(at + 8, length);
            if (type == "IHDR")
            {
                width = BinaryPrimitives.ReadInt32BigEndian(data);
                height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                channels = data[9] switch { 2 => 3, 6 => 4, _ => 0 };
                if (data[8] != 8 || channels == 0 || data[12] != 0)
                    throw new InvalidDataException("Only 8-bit RGB or RGBA PNGs without interlacing can be resized.");
            }
            else if (type == "IDAT")
            {
                packed.Write(data);
            }
            else if (type == "tRNS")
            {
                throw new InvalidDataException("A PNG with a transparent colour cannot be resized; save it as RGBA.");
            }
            else if (type is "sRGB" or "gAMA" or "cHRM" or "iCCP")
            {
                colors.Add((type, data.ToArray()));
            }

            at += length + 12;
        }

        if (width <= 0 || height <= 0)
            throw new InvalidDataException("The PNG has no size.");

        int stride = width * channels;
        byte[] filtered = new byte[(stride + 1) * height];
        packed.Position = 0;
        using (var inflate = new ZLibStream(packed, CompressionMode.Decompress))
            inflate.ReadExactly(filtered);

        byte[] pixels = new byte[stride * height];
        for (int y = 0; y < height; y++)
        {
            int filter = filtered[y * (stride + 1)];
            if (filter > 4)
                throw new InvalidDataException("The PNG uses an unknown filter.");

            for (int x = 0; x < stride; x++)
            {
                int i = y * stride + x;
                pixels[i] = (byte)(filtered[y * (stride + 1) + 1 + x] + Predict(filter, pixels, i, x, y, stride, channels));
            }
        }

        byte[] rgba = pixels;
        if (channels == 3)
        {
            rgba = new byte[width * height * 4];
            for (int p = 0; p < width * height; p++)
            {
                pixels.AsSpan(p * 3, 3).CopyTo(rgba.AsSpan(p * 4));
                rgba[p * 4 + 3] = 255;
            }
        }

        return new Image(width, height, rgba, colors);
    }

    /// <summary>Writes a PNG without loss, as small as the filters tried here make it.</summary>
    /// <param name="image">The image.</param>
    /// <returns>The whole file.</returns>
    public static byte[] Write(Image image)
    {
        bool opaque = true;
        for (int i = 3; i < image.Rgba.Length && opaque; i += 4)
            opaque = image.Rgba[i] == 255;

        int channels = opaque ? 3 : 4;
        byte[] pixels = image.Rgba;
        if (opaque)
        {
            pixels = new byte[image.Width * image.Height * 3];
            for (int p = 0; p < image.Width * image.Height; p++)
                image.Rgba.AsSpan(p * 4, 3).CopyTo(pixels.AsSpan(p * 3));
        }

        // Which filter compresses best depends on the picture, so each way is tried. -1 chooses row by row.
        byte[] smallest = Enumerable.Range(-1, 6).AsParallel()
            .Select(filter => Compress(Filter(pixels, image.Width * channels, image.Height, channels, filter)))
            .MinBy(data => data.Length)!;

        byte[] header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, image.Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), image.Height);
        header[8] = 8;
        header[9] = (byte)(opaque ? 2 : 6);

        using var file = new MemoryStream();
        file.Write(Signature);
        WriteChunk(file, "IHDR", header);
        foreach ((string type, byte[] data) in image.ColorChunks)
            WriteChunk(file, type, data);
        WriteChunk(file, "IDAT", smallest);
        WriteChunk(file, "IEND", []);
        return file.ToArray();
    }

    /// <summary>What a PNG filter expects a byte to be, from its neighbours to the left and above.</summary>
    private static int Predict(int filter, byte[] pixels, int i, int x, int y, int stride, int channels)
    {
        int left = x >= channels ? pixels[i - channels] : 0;
        int up = y > 0 ? pixels[i - stride] : 0;
        switch (filter)
        {
            case 1:
                return left;
            case 2:
                return up;
            case 3:
                return (left + up) / 2;
            case 4:
                int corner = x >= channels && y > 0 ? pixels[i - stride - channels] : 0;
                int guess = left + up - corner;
                int toLeft = Math.Abs(guess - left), toUp = Math.Abs(guess - up), toCorner = Math.Abs(guess - corner);
                return toLeft <= toUp && toLeft <= toCorner ? left : toUp <= toCorner ? up : corner;
            default:
                return 0;
        }
    }

    private static byte[] Filter(byte[] pixels, int stride, int height, int channels, int filter)
    {
        byte[] result = new byte[(stride + 1) * height];
        byte[] row = new byte[stride];
        for (int y = 0; y < height; y++)
        {
            Span<byte> target = result.AsSpan(y * (stride + 1), stride + 1);
            long best = long.MaxValue;
            for (int candidate = Math.Max(filter, 0); candidate <= (filter < 0 ? 4 : filter); candidate++)
            {
                long cost = 0;
                for (int x = 0; x < stride; x++)
                {
                    int i = y * stride + x;
                    row[x] = (byte)(pixels[i] - Predict(candidate, pixels, i, x, y, stride, channels));
                    cost += Math.Abs((int)(sbyte)row[x]);
                }

                if (cost < best)
                {
                    best = cost;
                    target[0] = (byte)candidate;
                    row.CopyTo(target[1..]);
                }
            }
        }

        return result;
    }

    private static byte[] Compress(byte[] data)
    {
        using var result = new MemoryStream();
        using (var deflate = new ZLibStream(result, CompressionLevel.SmallestSize, leaveOpen: true))
            deflate.Write(data);
        return result.ToArray();
    }

    private static void WriteChunk(Stream file, string type, byte[] data)
    {
        byte[] chunk = new byte[data.Length + 12];
        BinaryPrimitives.WriteInt32BigEndian(chunk, data.Length);
        Encoding.ASCII.GetBytes(type, chunk.AsSpan(4));
        data.CopyTo(chunk, 8);

        uint crc = uint.MaxValue;
        foreach (byte value in chunk.AsSpan(4, data.Length + 4))
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc >> 1) ^ (0xEDB88320 & (0 - (crc & 1)));
        }

        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(data.Length + 8), ~crc);
        file.Write(chunk);
    }
}
