using Mezon.Net.Sdk.Agent;

namespace Monze;

/// <summary>
/// Monze's Agent SSE connection: the SDK's AgentSseManager, which resumes
/// with Last-Event-ID and ends a half-open stream (DEF-08), started from the
/// cursor the previous run saved so a restart replays what it missed.
/// </summary>
internal sealed class AgentEventStream : IAsyncDisposable
{
    private readonly AgentSseManager _manager;
    private readonly AgentSseResumeState _state;

    public AgentEventStream(
        string baseUrl,
        long botId,
        string token,
        TimeSpan idleTimeout,
        Func<AgentSseSessionEvent, Task> onEvent,
        string? cursorPath = null)
    {
        _state = new AgentSseResumeState(cursorPath);
        _manager = new AgentSseManager(
            baseUrl,
            botId,
            token,
            httpClient: null,
            maxReconnectAttempts: 0,
            reconnectDelayMs: AgentSseManager.DefaultReconnectDelayMs,
            idleTimeout: idleTimeout,
            initialLastEventId: _state.SavedEventId);
        _manager.MessageReceived += onEvent;
    }

    public Task ConnectAsync(CancellationToken cancellationToken) => _manager.ConnectAsync(cancellationToken);

    /// <summary>Saves the resume cursor (<see cref="AgentSseResumeState.Save"/>): only once every event handed over was processed.</summary>
    public void SaveCursor(string eventId) => _state.Save(eventId);

    public ValueTask DisposeAsync() => _manager.DisposeAsync();
}
