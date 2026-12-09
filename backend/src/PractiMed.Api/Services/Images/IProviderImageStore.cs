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
}
