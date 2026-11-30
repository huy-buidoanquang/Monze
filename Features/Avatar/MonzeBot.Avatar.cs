using Mezon.Net.Core;
using Mezon.Net.Models;
using Mezon.Net.Sdk;
using Mezon.Net.Sdk.Commands;
using Microsoft.Extensions.Logging;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Ui;

namespace Monze;

public sealed partial class MonzeBot
{
    private async Task HandleAvatarAsync(
        ICommandContext context,
        CommandArguments args)
    {
        var clanId = context.Clan?.Id ?? 0;
        if (clanId <= 0)
        {
            await ReplyCommandAsync(context, MonzeMessageBuilder.Card(
                MonzeMessages.TitleMonze,
                MonzeMessages.UnknownClan,
                MonzeTone.Error));
            return;
        }

        if (!_commandRateLimiter.TryAcquire(
                clanId,
                context.Author.Id,
                MonzeCommandNames.Avatar,
                out var retryAfter))
        {
            await ReplyCommandAsync(context, MonzeMessageBuilder.Card(
                MonzeMessages.TitleRateLimited,
                MonzeMessages.RateLimited(retryAfter),
                MonzeTone.Warn));
            return;
        }

        if (args.Length > 0 && args[0].Equals(MonzeCommandNames.Help, StringComparison.OrdinalIgnoreCase))
        {
            var help = await _app.HandleMonzeAsync(
                clanId,
                context.Channel.Id,
                context.Author.Id,
                new CommandArguments(new[] { MonzeCommandNames.Help, MonzeCommandNames.Avatar }),
                context.CancellationToken);
            await ReplyCommandAsync(context, MonzeMessageBuilder.Card(help, _commandOptions));
            return;
        }

        try
        {
            var target = await ResolveAvatarTargetAsync(context, args);
            if (target is null)
            {
                await ReplyCommandAsync(context, MonzeMessageBuilder.Card(
                    MonzeMessages.TitleMonze,
                    MonzeMessages.AvatarNotFound,
                    MonzeTone.Warn));
                return;
            }

            if (string.IsNullOrWhiteSpace(target.AvatarUrl))
            {
                await ReplyCommandAsync(context, MonzeMessageBuilder.Card(
                    MonzeMessages.TitleMonze,
                    MonzeMessages.AvatarUnavailable,
                    MonzeTone.Warn));
                return;
            }

            await ReplyCommandAsync(context, MonzeMessageBuilder.Avatar(target));
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
        }
        catch (InvalidOperationException ex) when (ex.Message == MonzeMessages.AvatarReplyRequired)
        {
            await ReplyCommandAsync(context, MonzeMessageBuilder.Card(
                MonzeMessages.TitleMonze,
                ex.Message,
                MonzeTone.Warn));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Avatar command failed for clan {ClanId}.", clanId);
            await ReplyCommandAsync(context, MonzeMessageBuilder.Card(
                MonzeMessages.TitleMonze,
                MonzeMessages.TemporaryFailure,
                MonzeTone.Error));
        }
    }

    private async Task<MonzeAvatarTarget?> ResolveAvatarTargetAsync(
        ICommandContext context,
        CommandArguments args)
    {
        var clanId = context.Clan!.Id;
        if (args.Length == 0)
        {
            var selfLabel = FirstUserLabel(
                context.Message.SenderClanNick,
                context.Message.SenderDisplayName,
                context.Message.SenderUsername,
                context.Author.DisplayName,
                context.Author.Username);
            var selfAvatar = context.Message.SenderAvatar;
            if (string.IsNullOrWhiteSpace(selfAvatar))
            {
                var stored = await _userProfiles.GetByIdAsync(clanId, context.Author.Id, context.CancellationToken);
                if (stored is not null)
                {
                    selfLabel = FirstUserLabel(stored.ClanNick, stored.DisplayName, stored.Username, selfLabel);
                    selfAvatar = stored.AvatarUrl;
                }
            }

            await _userProfiles.UpsertAsync(
                clanId,
                context.Author.Id,
                context.Message.SenderClanNick,
                context.Message.SenderDisplayName ?? context.Author.DisplayName,
                context.Message.SenderUsername ?? context.Author.Username,
                selfAvatar,
                context.CancellationToken);
            return new MonzeAvatarTarget(context.Author.Id, selfLabel, selfAvatar);
        }

        if (args.Length == 2
            && args[0].Equals("reply", StringComparison.OrdinalIgnoreCase)
            && args[1].Equals("message", StringComparison.OrdinalIgnoreCase))
        {
            var replyRef = FindReplyReference(context);
            if (replyRef is null)
            {
                throw new InvalidOperationException(MonzeMessages.AvatarReplyRequired);
            }

            var senderId = replyRef.Value.MessageSenderId;
            var clanNick = replyRef.Value.MessageSenderClanNick;
            var displayName = replyRef.Value.MessageSenderDisplayName;
            var username = replyRef.Value.MessageSenderUsername;
            var avatar = replyRef.Value.MessageSenderAvatar;

            if (senderId <= 0 && _messages is not null)
            {
                var storedMsg = await _messages.TryGetMessageAsync(context.Channel.Id, replyRef.Value.MessageRefId, context.CancellationToken);
                if (storedMsg is not null)
                {
                    senderId = storedMsg.SenderId;
                }
            }

            if (senderId <= 0)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(avatar)
                || (string.IsNullOrWhiteSpace(clanNick) && string.IsNullOrWhiteSpace(displayName) && string.IsNullOrWhiteSpace(username)))
            {
                var profile = await _userProfiles.GetByIdAsync(clanId, senderId, context.CancellationToken);
                if (profile is not null)
                {
                    clanNick ??= profile.ClanNick;
                    displayName ??= profile.DisplayName;
                    username ??= profile.Username;
                    if (string.IsNullOrWhiteSpace(avatar))
                    {
                        avatar = profile.AvatarUrl;
                    }
                }
            }

            await _userProfiles.UpsertAsync(
                clanId,
                senderId,
                clanNick,
                displayName,
                username,
                avatar,
                context.CancellationToken);
            return new MonzeAvatarTarget(
                senderId,
                FirstUserLabel(clanNick, displayName, username),
                avatar);
        }

        if (args.Length != 1)
        {
            return null;
        }

        var mentionedUserId = TryGetSingleMentionedUserId(context);
        var handle = mentionedUserId is null ? args[0].Trim().TrimStart('@') : null;
        return await FindClanUserAsync(
            clanId,
            mentionedUserId,
            handle,
            context.CancellationToken);
    }

    private async Task<MonzeAvatarTarget?> FindClanUserAsync(
        long clanId,
        long? userId,
        string? username,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        UserProfileSnapshot? profile = null;
        if (userId is long requestedId && requestedId > 0)
        {
            if (await _userProfiles.IsActiveMemberAsync(clanId, requestedId, cancellationToken))
            {
                profile = await _userProfiles.GetByIdAsync(clanId, requestedId, cancellationToken);
            }
        }
        else if (!string.IsNullOrWhiteSpace(username))
        {
            profile = await _userProfiles.FindByHandleAsync(clanId, username, cancellationToken);
        }

        if (profile is null)
        {
            return null;
        }

        return new MonzeAvatarTarget(
            profile.UserId,
            FirstUserLabel(profile.ClanNick, profile.DisplayName, profile.Username),
            profile.AvatarUrl);
    }

    private static MessageRefResponse? FindReplyReference(ICommandContext context)
    {
        var references = context.Message.References;
        for (var i = 0; i < references.Count; i++)
        {
            if (references[i].RefType == 0 && references[i].MessageRefId > 0)
            {
                return references[i];
            }
        }

        return null;
    }

    private static string FirstUserLabel(params string?[] values)
    {
        for (var i = 0; i < values.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(values[i]))
            {
                return values[i]!.Trim().TrimStart('@');
            }
        }

        return MonzeMessages.MemberFallbackLabel;
    }
}
