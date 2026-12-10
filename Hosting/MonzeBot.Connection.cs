using System.Collections.Concurrent;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Mezon.Net.Core;
using Mezon.Net.Models;
using Mezon.Net.Sdk;
using Monze.Application;
using Monze.Domain;

namespace Monze;

public sealed partial class MonzeBot
{
    private async Task LoginWithRetryAsync(
        MezonClient client,
        CancellationToken cancellationToken)
    {
        var delay = _connectionRetryOptions.InitialDelay;
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                _logger.LogInformation(
                    "Mezon login attempt started. Transport={Transport}, Host={Host}, Port={Port}.",
                    client.Options.TransportType,
                    client.Options.Host,
                    client.Options.Port);
                if (await client.LoginAsync(cancellationToken))
                {
                    _logger.LogInformation(
                        "Mezon login and first socket connection completed. State={ConnectionState}.",
                        client.ConnectionState);
                    return;
                }

                _logger.LogWarning("Mezon bot login returned false; retrying in {RetryDelay}.", delay);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Mezon bot login failed; retrying in {RetryDelay}.", delay);
            }

            await Task.Delay(delay, _time, cancellationToken);
            delay = NextRetryDelay(delay);
        }

        throw new OperationCanceledException(cancellationToken);
    }

    private async Task RunStartupOperationWithRetryAsync(
        Func<Task> operation,
        string operationName,
        CancellationToken cancellationToken)
    {
        var delay = _connectionRetryOptions.InitialDelay;
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await operation();
                return;
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(
                    ex,
                    "Monze startup operation {Operation} failed; retrying in {RetryDelay}.",
                    operationName,
                    delay);
            }

            await Task.Delay(delay, _time, cancellationToken);
            delay = NextRetryDelay(delay);
        }

        throw new OperationCanceledException(cancellationToken);
    }

    private TimeSpan NextRetryDelay(TimeSpan current)
        => TimeSpan.FromTicks(Math.Min(
            _connectionRetryOptions.MaxDelay.Ticks,
            Math.Max(current.Ticks * 2, _connectionRetryOptions.InitialDelay.Ticks)));

    private Task RefreshClansAsync(
        MezonClient client,
        CancellationToken cancellationToken,
        bool joinKnownClans = true)
        => _clanRefresh.RunSerializedAsync(
            ct => RefreshClansCoreAsync(client, ct, joinKnownClans),
            cancellationToken);

    private async Task RefreshJoinedClanAsync(
        MezonClient client,
        long clanId,
        CancellationToken cancellationToken)
    {
        var discovered = await _clanRefresh.RefreshJoinedClanAsync(
            clanId,
            ct => RefreshClansCoreAsync(client, ct, joinKnownClans: false),
            IsKnownClan,
            cancellationToken).ConfigureAwait(false);
        if (!discovered)
        {
            _logger.LogWarning(
                "Clan {ClanId} is still absent from clan discovery after {Attempts} attempts.",
                clanId,
                ClanRefreshCoordinator.DefaultBotJoinMaxAttempts);
        }
    }

    private async Task EnsureClanKnownAsync(
        MezonClient client,
        long clanId,
        CancellationToken cancellationToken)
    {
        if (clanId <= 0 || IsKnownClan(clanId))
        {
            return;
        }

        try
        {
            var refreshed = await _clanRefresh.TryRefreshUnknownClanAsync(
                clanId,
                IsKnownClan,
                ct => RefreshClansCoreAsync(client, ct, joinKnownClans: false),
                cancellationToken).ConfigureAwait(false);
            if (refreshed && !IsKnownClan(clanId))
            {
                _logger.LogWarning(
                    "On-demand clan discovery refresh completed, but clan {ClanId} is still absent.",
                    clanId);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "On-demand clan discovery refresh failed for unknown clan {ClanId}.",
                clanId);
        }
    }

    private async Task RefreshClansCoreAsync(
        MezonClient client,
        CancellationToken cancellationToken,
        bool joinKnownClans = true)
    {
        var known = await _clans.ListClansAsync(cancellationToken);
        _logger.LogInformation("Refreshing Monze clan registry. StoredClans={StoredClans}.", known.Count);
        SetKnownClans(known);
        var joinedBeforeDiscovery = joinKnownClans
            ? await JoinClanBatchAsync(client, known, cancellationToken)
            : known.Select(static clan => clan.ClanId).ToHashSet();

        var listed = new List<ClanScanItem>();
        var listedIds = new HashSet<long>();
        var discoveryCapped = false;
        string? cursor = null;
        const int discoveryPageSize = 100;
        const int discoveryMaxPages = 100;
        for (var pageIndex = 0; pageIndex < discoveryMaxPages; pageIndex++)
        {
            var list = await client.ListClanDescsAsync(new ListClanDescParams(limit: discoveryPageSize, cursor: cursor));
            _logger.LogInformation("Mezon clan discovery response received. ListedClans={ListedClans}.", list.Clandesc.Count);
            if (list.Clandesc.Count == 0)
            {
                break;
            }

            var addedThisPage = 0;
            var maxClanId = 0L;
            for (var i = 0; i < list.Clandesc.Count; i++)
            {
                var desc = list.Clandesc[i];
                if (desc.ClanId > maxClanId)
                {
                    maxClanId = desc.ClanId;
                }

                if (!listedIds.Add(desc.ClanId))
                {
                    continue;
                }

                addedThisPage++;
                if (desc.WelcomeChannelId > 0)
                {
                    _welcomeChannelIds[desc.ClanId] = desc.WelcomeChannelId;
                }
                else
                {
                    _welcomeChannelIds.TryRemove(desc.ClanId, out _);
                }

                listed.Add(new ClanScanItem(desc.ClanId, desc.CreatorId));
            }

            if (list.Clandesc.Count < discoveryPageSize)
            {
                break;
            }

            if (addedThisPage == 0 || maxClanId <= 0)
            {
                // Unpatched mezon-api ignores limit and cursor (DEF-06) and repeats the same 100 clans.
                discoveryCapped = true;
                break;
            }

            cursor = maxClanId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (pageIndex == discoveryMaxPages - 1)
            {
                discoveryCapped = true;
            }
        }

        if (discoveryCapped)
        {
            _logger.LogWarning(
                "Mezon clan discovery returned the server's cap of {Cap} clans; clans beyond it are not discovered.",
                ClanDiscovery.AssumedClanCap);
        }

        var incomplete = ClanDiscovery.ListLooksIncomplete(discoveryCapped, listed.Count, known.Count);
        await _clans.MarkDiscoveryIncompleteAsync(incomplete, cancellationToken);
        foreach (var (item, disposition) in ClanDiscovery.Merge(known, listed))
        {
            await _clans.ApplyClanScanAsync(item, disposition, cancellationToken);
        }

        if (!incomplete)
        {
            await _clans.MarkMissingClansInactiveAsync(listedIds, cancellationToken);
        }

        SetKnownClans(await _clans.ListClansAsync(cancellationToken));
        var pendingJoins = ClanDiscovery.PendingJoins(_knownClans, joinedBeforeDiscovery);
        if (pendingJoins.Count > 0)
        {
            await JoinClanBatchAsync(client, pendingJoins, cancellationToken);
        }

        _logger.LogInformation("Monze clan registry refresh completed. ActiveOrKnownClans={KnownClans}.", _knownClans.Count);
    }

    private async Task OnClientConnectedAsync(MezonClient client)
    {
        _logger.LogInformation("Mezon socket connected; preparing clan rejoin. KnownClans={KnownClans}.", _knownClans.Count);
        _voiceOccupancy.Clear();
        _voiceChannelsByClan.Clear();
        _voiceClanByChannel.Clear();
        _voiceSnapshots.InvalidateAll();
        if (_knownClans.Count == 0)
        {
            return;
        }

        await JoinClanBatchAsync(client, _knownClans, _runtimeToken);
        _logger.LogInformation("Mezon clan rejoin completed. KnownClans={KnownClans}.", _knownClans.Count);
    }

    private async Task<IReadOnlySet<long>> JoinClanBatchAsync(
        MezonClient client,
        IReadOnlyList<KnownClan> clans,
        CancellationToken cancellationToken)
    {
        await _clanJoinGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var joined = new ConcurrentDictionary<long, byte>();
            await Parallel.ForEachAsync(
                clans,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = 16,
                    CancellationToken = cancellationToken
                },
                async (clan, reconnectCancellationToken) =>
                {
                    try
                    {
                        await client.JoinClanAsync(clan.ClanId, reconnectCancellationToken);
                        joined.TryAdd(clan.ClanId, 0);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogWarning(ex, "Could not join clan {ClanId}", clan.ClanId);
                    }
                });
            var result = new HashSet<long>(joined.Keys);
            await Parallel.ForEachAsync(
                result,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = 16,
                    CancellationToken = cancellationToken
                },
                (clanId, channelJoinCancellationToken) => new ValueTask(
                    JoinPrivateChannelsAsync(client, clanId, channelJoinCancellationToken)));
            _logger.LogInformation(
                "Mezon clan join batch completed. RequestedClans={RequestedClans}, JoinedClans={JoinedClans}.",
                clans.Count,
                result.Count);
            return result;
        }
        finally
        {
            _clanJoinGate.Release();
        }
    }

    internal static bool NeedsExplicitChannelJoin(long clanId, long channelId, int channelType, int channelPrivate)
        => clanId > 0
            && channelId > 0
            && channelType is not ((int)ChannelType.Dm or (int)ChannelType.Group)
            && (channelPrivate != 0 || channelType == (int)ChannelType.Thread);

    private async Task JoinPrivateChannelsAsync(
        MezonClient client,
        long clanId,
        CancellationToken cancellationToken)
    {
        if (!client.Clans.TryGet(clanId, out var clan))
        {
            return;
        }

        try
        {
            var list = await clan.LoadChannelsAsync(
                channelType: (int)ChannelType.Channel,
                options: new RequestOptions
                {
                    SocketSendTimeout = 5_000,
                    CancelToken = cancellationToken
                });
            var joinedCount = 0;
            for (var i = 0; i < list.Channeldesc.Count; i++)
            {
                var desc = list.Channeldesc[i];
                if (!NeedsExplicitChannelJoin(clanId, desc.ChannelId, desc.Type, desc.ChannelPrivate))
                {
                    continue;
                }

                if (await TryJoinChannelAsync(client, clanId, desc.ChannelId, cancellationToken))
                {
                    joinedCount++;
                }
            }

            if (joinedCount > 0)
            {
                _logger.LogInformation(
                    "Joined explicit private/thread channel streams for clan {ClanId}. JoinedChannels={JoinedChannels}.",
                    clanId,
                    joinedCount);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load channels to join private streams for clan {ClanId}.", clanId);
        }
    }

    private async Task<bool> TryJoinChannelAsync(
        MezonClient client,
        long clanId,
        long channelId,
        CancellationToken cancellationToken)
    {
        if (!client.Channels.TryGet(channelId, out var channel))
        {
            return false;
        }

        try
        {
            await channel.JoinAsync();
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Could not join channel stream {ChannelId} in clan {ClanId}.",
                channelId,
                clanId);
            return false;
        }
    }

    private Task OnClientDisconnectedAsync(Exception exception)
    {
        _voiceOccupancy.Clear();
        _voiceChannelsByClan.Clear();
        _voiceClanByChannel.Clear();
        _voiceSnapshots.InvalidateAll();
        MonzeMetrics.SocketDisconnects.Add(1);
        if (_runtimeToken.IsCancellationRequested || exception is OperationCanceledException)
        {
            _logger.LogInformation("Mezon socket disconnected during shutdown.");
        }
        else
        {
            _logger.LogWarning(exception, "Mezon socket disconnected; live voice occupancy was invalidated.");
        }

        return EnqueueMeetingContextResetAsync();
    }

    private Task OnClientLogAsync(Mezon.Net.Logging.LogMessage log)
    {
        var level = (_runtimeToken.IsCancellationRequested || log.Exception is OperationCanceledException)
            ? LogLevel.Debug
            : log.Level switch
            {
                Mezon.Net.Logging.LogLevel.Critical or Mezon.Net.Logging.LogLevel.Error or Mezon.Net.Logging.LogLevel.Warning => LogLevel.Warning,
                Mezon.Net.Logging.LogLevel.Information => LogLevel.Debug,
                _ => LogLevel.Trace
            };
        if (!_logger.IsEnabled(level))
        {
            return Task.CompletedTask;
        }

        var message = log.Message ?? string.Empty;
        var token = _configuration["Mezon:Token"];
        if (!string.IsNullOrEmpty(token) && message.Contains(token, StringComparison.Ordinal))
        {
            message = message.Replace(token, "[redacted]", StringComparison.Ordinal);
        }

        _logger.Log(
            level,
            "Mezon SDK [{SdkSource}] ({SdkLevel}): {SdkMessage}{SdkException}",
            log.Source,
            log.Level,
            message,
            log.Exception is null ? string.Empty : $" [{log.Exception.GetType().Name}]");
        return Task.CompletedTask;
    }

    private Task OnClientReconnectingAsync(Exception exception)
    {
        MonzeMetrics.SocketReconnects.Add(1);
        _logger.LogInformation(exception, "Mezon socket reconnecting; stored clan registry will be rejoined after connect.");
        return Task.CompletedTask;
    }

    internal static Task HandleReconnectStoppedAsync(
        Exception exception,
        CancellationToken stoppingToken,
        IHostApplicationLifetime? lifetime,
        ILogger logger,
        Action<int>? setExitCode = null)
    {
        if (stoppingToken.IsCancellationRequested)
        {
            return Task.CompletedTask;
        }

        logger.LogCritical(exception, "Mezon socket reconnection stopped permanently; shutting down for restart.");
        (setExitCode ?? (static code => Environment.ExitCode = code))(1);
        lifetime?.StopApplication();
        return Task.CompletedTask;
    }

    private void SetKnownClans(IReadOnlyList<KnownClan> clans)
    {
        var ids = new HashSet<long>(clans.Count);
        for (var i = 0; i < clans.Count; i++)
        {
            ids.Add(clans[i].ClanId);
        }

        _knownClans = clans;
        Volatile.Write(ref _knownClanIds, ids);
    }

    private bool IsKnownClan(long clanId)
        => Volatile.Read(ref _knownClanIds).Contains(clanId);
}

