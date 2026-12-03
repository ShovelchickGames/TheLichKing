namespace PakImages;

/// <summary>Makes an image smaller.</summary>
internal static class Resize
{
    private const int Lobes = 3;

    /// <summary>Shrinks an image so that neither side is longer than a limit, keeping its shape.</summary>
    /// <param name="image">The image.</param>
    /// <param name="maxPixels">The most pixels either side may have.</param>
    /// <returns>The smaller image, or the same one if it already fits.</returns>
    public static Image ToFit(Image image, int maxPixels)
    {
        int longest = Math.Max(image.Width, image.Height);
        if (longest <= maxPixels)
            return image;

        int width = Math.Max(1, (int)Math.Round((double)image.Width * maxPixels / longest));
        int height = Math.Max(1, (int)Math.Round((double)image.Height * maxPixels / longest));

        // Colour is weighted by alpha, so the colour of transparent pixels does not bleed into the edges.
        float[] source = new float[image.Rgba.Length];
        for (int i = 0; i < source.Length; i += 4)
        {
            float alpha = image.Rgba[i + 3] / 255f;
            source[i] = image.Rgba[i] * alpha;
            source[i + 1] = image.Rgba[i + 1] * alpha;
            source[i + 2] = image.Rgba[i + 2] * alpha;
            source[i + 3] = image.Rgba[i + 3];
        }

        // Across each row, then down each column.
        float[] narrow = new float[width * image.Height * 4];
        (int First, float[] Weights)[] across = Weights(image.Width, width);
        for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < width; x++)
                Blend(source, (y * image.Width + across[x].First) * 4, 4, across[x].Weights, narrow, (y * width + x) * 4);

        float[] small = new float[width * height * 4];
        (int First, float[] Weights)[] down = Weights(image.Height, height);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                Blend(narrow, (down[y].First * width + x) * 4, width * 4, down[y].Weights, small, (y * width + x) * 4);

        byte[] rgba = new byte[small.Length];
        for (int i = 0; i < rgba.Length; i += 4)
        {
            rgba[i + 3] = Byte(small[i + 3]);
            if (rgba[i + 3] == 0)
                continue;

            float scale = 255f / small[i + 3];
            rgba[i] = Byte(small[i] * scale);
            rgba[i + 1] = Byte(small[i + 1] * scale);
            rgba[i + 2] = Byte(small[i + 2] * scale);
        }

        return image with { Width = width, Height = height, Rgba = rgba };
    }

    private static byte Byte(float value) => (byte)Math.Clamp(MathF.Round(value), 0, 255);

    private static void Blend(float[] from, int start, int step, float[] weights, float[] to, int at)
    {
        for (int channel = 0; channel < 4; channel++)
        {
            float sum = 0;
            for (int i = 0; i < weights.Length; i++)
                sum += from[start + i * step + channel] * weights[i];
            to[at + channel] = sum;
        }
    }

    /// <summary>For each new pixel along one side, which old pixels make it and how much of each (Lanczos).</summary>
    private static (int First, float[] Weights)[] Weights(int from, int to)
    {
        double scale = (double)from / to;
        double reach = Lobes * Math.Max(scale, 1);
        var result = new (int, float[])[to];
        for (int i = 0; i < to; i++)
        {
            double center = (i + 0.5) * scale - 0.5;
            int first = Math.Max(0, (int)Math.Ceiling(center - reach));
            int last = Math.Min(from - 1, (int)Math.Floor(center + reach));
            double[] weights = new double[last - first + 1];
            for (int j = 0; j < weights.Length; j++)
            {
                double x = (first + j - center) / Math.Max(scale, 1);
                weights[j] = Sinc(x) * Sinc(x / Lobes);
            }

            double total = weights.Sum();
            result[i] = (first, [.. weights.Select(weight => (float)(weight / total))]);
        }

        return result;
    }

    private static double Sinc(double x) => x == 0 ? 1 : Math.Sin(Math.PI * x) / (Math.PI * x);
}
