using PakImages;
using Xunit;

namespace TheLichKing.Tests;

/// <summary>Checks the resizing that publishing applies to images before packing them.</summary>
public class PakImagesTests
{
    /// <summary>A written PNG reads back with the same pixels.</summary>
    [Fact]
    public void APngKeepsEveryPixel()
    {
        byte[] pixels = new byte[7 * 5 * 4];
        new Random(1).NextBytes(pixels);

        Image read = Png.Read(Png.Write(new Image(7, 5, pixels, [])));

        Assert.Equal((7, 5), (read.Width, read.Height));
        Assert.Equal(pixels, read.Rgba);
    }

    /// <summary>The shape is kept, and the colour of transparent pixels does not tint what is beside them.</summary>
    [Fact]
    public void ResizingKeepsTheShapeAndIgnoresHiddenColour()
    {
        // The left half is solid red; the right half is green that cannot be seen.
        byte[] pixels = new byte[40 * 20 * 4];
        for (int i = 0; i < pixels.Length; i += 4)
        {
            bool left = i / 4 % 40 < 20;
            pixels[i + (left ? 0 : 1)] = 255;
            pixels[i + 3] = left ? (byte)255 : (byte)0;
        }

        Image small = Resize.ToFit(new Image(40, 20, pixels, []), 10);

        Assert.Equal((10, 5), (small.Width, small.Height));
        for (int i = 0; i < small.Rgba.Length; i += 4)
            Assert.Equal(0, small.Rgba[i + 1]);
    }

    /// <summary>An image that already fits is not touched.</summary>
    [Fact]
    public void AnImageThatFitsIsLeftAlone()
    {
        var image = new Image(4, 4, new byte[64], []);

        Assert.Same(image, Resize.ToFit(image, 4));
    }
}
