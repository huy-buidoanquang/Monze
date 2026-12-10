namespace Monze;

internal sealed class ClanRefreshCoordinator : IDisposable
{
    public const int DefaultBotJoinMaxAttempts = 4;
    public static readonly TimeSpan DefaultBotJoinRetryBase = TimeSpan.FromMilliseconds(250);
    public static readonly TimeSpan DefaultUnknownClanCooldown = TimeSpan.FromSeconds(15);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly TimeProvider _time;
    private readonly TimeSpan _unknownClanCooldown;
    private readonly TimeSpan _botJoinRetryBase;
    private readonly int _botJoinMaxAttempts;
    private long? _lastUnknownRefreshTimestamp;

    public ClanRefreshCoordinator(
        TimeProvider time,
        TimeSpan? unknownClanCooldown = null,
        TimeSpan? botJoinRetryBase = null,
        int botJoinMaxAttempts = DefaultBotJoinMaxAttempts)
    {
        _time = time;
        _unknownClanCooldown = unknownClanCooldown ?? DefaultUnknownClanCooldown;
        _botJoinRetryBase = botJoinRetryBase ?? DefaultBotJoinRetryBase;
        _botJoinMaxAttempts = Math.Max(1, botJoinMaxAttempts);
    }

    public async Task RunSerializedAsync(
        Func<CancellationToken, Task> refreshAsync,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await refreshAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> RefreshJoinedClanAsync(
        long clanId,
        Func<CancellationToken, Task> refreshAsync,
        Func<long, bool> isKnownClan,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= _botJoinMaxAttempts; attempt++)
        {
            if (attempt > 1 && isKnownClan(clanId))
            {
                return true;
            }

            await RunSerializedAsync(refreshAsync, cancellationToken).ConfigureAwait(false);
            if (isKnownClan(clanId))
            {
                return true;
            }

            if (attempt < _botJoinMaxAttempts)
            {
                var delay = TimeSpan.FromTicks(_botJoinRetryBase.Ticks << (attempt - 1));
                await Task.Delay(delay, _time, cancellationToken).ConfigureAwait(false);
            }
        }

        return isKnownClan(clanId);
    }

    public async Task<bool> TryRefreshUnknownClanAsync(
        long clanId,
        Func<long, bool> isKnownClan,
        Func<CancellationToken, Task> refreshAsync,
        CancellationToken cancellationToken)
    {
        if (clanId <= 0 || isKnownClan(clanId))
        {
            return false;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (isKnownClan(clanId))
            {
                return false;
            }

            var now = _time.GetTimestamp();
            if (_lastUnknownRefreshTimestamp is long last
                && _time.GetElapsedTime(last, now) < _unknownClanCooldown)
            {
                return false;
            }

            _lastUnknownRefreshTimestamp = now;
            await refreshAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();
}
