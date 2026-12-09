using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.Entities;

namespace PractiMed.Api.Services.Images;

/// <summary>
/// Fallback image store used when the host's private folder turns out not to be writable. Same
/// interface as the filesystem store, so flipping Uploads:Store to "Database" needs no rebuild.
/// </summary>
public sealed class DatabaseImageStore : IProviderImageStore
{
    private readonly PractiMedDbContext _db;

    public DatabaseImageStore(PractiMedDbContext db) => _db = db;

    public string Kind => "database";

    public async Task<ImageStoreHealth> ProbeAsync(CancellationToken ct = default)
    {
        var key = $"probe-{Guid.NewGuid():N}";
        try
        {
            _db.StoredImages.Add(new StoredImage
            {
                Key = key,
                ContentType = "text/plain",
                ByteSize = 5,
                Bytes = "probe"u8.ToArray()
            });
            await _db.SaveChangesAsync(ct);
            var stored = await _db.StoredImages.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key, ct);
            _db.StoredImages.RemoveRange(_db.StoredImages.Where(s => s.Key == key));
            await _db.SaveChangesAsync(ct);
            var healthy = stored is not null && stored.ByteSize == 5;
            return new ImageStoreHealth(healthy, healthy
                ? "StoredImages accepts and returns a probe row"
                : "StoredImages did not return the probe row it stored");
        }
        catch (Exception ex)
        {
            return new ImageStoreHealth(false, $"StoredImages probe failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    public async Task<string> SaveAsync(Stream content, string contentType, CancellationToken ct = default)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        var extension = contentType switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => throw new ArgumentOutOfRangeException(nameof(contentType), contentType, "unsupported image type")
        };

        var key = $"{Guid.NewGuid():N}{extension}";
        _db.StoredImages.Add(new StoredImage
        {
            Key = key,
            ContentType = contentType,
            ByteSize = (int)buffer.Length,
            Bytes = buffer.ToArray()
        });
        await _db.SaveChangesAsync(ct);
        return key;
    }

    public async Task<StoredImageContent?> OpenAsync(string key, CancellationToken ct = default)
    {
        var row = await _db.StoredImages.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key, ct);
        return row is null ? null : new StoredImageContent(new MemoryStream(row.Bytes), row.ContentType);
    }

    public async Task<bool> DeleteAsync(string key, CancellationToken ct = default)
    {
        var row = await _db.StoredImages.FirstOrDefaultAsync(s => s.Key == key, ct);
        if (row is null)
        {
            return false;
        }

        _db.StoredImages.Remove(row);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
