namespace Monze;

/// <summary>
/// The Agent SSE resume cursor on disk. The first connect after a restart
/// resumes after the saved id, so events published while no instance was
/// subscribed are replayed (DEF-08); the SDK drops a saved value that could
/// not have come from an id: field.
/// </summary>
internal sealed class AgentSseResumeState
{
    private readonly string? _cursorPath;
    private string? _saved;

    public AgentSseResumeState(string? cursorPath = null)
    {
        _cursorPath = cursorPath;
        _saved = SavedEventId = cursorPath is null ? null : TryRead(cursorPath);
    }

    /// <summary>The id the previous run saved, if any.</summary>
    public string? SavedEventId { get; }

    /// <summary>
    /// Writes <paramref name="eventId"/> to the cursor file. Pass the id of an
    /// event Monze has finished with, every event before it included, so a
    /// saved id never skips one. One caller at a time.
    /// </summary>
    public void Save(string eventId)
    {
        if (_cursorPath is null || eventId == _saved)
        {
            return;
        }

        var temporary = _cursorPath + ".tmp";
        File.WriteAllText(temporary, eventId);
        File.Move(temporary, _cursorPath, overwrite: true);
        _saved = eventId;
    }

    private static string? TryRead(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path).Trim() : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
