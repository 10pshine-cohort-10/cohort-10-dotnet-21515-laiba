using System.Text;
using FluentAssertions;
using TaskManagement.Application.Images;
using TaskManagement.UnitTests.Common;

namespace TaskManagement.UnitTests.Application.Images;

public class ImageInspectorTests
{
    public static TheoryData<string, byte[], ImageFormat> ValidImages => new()
    {
        { "PNG", TestImages.Png(300, 200), ImageFormat.Png },
        { "JPEG", TestImages.Jpeg(300, 200), ImageFormat.Jpeg },
        { "WebP extended", TestImages.WebPExtended(300, 200), ImageFormat.WebP },
        { "WebP lossless", TestImages.WebPLossless(300, 200), ImageFormat.WebP },
        { "WebP lossy", TestImages.WebPLossy(300, 200), ImageFormat.WebP },
    };

    [Theory]
    [MemberData(nameof(ValidImages))]
    public void Inspect_ValidHeader_ReturnsFormatAndDimensions(string name, byte[] data, ImageFormat format)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(data);

        var info = ImageInspector.Inspect(data);

        info.Should().NotBeNull(name);
        info!.Format.Should().Be(format);
        info.Width.Should().Be(300);
        info.Height.Should().Be(200);
    }

    [Fact]
    public void Inspect_TextFileNamedAsImage_ReturnsNull()
    {
        var info = ImageInspector.Inspect(Encoding.UTF8.GetBytes("<svg onload=alert(1)></svg>"));

        info.Should().BeNull();
    }

    [Fact]
    public void Inspect_GifImage_ReturnsNull()
    {
        var info = ImageInspector.Inspect(Encoding.ASCII.GetBytes("GIF89a\u0001\u0000\u0001\u0000"));

        info.Should().BeNull();
    }

    [Fact]
    public void Inspect_TruncatedPng_ReturnsNull()
    {
        var info = ImageInspector.Inspect(TestImages.Png(300, 200).AsSpan(0, 20));

        info.Should().BeNull();
    }

    [Fact]
    public void Inspect_JpegWithoutFrameHeader_ReturnsNull()
    {
        var info = ImageInspector.Inspect(TestImages.Jpeg(300, 200).AsSpan(0, 22));

        info.Should().BeNull();
    }

    [Fact]
    public void Inspect_PngWithZeroWidth_ReturnsNull()
    {
        var info = ImageInspector.Inspect(TestImages.Png(0, 200));

        info.Should().BeNull();
    }

    [Fact]
    public void Inspect_Empty_ReturnsNull()
    {
        var info = ImageInspector.Inspect([]);

        info.Should().BeNull();
    }
}
