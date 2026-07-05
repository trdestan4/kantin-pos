using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KantinPOS.Client.Services;

public enum ServerConnectionState { ServerAvailable, ServerUnavailable, Reconnecting }

public sealed record ServerConnectionOptions(TimeSpan CheckInterval, TimeSpan RequestTimeout)
{
    public static ServerConnectionOptions Default => new(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(2));
}

public sealed class ServerConnectionStatusService : IAsyncDisposable
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ServerConnectionStatusService> _logger;
    private readonly ServerConnectionOptions _options;
    private readonly SemaphoreSlim _checkLock = new(1, 1);
    private CancellationTokenSource? _monitorCts;
    private Task? _monitorTask;
    private ServerConnectionState _state = ServerConnectionState.Reconnecting;

    public ServerConnectionStatusService(
        HttpClient httpClient,
        ILogger<ServerConnectionStatusService> logger,
        IOptions<ServerConnectionOptions>? options = null)
    {
        _httpClient = httpClient;
        _logger = logger;
        _options = options?.Value ?? ServerConnectionOptions.Default;
    }

    public event EventHandler<ServerConnectionState>? StateChanged;
    public ServerConnectionState State => _state;

    public void Start()
    {
        if (_monitorTask is not null)
        {
            return;
        }

        _monitorCts = new CancellationTokenSource();
        _monitorTask = MonitorAsync(_monitorCts.Token);
    }

    public async Task StopAsync()
    {
        if (_monitorCts is null)
        {
            return;
        }

        await _monitorCts.CancelAsync();
        if (_monitorTask is not null)
        {
            try
            {
                await _monitorTask;
            }
            catch (OperationCanceledException)
            {
                // Expected during application shutdown.
            }
        }

        _monitorCts.Dispose();
        _monitorCts = null;
        _monitorTask = null;
    }

    public async Task<ServerConnectionState> CheckAsync(CancellationToken cancellationToken)
    {
        if (!await _checkLock.WaitAsync(0, cancellationToken))
        {
            return _state;
        }

        try
        {
            return await CheckCoreAsync(cancellationToken);
        }
        finally
        {
            _checkLock.Release();
        }
    }

    private async Task MonitorAsync(CancellationToken cancellationToken)
    {
        var first = true;
        while (!cancellationToken.IsCancellationRequested)
        {
            if (!first && _state == ServerConnectionState.ServerUnavailable)
            {
                SetState(ServerConnectionState.Reconnecting);
            }

            first = false;
            await CheckAsync(cancellationToken);
            await Task.Delay(_options.CheckInterval, cancellationToken);
        }
    }

    private async Task<ServerConnectionState> CheckCoreAsync(CancellationToken cancellationToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_options.RequestTimeout);

        try
        {
            using var response = await _httpClient.GetAsync("/health", timeoutCts.Token);
            var next = response.IsSuccessStatusCode
                ? ServerConnectionState.ServerAvailable
                : ServerConnectionState.ServerUnavailable;
            SetState(next);
            return next;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Health check timed out.");
            SetState(ServerConnectionState.ServerUnavailable);
            return _state;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Health check failed due to network error.");
            SetState(ServerConnectionState.ServerUnavailable);
            return _state;
        }
    }

    private void SetState(ServerConnectionState state)
    {
        if (_state == state)
        {
            return;
        }

        _state = state;
        _logger.LogInformation("Server connection state changed to {State}", state);
        StateChanged?.Invoke(this, state);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        _checkLock.Dispose();
    }
}
