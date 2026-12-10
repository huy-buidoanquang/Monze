using System.Text.Json;
using System.Threading.Channels;
using Mezon.Net.Core;
using Mezon.Net.Models;
using Mezon.Net.Sdk;
using Mezon.Net.Sdk.Agent;
using Mezon.Net.Sdk.Caching.Sqlite;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Domain;
using Monze.Ui;

namespace Monze;

public sealed partial class MonzeBot
{
    private async Task OnUserClanRemovedAsync(UserClanRemovedEventData evt)
    {
        if (evt.ClanId <= 0)
        {
            return;
        }

        var leftAt = _time.GetUtcNow();
        for (var i = 0; i < evt.UserIds.Count; i++)
        {
            await EnqueueWelcomeItemAsync(new WelcomeIngressItem(
                evt.ClanId,
                evt.UserIds[i],
                false,
                string.Empty,
                string.Empty,
                string.Empty,
                leftAt,
                WelcomeIngressKind.Left));
        }
    }

    private Task EnqueueWelcomeAsync(AddClanUserEventEventData evt)
    {
        var added = (AddClanUserEventResponse)evt;
        var joinedAt = _time.GetUtcNow();
        var item = new WelcomeIngressItem(
            added.ClanId,
            added.User.UserId,
            added.User.IsBot,
            added.User.Username,
            added.User.DisplayName,
            added.User.Avatar ?? string.Empty,
            joinedAt);
        _logger.LogInformation(
            "Welcome join event received and queued. IsBot={IsBot}.",
            item.IsBot);
        return EnqueueWelcomeItemAsync(item);
    }

    private Task OnOwnershipTransferredAsync()
    {
        _logger.LogInformation("Clan ownership transfer received and queued.");
        return EnqueueWelcomeItemAsync(new WelcomeIngressItem(
            0,
            0,
            false,
            string.Empty,
            string.Empty,
            string.Empty,
            _time.GetUtcNow(),
            WelcomeIngressKind.OwnershipTransferred));
    }

    private Task EnqueueWelcomeItemAsync(WelcomeIngressItem item)
    {
        if (_welcomeIngress.TryWrite(item.ClanId, item))
        {
            Interlocked.Increment(ref _welcomeIngressDepth);
            return Task.CompletedTask;
        }

        MonzeMetrics.WelcomeIngressBackpressure.Add(1);
        return WriteWelcomeAsync(item);
    }
    private async Task WriteWelcomeAsync(WelcomeIngressItem item)
    {
        Interlocked.Increment(ref _welcomePendingWriters);
        try
        {
            await _welcomeIngress.WriteAsync(item.ClanId, item);
            Interlocked.Increment(ref _welcomeIngressDepth);
        }
        catch (ChannelClosedException)
        {
        }
        finally
        {
            Interlocked.Decrement(ref _welcomePendingWriters);
        }
    }
    private const int WelcomePartitions = 8;

    /// <summary>One consumer per welcome lane; joins of one clan stay in order.</summary>
    private Task ConsumeWelcomeAsync(
        MezonClient client,
        CancellationToken cancellationToken)
    {
        var workers = new Task[_welcomeIngress.PartitionCount];
        for (var i = 0; i < workers.Length; i++)
        {
            workers[i] = ConsumeWelcomePartitionAsync(client, _welcomeIngress.GetReader(i), cancellationToken);
        }

        return Task.WhenAll(workers);
    }

    private async Task ConsumeWelcomePartitionAsync(
        MezonClient client,
        ChannelReader<WelcomeIngressItem> reader,
        CancellationToken cancellationToken)
    {
        await foreach (var item in reader.ReadAllAsync(cancellationToken))
        {
            Interlocked.Decrement(ref _welcomeIngressDepth);
            try
            {
                if (item.Kind == WelcomeIngressKind.OwnershipTransferred)
                {
                    _logger.LogInformation("A clan changed owner; refreshing the clan registry.");
                    await RefreshClansAsync(client, cancellationToken, joinKnownClans: false);
                    continue;
                }

                if (item.Kind == WelcomeIngressKind.Left)
                {
                    try
                    {
                        await _userProfiles.RecordMembersLeftAsync(
                            item.ClanId,
                            [item.UserId],
                            item.ReceivedAt,
                            cancellationToken);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Roster removal update failed for clan {ClanId}.", item.ClanId);
                    }

                    try
                    {
                        await _welcome.ReleaseWelcomeClaimAsync(
                            item.ClanId,
                            item.UserId,
                            cancellationToken);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Welcome delivery claim release failed for clan {ClanId}.", item.ClanId);
                    }

                    continue;
                }

                if (item.ClanId != 0 && item.UserId == client.BotId)
                {
                    // Monze itself was added to a clan: register it (and its owner) now
                    // rather than at the next start-up (CAND-25).
                    _logger.LogInformation("Monze was added to a clan; refreshing the clan registry.");
                    await RefreshJoinedClanAsync(client, item.ClanId, cancellationToken);
                    continue;
                }

                if (item.ClanId > 0 && item.UserId > 0)
                {
                    try
                    {
                        await _userProfiles.RecordMemberJoinedAsync(
                            item.ClanId,
                            item.UserId,
                            item.IsBot,
                            null,
                            item.DisplayName,
                            item.Username,
                            item.AvatarUrl,
                            item.ReceivedAt,
                            cancellationToken);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Roster join update failed for clan {ClanId}.", item.ClanId);
                    }
                }

                if (item.IsBot || item.ClanId == 0 || item.UserId == 0)
                {
                    _logger.LogDebug(
                        "Welcome event ignored. IsBot={IsBot}, HasClan={HasClan}, HasUser={HasUser}.",
                        item.IsBot,
                        item.ClanId != 0,
                        item.UserId != 0);
                    continue;
                }

                try
                {
                    await _app.ApplyOnJoinRoleRulesAsync(
                        item.ClanId,
                        item.UserId,
                        cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Automatic role-on-join processing failed for clan {ClanId}.", item.ClanId);
                }

                var settings = await GetWelcomeAsync(item.ClanId, cancellationToken);
                _logger.LogInformation(
                    "Welcome processing started. Enabled={Enabled} HasText={HasText} HasEmbed={HasEmbed}.",
                    settings?.Enabled == true,
                    !string.IsNullOrWhiteSpace(settings?.Text),
                    settings?.Embed is not null);
                if (settings is not { Enabled: true })
                {
                    _logger.LogInformation("Welcome event ignored because welcome is disabled or unconfigured.");
                    continue;
                }

                var channel = await ResolveWelcomeChannelAsync(
                    client,
                    item.ClanId,
                    cancellationToken);
                if (channel is null)
                {
                    _logger.LogWarning(
                        "Welcome event skipped because no public text channel is available for the clan.");
                    continue;
                }

                _logger.LogInformation("Welcome target channel resolved.");
                if (!await _welcome.TryClaimWelcomeAsync(
                        item.ClanId,
                        item.UserId,
                        cancellationToken))
                {
                    _logger.LogInformation("Welcome event ignored because delivery was already claimed.");
                    continue;
                }

                try
                {
                    var targets = await ResolveWelcomeTargetsAsync(
                        client,
                        item.ClanId,
                        item.UserId,
                        item.DisplayName,
                        item.Username,
                        settings,
                        cancellationToken);
                    var rendered = WelcomeMessageRenderer.Render(
                        settings,
                        item.UserId,
                        targets.NewUserLabel,
                        targets.Users,
                        targets.Roles,
                        targets.Channels);
                    var content = MessageFrameBudget.Fit(
                        rendered.Content,
                        MessageFrameBudget.ContentBytes - MessageFrameBudget.MentionBytes(rendered.Mentions),
                        out var textLength);
                    var ack = await channel.SendAsync(
                        content,
                        mentions: textLength is int length
                            ? rendered.Mentions.Where(mention => mention.E is not int end || end <= length).ToList()
                            : rendered.Mentions);
                    if (TryReadMessageId(ack) <= 0)
                    {
                        // SDK 1.6.2 answers a send the platform rejected with an
                        // empty ack instead of throwing (WF-01).
                        throw new InvalidOperationException("The platform rejected the welcome message.");
                    }

                    _logger.LogInformation(
                        "Welcome message sent to the resolved public text channel.");
                }
                catch
                {
                    // A transient send failure must not permanently suppress the
                    // welcome for this member. The next event/retry can claim it.
                    await _welcome.ReleaseWelcomeClaimAsync(
                        item.ClanId,
                        item.UserId,
                        cancellationToken);
                    throw;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Welcome worker failed.");
            }
        }
    }

    private async Task<Mezon.Net.Sdk.Entities.Channel?> ResolveWelcomeChannelAsync(
        MezonClient client,
        long clanId,
        CancellationToken cancellationToken)
    {
        if (_welcomeChannelIds.TryGetValue(clanId, out var configuredChannelId)
            && configuredChannelId > 0)
        {
            try
            {
                return await client.GetChannelAsync(configuredChannelId, cancellationToken);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                _welcomeChannelIds.TryRemove(clanId, out _);
            }
        }

        Mezon.Net.Sdk.Entities.Clan clan;
        if (!client.Clans.TryGet(clanId, out clan!))
        {
            clan = await client.GetClanAsync(clanId, cancellationToken);
        }

        if (clan.WelcomeChannelId > 0)
        {
            _welcomeChannelIds[clanId] = clan.WelcomeChannelId;
            try
            {
                return await client.GetChannelAsync(clan.WelcomeChannelId, cancellationToken);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                _welcomeChannelIds.TryRemove(clanId, out _);
            }
        }

        var channels = await clan.LoadChannelsAsync(
            channelType: (int)ChannelType.Channel,
            options: new RequestOptions { SocketSendTimeout = 5_000 });
        var fallback = SelectWelcomeFallbackChannel(channels);
        if (fallback.ChannelId == 0)
        {
            return null;
        }

        _welcomeChannelIds[clanId] = fallback.ChannelId;
        return await client.GetChannelAsync(fallback.ChannelId, cancellationToken);
    }

    private static ChannelDescriptionResponse SelectWelcomeFallbackChannel(
        ChannelDescListResponse channels)
    {
        ChannelDescriptionResponse firstPublicText = default;
        for (var i = 0; i < channels.Channeldesc.Count; i++)
        {
            var candidate = channels.Channeldesc[i];
            if (candidate.ChannelId == 0
                || candidate.Type != (int)ChannelType.Channel
                || candidate.ChannelPrivate != 0)
            {
                continue;
            }

            if (candidate.ChannelLabel.Equals(
                    "general",
                    StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }

            if (firstPublicText.ChannelId == 0)
            {
                firstPublicText = candidate;
            }
        }

        return firstPublicText;
    }

    private async Task<(Mezon.Net.Client.MessageContent Content, IReadOnlyList<MessageMentionParams> Mentions)> BuildWelcomePreviewAsync(
        MezonClient client,
        long clanId,
        long userId,
        string? displayName,
        string? username,
        CommandOutcome outcome,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(displayName) && string.IsNullOrWhiteSpace(username))
        {
            try
            {
                var profile = await _userProfiles.GetByIdAsync(clanId, userId, cancellationToken);
                if (profile is not null)
                {
                    displayName = FirstWelcomeLabel(profile.ClanNick, profile.DisplayName, profile.Username);
                }
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
            }
        }

        var previewSettings = new WelcomeSettings(
            true,
            outcome.WelcomeMessageText,
            0,
            outcome.WelcomeDraft);
        var targets = await ResolveWelcomeTargetsAsync(
            client,
            clanId,
            userId,
            displayName,
            username,
            previewSettings,
            cancellationToken);
        var rendered = WelcomeMessageRenderer.Render(
            previewSettings,
            userId,
            targets.NewUserLabel,
            targets.Users,
            targets.Roles,
            targets.Channels);
        var withButtons = MonzeMessageBuilder.WithWelcomePreviewButtons(
            rendered.Content,
            outcome.WelcomeDraftToken);
        var fitted = MessageFrameBudget.Fit(
            withButtons,
            MessageFrameBudget.ContentBytes - MessageFrameBudget.MentionBytes(rendered.Mentions),
            out var textLength);
        var mentions = textLength is int length
            ? rendered.Mentions.Where(mention => mention.E is not int end || end <= length).ToList()
            : rendered.Mentions;
        return (fitted, mentions);
    }

    private async Task<(
        IReadOnlyDictionary<string, (long Id, string Label)> Users,
        IReadOnlyDictionary<string, (long Id, string Label)> Roles,
        IReadOnlyDictionary<string, (long Id, string Label)> Channels,
        string NewUserLabel)> ResolveWelcomeTargetsAsync(
        MezonClient client,
        long clanId,
        long userId,
        string? displayName,
        string? username,
        WelcomeSettings settings,
        CancellationToken cancellationToken)
    {
        var users = new Dictionary<string, (long Id, string Label)>(StringComparer.OrdinalIgnoreCase);
        var roles = new Dictionary<string, (long Id, string Label)>(StringComparer.OrdinalIgnoreCase);
        var channels = new Dictionary<string, (long Id, string Label)>(StringComparer.OrdinalIgnoreCase);
        var newUserLabel = FirstWelcomeLabel(displayName, username);
        if (!WelcomeMessageRenderer.RequiresLookup(settings))
        {
            return (users, roles, channels, newUserLabel);
        }

        var userPlaceholders = WelcomeMessageRenderer.ExtractUserPlaceholders(settings);
        if (userPlaceholders.Count > 0)
        {
            try
            {
                var matchedProfiles = await _userProfiles.ListByHandlesAsync(
                    clanId,
                    userPlaceholders,
                    cancellationToken);
                for (var i = 0; i < matchedProfiles.Count; i++)
                {
                    var profile = matchedProfiles[i];
                    var label = FirstWelcomeLabel(
                        profile.ClanNick,
                        profile.DisplayName,
                        profile.Username);
                    if (profile.UserId == userId)
                    {
                        newUserLabel = label;
                    }

                    AddWelcomeTarget(users, profile.UserId, label);
                    AddWelcomeTarget(users, profile.UserId, profile.Username);
                    AddWelcomeTarget(users, profile.UserId, profile.DisplayName);
                    AddWelcomeTarget(users, profile.UserId, profile.ClanNick);
                }
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Welcome member lookup failed; user placeholders stay as plain text.");
            }
        }

        Mezon.Net.Sdk.Entities.Clan? clan = null;
        try
        {
            if (!client.Clans.TryGet(clanId, out clan!))
            {
                clan = await client.GetClanAsync(clanId, cancellationToken);
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Welcome clan lookup failed; role and channel placeholders stay as plain text.");
        }

        if (clan is not null)
        {
            try
            {
                var roleList = await clan.ListRolesAsync(
                    limit: 1000,
                    options: new RequestOptions { SocketSendTimeout = 5_000 });
                for (var i = 0; i < roleList.Roles.Roles.Count; i++)
                {
                    var role = roleList.Roles.Roles[i];
                    if (role.Id != 0 && role.Active != 0)
                    {
                        AddWelcomeTarget(roles, role.Id, role.Title);
                    }
                }
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Welcome role lookup failed; role placeholders stay as plain text.");
            }

            try
            {
                var channelList = await clan.LoadChannelsAsync(
                    channelType: (int)ChannelType.Channel,
                    options: new RequestOptions { SocketSendTimeout = 5_000 });
                for (var i = 0; i < channelList.Channeldesc.Count; i++)
                {
                    var channel = channelList.Channeldesc[i];
                    AddWelcomeTarget(channels, channel.ChannelId, channel.ChannelLabel);
                }
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Welcome channel lookup failed; channel placeholders stay as plain text.");
            }
        }

        AddWelcomeTarget(users, userId, newUserLabel);
        return (users, roles, channels, newUserLabel);
    }

    private static void AddWelcomeTarget(
        Dictionary<string, (long Id, string Label)> targets,
        long id,
        string? label)
    {
        if (id <= 0 || string.IsNullOrWhiteSpace(label))
        {
            return;
        }

        var normalized = label.Trim().TrimStart('@', '#');
        if (normalized.Length > 0)
        {
            targets.TryAdd(normalized, (id, normalized));
        }
    }

    private static string FirstWelcomeLabel(params string?[] values)
    {
        for (var i = 0; i < values.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(values[i]))
            {
                return values[i]!.Trim().TrimStart('@', '#');
            }
        }

        return MonzeMessages.MemberFallbackLabel;
    }
    private async Task<WelcomeSettings?> GetWelcomeAsync(
        long clanId,
        CancellationToken cancellationToken)
    {
        try
        {
            var cached = await _readModelCache.GetAsync(
                clanId,
                "welcome",
                "settings",
                cancellationToken);
            if (cached is { } entry)
            {
                // An empty payload is the versioned invalidation tombstone. It
                // must force an L3 read instead of being treated as a durable
                // "no settings" result; otherwise a just-saved welcome can be
                // invisible to the next join event until the tombstone expires.
                if (entry.Payload.Length > 0)
                {
                    var settings = JsonSerializer.Deserialize<WelcomeSettings>(entry.Payload);
                    if (settings is not null && settings.Version == entry.Version)
                    {
                        return settings;
                    }
                }
            }
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Redis is an optimization. Continue with PostgreSQL on cache errors.
        }

        var loaded = await _welcome.GetWelcomeAsync(clanId, cancellationToken);
        try
        {
            await _readModelCache.SetAsync(
                clanId,
                "welcome",
                "settings",
                new ReadModelCacheEntry(
                    loaded?.Version ?? 0,
                    loaded is null ? string.Empty : JsonSerializer.Serialize(loaded)),
                TimeSpan.FromMinutes(5),
                cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Redis is an optimization. Continue after a cache write failure.
        }

        return loaded;
    }
}
