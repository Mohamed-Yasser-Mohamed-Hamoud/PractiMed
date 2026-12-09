using System.Text.RegularExpressions;

namespace PractiMed.Api.Services.Images;

/// <summary>
/// Uploads live in a folder outside the deployed content root (MonsterASP keeps a private/ folder
/// next to wwwroot that deployments do not touch). Files are never served as static content: the API
/// hands them out by key, so a stray file in the folder is not reachable from the web.
/// </summary>
public sealed class FileSystemImageStore : IProviderImageStore
{
    private static readonly Regex KeyPattern = new("^[0-9a-f]{32}\\.(jpg|png|webp)$", RegexOptions.Compiled);

    private readonly string _root;
    private readonly ILogger<FileSystemImageStore> _logger;

    public FileSystemImageStore(IConfiguration configuration, IWebHostEnvironment environment, ILogger<FileSystemImageStore> logger)
    {
        _logger = logger;
        var configured = configuration["Uploads:Root"];
        if (string.IsNullOrWhiteSpace(configured))
        {
            configured = Path.Combine("..", "private", "uploads");
        }

        _root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, configured));
    }

    public string Kind => "filesystem";

    public string Root => _root;

    public async Task<ImageStoreHealth> ProbeAsync(CancellationToken ct = default)
    {
        var probePath = Path.Combine(_root, $"probe-{Guid.NewGuid():N}.tmp");
        try
        {
            Directory.CreateDirectory(_root);
            await File.WriteAllTextAsync(probePath, "probe", ct);
            var readBack = await File.ReadAllTextAsync(probePath, ct);
            File.Delete(probePath);
            var healthy = readBack == "probe";
            var detail = healthy
                ? $"upload root {_root} is writable"
                : $"upload root {_root} accepted a write but returned different content";
            _logger.Log(healthy ? LogLevel.Information : LogLevel.Error, "Image store probe: {Detail}", detail);
            return new ImageStoreHealth(healthy, detail);
        }
        catch (Exception ex)
        {
            TryDelete(probePath);
            var detail = $"upload root {_root} is not writable: {ex.GetType().Name}: {ex.Message}";
            _logger.LogError(ex, "Image store probe failed: {Detail}", detail);
            return new ImageStoreHealth(false, detail);
        }
    }

    public async Task<string> SaveAsync(Stream content, string contentType, CancellationToken ct = default)
    {
        var extension = contentType switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => throw new ArgumentOutOfRangeException(nameof(contentType), contentType, "unsupported image type")
        };

        Directory.CreateDirectory(_root);
        var key = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(_root, key);

        await using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await content.CopyToAsync(target, ct);
        }

        return key;
    }

    public Task<StoredImageContent?> OpenAsync(string key, CancellationToken ct = default)
    {
        if (!IsWellFormed(key))
        {
            return Task.FromResult<StoredImageContent?>(null);
        }

        var path = Path.Combine(_root, key);
        if (!File.Exists(path))
        {
            return Task.FromResult<StoredImageContent?>(null);
        }

        var contentType = Path.GetExtension(key) switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult<StoredImageContent?>(new StoredImageContent(stream, contentType));
    }

    public Task<bool> DeleteAsync(string key, CancellationToken ct = default)
    {
        if (!IsWellFormed(key))
        {
            return Task.FromResult(false);
        }

        var path = Path.Combine(_root, key);
        if (!File.Exists(path))
        {
            return Task.FromResult(false);
        }

        File.Delete(path);
        return Task.FromResult(true);
    }

    /// <summary>Only keys this store generated are ever joined onto the root, so ../ cannot escape it.</summary>
    public static bool IsWellFormed(string? key) => key is not null && KeyPattern.IsMatch(key);

    private void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not remove probe file {Path}", path);
        }
    }
}
