using System.Buffers.Binary;

namespace TaskManagement.Application.Images;

/// <summary>
/// Identifies PNG, JPEG and WebP images by their signature and reads their dimensions from the header.
/// Anything else, or a header that is cut short or malformed, is not an image as far as uploads go.
/// </summary>
public static class ImageInspector
{
    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static ImageInfo? Inspect(ReadOnlySpan<byte> data)
    {
        if (data.StartsWith(PngSignature))
        {
            return InspectPng(data);
        }

        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return InspectJpeg(data);
        }

        if (data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8))
        {
            return InspectWebP(data);
        }

        return null;
    }

    // Signature, then the IHDR chunk: length (4), "IHDR" (4), width (4) and height (4), big-endian.
    private static ImageInfo? InspectPng(ReadOnlySpan<byte> data)
    {
        if (data.Length < 24 || !data[12..16].SequenceEqual("IHDR"u8))
        {
            return null;
        }

        return Create(
            ImageFormat.Png,
            BinaryPrimitives.ReadInt32BigEndian(data[16..20]),
            BinaryPrimitives.ReadInt32BigEndian(data[20..24]));
    }

    // Walks the segments up to the first start-of-frame marker, which holds height and width.
    private static ImageInfo? InspectJpeg(ReadOnlySpan<byte> data)
    {
        var position = 2;
        while (position + 3 < data.Length)
        {
            if (data[position] != 0xFF)
            {
                return null;
            }

            var marker = data[position + 1];
            if (marker == 0xFF)
            {
                position++;
                continue;
            }

            // Markers without a length: restart markers and TEM.
            if (marker is >= 0xD0 and <= 0xD7 or 0x01)
            {
                position += 2;
                continue;
            }

            // End of image or start of scan before any frame header: no dimensions.
            if (marker is 0xD9 or 0xDA)
            {
                return null;
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(position + 2, 2));
            if (length < 2)
            {
                return null;
            }

            if (IsStartOfFrame(marker))
            {
                if (position + 9 > data.Length)
                {
                    return null;
                }

                return Create(
                    ImageFormat.Jpeg,
                    BinaryPrimitives.ReadUInt16BigEndian(data.Slice(position + 7, 2)),
                    BinaryPrimitives.ReadUInt16BigEndian(data.Slice(position + 5, 2)));
            }

            position += 2 + length;
        }

        return null;
    }

    // SOF0-SOF15, except DHT (C4), JPG (C8) and DAC (CC), which share the range.
    private static bool IsStartOfFrame(byte marker) =>
        marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC;

    private static ImageInfo? InspectWebP(ReadOnlySpan<byte> data)
    {
        if (data.Length < 30)
        {
            return null;
        }

        var chunk = data[12..16];

        // Lossy: a frame tag (3 bytes), the start code 9D 01 2A, then 14-bit width and height.
        if (chunk.SequenceEqual("VP8 "u8))
        {
            if (data[23] != 0x9D || data[24] != 0x01 || data[25] != 0x2A)
            {
                return null;
            }

            return Create(
                ImageFormat.WebP,
                BinaryPrimitives.ReadUInt16LittleEndian(data[26..28]) & 0x3FFF,
                BinaryPrimitives.ReadUInt16LittleEndian(data[28..30]) & 0x3FFF);
        }

        // Lossless: the signature byte 2F, then width - 1 and height - 1 in 14 bits each.
        if (chunk.SequenceEqual("VP8L"u8))
        {
            if (data[20] != 0x2F)
            {
                return null;
            }

            var bits = BinaryPrimitives.ReadUInt32LittleEndian(data[21..25]);
            return Create(ImageFormat.WebP, (int)(bits & 0x3FFF) + 1, (int)((bits >> 14) & 0x3FFF) + 1);
        }

        // Extended: canvas width - 1 and height - 1 in 24 bits each.
        if (chunk.SequenceEqual("VP8X"u8))
        {
            return Create(ImageFormat.WebP, ReadUInt24(data[24..27]) + 1, ReadUInt24(data[27..30]) + 1);
        }

        return null;
    }

    private static int ReadUInt24(ReadOnlySpan<byte> bytes) => bytes[0] | (bytes[1] << 8) | (bytes[2] << 16);

    private static ImageInfo? Create(ImageFormat format, int width, int height) =>
        width > 0 && height > 0 ? new ImageInfo(format, width, height) : null;
}
