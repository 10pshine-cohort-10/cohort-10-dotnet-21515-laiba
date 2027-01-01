namespace TaskManagement.Application.Images;

/// <summary>
/// What an image file really is, read from its bytes rather than its name or declared type.
/// </summary>
public sealed class ImageInfo
{
    public ImageInfo(ImageFormat format, int width, int height)
    {
        Format = format;
        Width = width;
        Height = height;
    }

    public ImageFormat Format { get; }

    public int Width { get; }

    public int Height { get; }
}
