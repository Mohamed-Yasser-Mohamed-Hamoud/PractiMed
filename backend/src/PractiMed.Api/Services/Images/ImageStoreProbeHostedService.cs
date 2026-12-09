namespace PractiMed.Api.Services.Images;

/// <summary>
/// Writes and deletes a probe file once at startup so a host where the upload folder is not writable
/// says so in the log instead of failing silently on the first user upload. The result is also kept
/// on <see cref="ImageStoreStatus"/> and returned by the upload endpoint.
/// </summary>
public sealed class ImageStoreProbeHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ImageStoreStatus _status;
    private readonly ILogger<ImageStoreProbeHostedService> _logger;

    public ImageStoreProbeHostedService(
        IServiceScopeFactory scopes,
        ImageStoreStatus status,
        ILogger<ImageStoreProbeHostedService> logger)
    {
        _scopes = scopes;
        _status = status;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopes.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IProviderImageStore>();
        var health = await store.ProbeAsync(cancellationToken);
        _status.Record(store.Kind, health);

        if (health.IsWritable)
        {
            _logger.LogInformation("Image storage ready ({Kind}): {Detail}", store.Kind, health.Detail);
        }
        else
        {
            _logger.LogError("Image storage NOT writable ({Kind}): {Detail}", store.Kind, health.Detail);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>Singleton holder for the last probe result.</summary>
public sealed class ImageStoreStatus
{
    private volatile ImageStoreHealth? _health;
    private string _kind = "unknown";

    public void Record(string kind, ImageStoreHealth health)
    {
        _kind = kind;
        _health = health;
    }

    public (string Kind, ImageStoreHealth? Health) Snapshot() => (_kind, _health);
}
