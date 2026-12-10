using System.Security.Cryptography;
using System.Text.Json;
using Mezon.Net.Client;
using Mezon.Net.Core;
using Mezon.Net.Models;
using Mezon.Net.Sdk;
using Mezon.Net.Sdk.Commands;
using Mezon.Net.Sdk.Interactions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Ui;
using SdkMezonClient = Mezon.Net.Sdk.MezonClient;

namespace Monze;

public sealed partial class MonzeBot
{
    private async Task DispatchButtonInteractionAsync(
        SdkMezonClient client,
        InteractionRouter router,
        MessageButtonClickedEventData evt,
        CancellationToken cancellationToken)
    {
        var response = (MessageButtonClickedResponse)evt;
        _logger.LogDebug(
            "Button interaction event received. Channel={ChannelId}, Message={MessageId}, User={UserId}, CustomId={CustomId}.",
            response.ChannelId,
            response.MessageId,
            response.UserId,
            response.ButtonId);

        try
        {
            await HydrateInteractionChannelAsync(client, response.ChannelId).ConfigureAwait(false);
            if (client.Channels.TryGet(response.ChannelId, out var channel) && channel.ClanId > 0)
            {
                await EnsureClanKnownAsync(client, channel.ClanId, cancellationToken).ConfigureAwait(false);
            }

            var result = await router.HandleButtonAsync(client, evt, cancellationToken).ConfigureAwait(false);
            _logger.LogDebug(
                "Button interaction dispatch completed. Channel={ChannelId}, Message={MessageId}, CustomId={CustomId}, Result={Result}.",
                response.ChannelId,
                response.MessageId,
                response.ButtonId,
                result);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                ex,
                "Button interaction dispatch failed. Channel={ChannelId}, Message={MessageId}, CustomId={CustomId}.",
                response.ChannelId,
                response.MessageId,
                response.ButtonId);
        }
    }

    private async Task DispatchSelectInteractionAsync(
        SdkMezonClient client,
        InteractionRouter router,
        DropdownBoxSelectedEventData evt,
        CancellationToken cancellationToken)
    {
        var response = (DropdownBoxSelectedResponse)evt;
        try
        {
            await HydrateInteractionChannelAsync(client, response.ChannelId).ConfigureAwait(false);
            if (client.Channels.TryGet(response.ChannelId, out var channel) && channel.ClanId > 0)
            {
                await EnsureClanKnownAsync(client, channel.ClanId, cancellationToken).ConfigureAwait(false);
            }

            var result = await router.HandleSelectAsync(client, evt, cancellationToken).ConfigureAwait(false);
            _logger.LogDebug(
                "Select interaction dispatch completed. Channel={ChannelId}, Message={MessageId}, SelectId={SelectId}, Result={Result}.",
                response.ChannelId,
                response.MessageId,
                response.SelectboxId,
                result);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                ex,
                "Select interaction dispatch failed. Channel={ChannelId}, Message={MessageId}, SelectId={SelectId}.",
                response.ChannelId,
                response.MessageId,
                response.SelectboxId);
        }
    }

    private async Task HydrateInteractionChannelAsync(SdkMezonClient client, long channelId)
    {
        if (client.Channels.TryGet(channelId, out var cached))
        {
            if (cached.ClanId > 0 || cached.Type != 0)
            {
                return;
            }

            client.Channels.Remove(channelId);
        }

        // The router otherwise inserts a clan-zero stub which also poisons
        // subsequent command replies. Fetch scope from Mezon before dispatch.
        await client.GetChannelAsync(channelId, _runtimeToken).ConfigureAwait(false);
    }

    private async Task<long> ReplyCommandAsync(
        ICommandContext context,
        MessageContent content,
        bool onlyRequester = false,
        IReadOnlyList<MessageMentionParams>? mentions = null)
    {
        content = mentions is { Count: > 0 }
            ? MessageFrameBudget.Fit(
                content,
                MessageFrameBudget.ContentBytes - MessageFrameBudget.MentionBytes(mentions),
                out _)
            : MessageFrameBudget.Fit(content);
        var isInteractive = HasInteractiveComponents(content);
        long requestedMessageId = 0;
        ChannelMessageAckResponse response;
        if (isInteractive || onlyRequester)
        {
            requestedMessageId = AllocateEphemeralMessageId(context.Message.Id);
            response = await context.Channel.SendEphemeralAsync(
                content,
                context.Author.Id,
                mentions: mentions,
                messageId: requestedMessageId);
        }
        else
        {
            response = await ReplyWithinFrameAsync(context, content);
        }

        var messageId = TryReadMessageId(response);
        if (isInteractive)
        {
            if (messageId <= 0)
            {
                messageId = requestedMessageId;
            }

            _logger.LogDebug(
                "Private interaction response tracked. Clan={ClanId}, Channel={ChannelId}, Message={MessageId}, User={UserId}.",
                context.Channel.ClanId,
                context.Channel.Id,
                messageId,
                context.Author.Id);
            RememberPrivateInteraction(
                context.Channel.ClanId,
                context.Channel.Id,
                messageId,
                context.Author.Id);
        }

        return messageId;
    }

    internal static long AllocateEphemeralMessageId(long anchorMessageId)
    {
        const long StepMask = (1L << 10) - 1;
        const long SequenceUnit = 1L << 22;
        const long SequenceMask = SequenceUnit - 1;
        if (anchorMessageId > 0 && (anchorMessageId & StepMask) == 0)
        {
            var nextSequenceStart = (anchorMessageId & ~SequenceMask) + SequenceUnit;
            var available = nextSequenceStart - anchorMessageId;
            if (available > 2)
            {
                var limit = (int)Math.Min(available - 1, 0x200000L);
                var candidate = (anchorMessageId + RandomNumberGenerator.GetInt32(1, limit)) | 1L;
                if (candidate < nextSequenceStart)
                {
                    return candidate;
                }
            }
        }

        const long FallbackBase = 2_200_000_000_000_000_000L;
        var high = (long)RandomNumberGenerator.GetInt32(0, int.MaxValue);
        var low = RandomNumberGenerator.GetInt32(1, 65536);
        return (FallbackBase + (high << 16) + low) | 1L;
    }

    private async Task<long> UpdateCommandAsync(
        ICommandContext context,
        long messageId,
        MessageContent content)
    {
        if (messageId <= 0)
        {
            return await ReplyCommandAsync(context, content);
        }

        await context.Channel.UpdateMessageAsync(messageId, MessageFrameBudget.Fit(content));
        return messageId;
    }

    private static Task<ChannelMessageAckResponse> ReplyWithinFrameAsync(
        ICommandContext context,
        MessageContent content)
    {
        var message = context.Message;
        var quotedBudget = MessageFrameBudget.ContentBytes
            - MessageFrameBudget.Bytes(content.ToJson())
            - MessageFrameBudget.Bytes(message.SenderUsername)
            - MessageFrameBudget.Bytes(message.SenderAvatar);
        var quoted = message.RawContent;
        if (MessageFrameBudget.Bytes(quoted) <= quotedBudget)
        {
            return context.ReplyAsync(content);
        }

        return context.Channel.SendAsync(
            content,
            references:
            [
                new MessageRefParams(
                    messageRefId: message.Id,
                    content: QuotedWithin(quoted, quotedBudget),
                    refType: 0,
                    messageSenderId: message.SenderId,
                    messageSenderUsername: message.SenderUsername,
                    messageSenderAvatar: message.SenderAvatar)
            ]);
    }

    private static string? QuotedWithin(string quoted, int maxBytes)
    {
        try
        {
            return maxBytes > 0 ? MessageFrameBudget.Fit(MessageContent.Parse(quoted), maxBytes).ToJson() : null;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private async Task<long> UpdatePrivateInteractionAsync(
        IInteractionContext context,
        MessageContent content,
        IReadOnlyList<MessageMentionParams>? mentions = null)
    {
        var messageId = context.Interaction.MessageId;
        if (messageId <= 0)
        {
            _logger.LogWarning(
                "Cannot update ephemeral interaction because the source message is unavailable. Clan={ClanId}, Channel={ChannelId}.",
                context.Channel.ClanId,
                context.Channel.Id);
            return 0;
        }

        var fitted = mentions is { Count: > 0 }
            ? MessageFrameBudget.Fit(
                content,
                MessageFrameBudget.ContentBytes - MessageFrameBudget.MentionBytes(mentions),
                out _)
            : MessageFrameBudget.Fit(content);
        var response = mentions is { Count: > 0 }
            ? await context.Channel.UpdateEphemeralAsync(fitted, context.User.Id, messageId, mentions: mentions)
            : await context.UpdateEphemeralAsync(messageId, fitted);
        var updatedMessageId = TryReadMessageId(response);
        if (updatedMessageId <= 0)
        {
            updatedMessageId = messageId;
        }

        RememberPrivateInteraction(
            context.Channel.ClanId,
            context.Channel.Id,
            updatedMessageId,
            context.User.Id);
        return updatedMessageId;
    }

    private async Task DeletePrivateInteractionAsync(IInteractionContext context)
    {
        var messageId = context.Interaction.MessageId;
        if (messageId <= 0)
        {
            _logger.LogWarning(
                "Cannot delete ephemeral interaction because the source message is unavailable. Clan={ClanId}, Channel={ChannelId}.",
                context.Channel.ClanId,
                context.Channel.Id);
            return;
        }

        await context.DeleteEphemeralAsync(messageId);
        _policyCache.Remove(PrivateInteractionKey(
            context.Channel.ClanId,
            context.Channel.Id,
            messageId));
    }

    private Task<bool> EnsurePrivateInteractionAsync(IInteractionContext context)
    {
        // Only the exact ephemeral message the bot sent to its owner is
        // accepted. The click's user id is client-supplied (mezon-api forwards
        // MessageButtonClicked unchanged), so a binding by user alone would let
        // anyone act for a user who has any private interaction open.
        var messageId = context.Interaction.MessageId;
        var ownerId = 0L;
        var hasBinding = messageId > 0
            && _policyCache.TryGetValue(
                PrivateInteractionKey(context.Channel.ClanId, context.Channel.Id, messageId),
                out ownerId);

        var canHandle = hasBinding
            && ownerId > 0
            && ownerId == context.User.Id;
        if (canHandle)
        {
            return Task.FromResult(true);
        }

        _logger.LogDebug(
            "Private interaction rejected by binding. Clan={ClanId}, Channel={ChannelId}, Message={MessageId}, User={UserId}.",
            context.Channel.ClanId,
            context.Channel.Id,
            messageId,
            context.User.Id);

        return Task.FromResult(false);
    }

    private static long TryReadMessageId(ChannelMessageAckResponse response)
    {
        if (response.Equals(default(ChannelMessageAckResponse)))
        {
            return 0;
        }

        try
        {
            return response.MessageId;
        }
        catch (NullReferenceException)
        {
            // Keep the guard for a malformed non-default wrapper returned by
            // an older SDK build.
            return 0;
        }
    }

    private void RememberPrivateInteraction(long clanId, long channelId, long messageId, long userId)
    {
        if (userId <= 0)
        {
            return;
        }

        if (messageId <= 0)
        {
            _logger.LogWarning(
                "Private interaction cannot be bound because the send acknowledgement has no message id. Clan={ClanId}, Channel={ChannelId}.",
                clanId,
                channelId);
            return;
        }

        _policyCache.Set(
            PrivateInteractionKey(clanId, channelId, messageId),
            userId,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30),
                Size = 1
            });
    }

    private static string PrivateInteractionKey(long clanId, long channelId, long messageId)
        => $"monze:private-interaction:{clanId}:{channelId}:{messageId}";

    private static bool IsNotice(CommandOutcome outcome)
        => outcome.Tone is MonzeTone.Warn or MonzeTone.Error;

    internal static bool HasInteractiveComponents(MessageContent content)
    {
        if (content.Components is { Count: > 0 } rows)
        {
            for (var i = 0; i < rows.Count; i++)
            {
                var components = rows[i].Components;
                for (var j = 0; j < components.Count; j++)
                {
                    if (IsInteractive(components[j]))
                    {
                        return true;
                    }
                }
            }
        }

        if (content.Embeds is not { Count: > 0 } embeds)
        {
            return false;
        }

        for (var i = 0; i < embeds.Count; i++)
        {
            var fields = embeds[i].Fields;
            if (fields is null)
            {
                continue;
            }

            for (var j = 0; j < fields.Count; j++)
            {
                var field = fields[j];
                if (field.Input is not null && IsInteractive(field.Input))
                {
                    return true;
                }

                if (field.Buttons is not { Count: > 0 } buttons)
                {
                    continue;
                }

                for (var k = 0; k < buttons.Count; k++)
                {
                    if (IsInteractive(buttons[k]))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    internal static bool IsInteractive(MessageComponent component)
        => component switch
        {
            ButtonMessageComponent button => button.Style != (int)MessageButtonStyle.Link
                && string.IsNullOrWhiteSpace(button.Url),
            _ => component.ComponentType is MessageComponentType.Select
                or MessageComponentType.Input
                or MessageComponentType.DatePicker
                or MessageComponentType.Radio
        };

}
