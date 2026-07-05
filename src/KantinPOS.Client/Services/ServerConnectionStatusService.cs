namespace KantinPOS.Client.Services;
public enum ServerConnectionState { ServerAvailable, ServerUnavailable, Reconnecting }
public sealed class ServerConnectionStatusService(HttpClient httpClient)
{
    public async Task<ServerConnectionState> CheckAsync(CancellationToken cancellationToken)
    {
        try { using var r = await httpClient.GetAsync("/health", cancellationToken); return r.IsSuccessStatusCode ? ServerConnectionState.ServerAvailable : ServerConnectionState.ServerUnavailable; }
        catch (OperationCanceledException) { throw; } catch { return ServerConnectionState.ServerUnavailable; }
    }
}
