namespace Lostshard.Protocol;

public sealed class PresenceChannel : IDisposable
{
    private readonly GameConnection connection;

    internal PresenceChannel(GameConnection connection) => this.connection = connection;

    // Presence frames are ordered. The client only issues a new frame after the previous reply.
    public async Task<PresenceUpdate> ExchangeAsync(PlayerPose pose, CombatIntent intent = CombatIntent.None,
        string text = "", CancellationToken token = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(Handshake.Timeout);
        return await PresenceWire.ExchangeFrameAsync(connection.Stream, pose, intent, text, timeout.Token);
    }

    public void Dispose() => connection.Dispose();
}
