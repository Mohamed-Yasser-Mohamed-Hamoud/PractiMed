namespace PractiMed.Api.Services.Images;

/// <summary>
/// Where uploaded provider images live. Two implementations ship: the filesystem folder outside the
/// deployed content root (default) and the database (fallback). Which one runs is a configuration
/// choice, so the host can be flipped without a rebuild.
/// </summary>
public interface IProviderImageStore
{
    /// <summary>Name shown in logs and in the upload error, e.g. "filesystem" or "database".</summary>
    string Kind { get; }

    /// <summary>Writes and deletes a probe file so an unwritable root is caught before a user hits it.</summary>
    Task<ImageStoreHealth> ProbeAsync(CancellationToken ct = default);

    /// <summary>Stores one image and returns its key. The caller owns the returned key.</summary>
    Task<string> SaveAsync(Stream content, string contentType, CancellationToken ct = default);

    Task<StoredImageContent?> OpenAsync(string key, CancellationToken ct = default);

    Task<bool> DeleteAsync(string key, CancellationToken ct = default);
}

public sealed record ImageStoreHealth(bool IsWritable, string Detail);

public sealed record StoredImageContent(Stream Content, string ContentType);

/// <summary>The one place that decides which uploads are acceptable.</summary>
public static class ImageRules
{
    public const long MaxBytesPerImage = 5 * 1024 * 1024;
    public const int MaxFacilityImages = 10;
    public const int MaxEquipmentImages = 5;
    public const int MaxTrainingImages = 5;

    /// <summary>Largest accepted side, in pixels.</summary>
    public const int MaxSidePixels = 8000;

    /// <summary>Largest accepted pixel count, so a small file cannot claim a wall-sized canvas.</summary>
    public const long MaxPixels = 40_000_000;

    /// <summary>How much of the start of a file is inspected. JPEG frame headers sit well inside this.</summary>
    public const int HeaderBytesToInspect = 64 * 1024;

    /// <summary>
    /// Identifies the image by its own leading bytes rather than the browser's claim, and returns the
    /// canonical content type and file extension. Managed code only: the host has no native image
    /// libraries, so nothing here decodes or re-encodes pixels.
    /// </summary>
    public static bool TryIdentify(ReadOnlySpan<byte> header, out string contentType, out string extension)
    {
        contentType = string.Empty;
        extension = string.Empty;

        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            contentType = "image/jpeg";
            extension = ".jpg";
            return true;
        }

        if (header.Length >= 8
            && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
            && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
        {
            contentType = "image/png";
            extension = ".png";
            return true;
        }

        if (header.Length >= 12
            && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
            && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
        {
            contentType = "image/webp";
            extension = ".webp";
            return true;
        }

        return false;
    }

    /// <summary>
    /// Reads the pixel size from the container header only. No pixels are decoded, so this is cheap
    /// and safe on a 256 MB host; it exists to refuse absurd canvases before they are stored.
    /// </summary>
    public static bool TryReadDimensions(ReadOnlySpan<byte> data, string contentType, out int width, out int height)
    {
        width = 0;
        height = 0;
        return contentType switch
        {
            "image/png" => TryReadPng(data, out width, out height),
            "image/jpeg" => TryReadJpeg(data, out width, out height),
            "image/webp" => TryReadWebP(data, out width, out height),
            _ => false
        };
    }

    /// <summary>True when the pixel size is acceptable; the reason is Arabic and shown to the provider.</summary>
    public static bool IsAcceptableSize(int width, int height, out string? reason)
    {
        reason = null;
        if (width <= 0 || height <= 0)
        {
            reason = "تعذّر قراءة أبعاد الصورة. تأكد أن الملف صورة صحيحة.";
            return false;
        }

        if (width > MaxSidePixels || height > MaxSidePixels)
        {
            reason = $"أبعاد الصورة كبيرة جداً. الحد الأقصى {MaxSidePixels} بكسل في كل اتجاه.";
            return false;
        }

        if ((long)width * height > MaxPixels)
        {
            reason = "عدد بكسلات الصورة أكبر من الحد المسموح (٤٠ ميجابكسل).";
            return false;
        }

        return true;
    }

    private static bool TryReadPng(ReadOnlySpan<byte> data, out int width, out int height)
    {
        width = 0;
        height = 0;
        if (data.Length < 24 || data[12] != (byte)'I' || data[13] != (byte)'H' || data[14] != (byte)'D' || data[15] != (byte)'R')
        {
            return false;
        }

        width = (int)ReadUInt32BigEndian(data.Slice(16, 4));
        height = (int)ReadUInt32BigEndian(data.Slice(20, 4));
        return width > 0 && height > 0;
    }

    private static bool TryReadJpeg(ReadOnlySpan<byte> data, out int width, out int height)
    {
        width = 0;
        height = 0;
        var offset = 2; // past SOI

        while (offset + 9 < data.Length)
        {
            if (data[offset] != 0xFF)
            {
                offset++;
                continue;
            }

            var marker = data[offset + 1];
            if (marker == 0xFF)
            {
                offset++;
                continue;
            }

            // Standalone markers carry no length.
            if (marker is 0x01 or 0xD8 or 0xD9 || (marker >= 0xD0 && marker <= 0xD7))
            {
                offset += 2;
                continue;
            }

            var segmentLength = (data[offset + 2] << 8) | data[offset + 3];
            if (segmentLength < 2)
            {
                return false;
            }

            // SOF0..SOF15 except DHT (C4), JPG (C8) and DAC (CC) carry the frame size.
            var isStartOfFrame = marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC;
            if (isStartOfFrame)
            {
                height = (data[offset + 5] << 8) | data[offset + 6];
                width = (data[offset + 7] << 8) | data[offset + 8];
                return width > 0 && height > 0;
            }

            offset += 2 + segmentLength;
        }

        return false;
    }

    private static bool TryReadWebP(ReadOnlySpan<byte> data, out int width, out int height)
    {
        width = 0;
        height = 0;
        if (data.Length < 30)
        {
            return false;
        }

        var chunk = System.Text.Encoding.ASCII.GetString(data.Slice(12, 4).ToArray());
        switch (chunk)
        {
            case "VP8X":
                // Canvas size is stored minus one, three bytes little endian each.
                width = 1 + (data[24] | (data[25] << 8) | (data[26] << 16));
                height = 1 + (data[27] | (data[28] << 8) | (data[29] << 16));
                return true;

            case "VP8L":
                if (data[20] != 0x2F)
                {
                    return false;
                }

                var bits = (uint)(data[21] | (data[22] << 8) | (data[23] << 16) | (data[24] << 24));
                width = 1 + (int)(bits & 0x3FFF);
                height = 1 + (int)((bits >> 14) & 0x3FFF);
                return true;

            case "VP8 ":
                if (data[23] != 0x9D || data[24] != 0x01 || data[25] != 0x2A)
                {
                    return false;
                }

                width = (data[26] | (data[27] << 8)) & 0x3FFF;
                height = (data[28] | (data[29] << 8)) & 0x3FFF;
                return width > 0 && height > 0;

            default:
                return false;
        }
    }

    private static uint ReadUInt32BigEndian(ReadOnlySpan<byte> bytes) =>
        (uint)((bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3]);
}
