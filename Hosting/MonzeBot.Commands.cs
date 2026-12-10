using Microsoft.Extensions.Logging;
using Mezon.Net.Client;
using Mezon.Net.Core;
using Mezon.Net.Sdk.Commands;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Domain;
using Monze.Ui;
using System.Text;
using SdkMezonClient = Mezon.Net.Sdk.MezonClient;

namespace Monze;

public sealed partial class MonzeBot
{
    private Task HandleMonzeAsync(SdkMezonClient client, ICommandContext context)
        => ExecuteCommandOnceAsync(
            client,
            context,
            ResolveMonzeCommand(context),
            () => HandleMonzeCoreAsync(
                client,
                context,
                new CommandArguments(context.Args),
                ResolveMonzeCommand(context)));

    private Task HandleDirectMonzeAsync(SdkMezonClient client, ICommandContext context, string module)
        => ExecuteCommandOnceAsync(
            client,
            context,
            module,
            () => HandleMonzeCoreAsync(
                client,
                context,
                new CommandArguments(module, context.Args),
                module));

    private Task HandleDirectHelpAsync(SdkMezonClient client, ICommandContext context)
        => ExecuteCommandOnceAsync(
            client,
            context,
            MonzeCommandNames.Help,
            () => HandleMonzeCoreAsync(
                client,
                context,
                new CommandArguments(MonzeCommandNames.Help, context.Args),
                MonzeCommandNames.Help));

    private async Task HandleMonzeCoreAsync(
        SdkMezonClient client,
        ICommandContext context,
        CommandArguments args,
        string commandKey)
    {
        var clanId = context.Clan?.Id ?? 0;
        if (clanId == 0)
        {
            await ReplyCommandAsync(context, MonzeMessageBuilder.Card(
                MonzeMessages.TitleMonze,
                MonzeMessages.UnknownClan,
                MonzeTone.Error));
            return;
        }

        if (_commandOptions.HasRoot && args.Length > 0)
        {
            if (args[0].Equals(MonzeCommandNames.Meeting, StringComparison.OrdinalIgnoreCase))
            {
                await HandleMeetingCoreAsync(context, args.Slice(1));
                return;
            }

            if (args[0].Equals(MonzeCommandNames.Summary, StringComparison.OrdinalIgnoreCase))
            {
                await HandleSummaryCoreAsync(context, args.Slice(1));
                return;
            }
        }

        if (args.Length > 0
            && IsAvatarCommand(args[0])
            && !(args.Length > 1 && args[1].Equals(MonzeCommandNames.Help, StringComparison.OrdinalIgnoreCase)))
        {
            await HandleAvatarAsync(context, args.Slice(1));
            return;
        }

        var isAiCommand = IsAiCommand(args);
        if (!_commandRateLimiter.TryAcquire(
                clanId,
                context.Author.Id,
                commandKey,
                out var retryAfter))
        {
            var rateLimitResponse = MonzeMessageBuilder.Card(
                MonzeMessages.TitleRateLimited,
                MonzeMessages.RateLimited(retryAfter),
                MonzeTone.Warn);
            await ReplyCommandAsync(context, rateLimitResponse, onlyRequester: true);

            return;
        }

        var aiLoadingMessageId = 0L;
        try
        {
            if (isAiCommand)
            {
                aiLoadingMessageId = await ReplyCommandAsync(context, MonzeMessageBuilder.AiLoading(args[1]));
                _logger.LogInformation(
                    "AI loading response sent. Channel={ChannelId}, SourceMessage={SourceMessageId}, LoadingMessage={LoadingMessageId}.",
                    context.Channel.Id,
                    context.Message.Id,
                    aiLoadingMessageId);
            }

            var outcome = await _app.HandleMonzeAsync(
                clanId,
                context.Channel.Id,
                context.Author.Id,
                args,
                context.CancellationToken,
                TryGetSingleMentionedUserId(context),
                await BuildAiRequestAsync(context, args));
            if (isAiCommand)
            {
                _logger.LogInformation(
                    "AI outcome ready. Channel={ChannelId}, SourceMessage={SourceMessageId}, LoadingMessage={LoadingMessageId}, FieldCount={FieldCount}, TextLength={TextLength}.",
                    context.Channel.Id,
                    context.Message.Id,
                    aiLoadingMessageId,
                    outcome.Fields?.Count ?? 0,
                    outcome.Text?.Length ?? 0);
                var parts = MonzeMessageBuilder.CardParts(outcome, _commandOptions);
                await UpdateCommandAsync(context, aiLoadingMessageId, parts[0]);
                for (var part = 1; part < parts.Count; part++)
                {
                    await ReplyCommandAsync(context, parts[part]);
                }
                _logger.LogInformation(
                    "AI loading response update sent. Channel={ChannelId}, LoadingMessage={LoadingMessageId}.",
                    context.Channel.Id,
                    aiLoadingMessageId);
            }
            else
            {
                if (outcome.ShowWelcomeSettings && outcome.WelcomeSettings is { } settings)
                {
                    _welcomeSetupDrafts.Set(
                        new WelcomeSetupDraftKey(clanId, context.Channel.Id, context.Author.Id),
                        settings,
                        _time.GetUtcNow());
                }

                if (outcome.ShowSetupDashboard)
                {
                    outcome = await EnrichSetupDashboardAsync(
                        clanId,
                        context.Author.Id,
                        context.CancellationToken);
                }

                if (outcome.ShowWelcomePreview)
                {
                    var preview = await BuildWelcomePreviewAsync(
                        client,
                        clanId,
                        context.Author.Id,
                        context.Author.DisplayName,
                        context.Author.Username,
                        outcome,
                        context.CancellationToken);
                    await ReplyCommandAsync(context, preview.Content, mentions: preview.Mentions);
                    return;
                }

                await ReplyCommandAsync(context, MonzeMessageBuilder.Card(outcome, _commandOptions), IsNotice(outcome));
            }
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            if (aiLoadingMessageId > 0)
            {
                // Stopped mid-request: replace the loading card instead of leaving it behind (WF-06).
                // The command is then recorded as uncertain (ExecuteCommandOnceCoreAsync).
                try
                {
                    await UpdateCommandAsync(
                        context,
                        aiLoadingMessageId,
                        MonzeMessageBuilder.Card(MonzeMessages.TitleMonze, MonzeMessages.TemporaryFailure, MonzeTone.Error))
                        .WaitAsync(_timings.UncertainMarkTimeout, _time);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "The AI loading card could not be closed while stopping. LoadingMessage={LoadingMessageId}.", aiLoadingMessageId);
                }
            }

            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Monze command failed for clan {ClanId} and channel {ChannelId}.", clanId, context.Channel.Id);
            var failureResponse = MonzeMessageBuilder.Card(
                MonzeMessages.TitleMonze,
                MonzeMessages.TemporaryFailure,
                MonzeTone.Error);
            if (isAiCommand)
            {
                await UpdateCommandAsync(context, aiLoadingMessageId, failureResponse);
            }
            else
            {
                await ReplyCommandAsync(context, failureResponse, onlyRequester: true);
            }
        }
    }

    internal static bool IsAiCommand(CommandArguments args)
        => args.Length > 1
            && args[0].Equals(MonzeCommandNames.Ai, StringComparison.OrdinalIgnoreCase)
            && MonzeCommandNames.Normalize(args[1]) is MonzeCommandNames.AiSummary
                or MonzeCommandNames.Translate
                or MonzeCommandNames.Composer
                or MonzeCommandNames.Simplify;

    private static bool IsAvatarCommand(string value)
        => value.Equals(MonzeCommandNames.Avatar, StringComparison.OrdinalIgnoreCase)
            || value.Equals(MonzeCommandNames.AvatarAliasAva, StringComparison.OrdinalIgnoreCase)
            || value.Equals(MonzeCommandNames.AvatarAliasAvt, StringComparison.OrdinalIgnoreCase);

    private async Task<AiRequestContext?> BuildAiRequestAsync(
        ICommandContext context,
        CommandArguments args)
    {
        if (args.Length < 2
            || !args[0].Equals(MonzeCommandNames.Ai, StringComparison.OrdinalIgnoreCase)
            || !args[1].Equals(MonzeCommandNames.AiSummary, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        // A reply summary is intentionally the no-argument form. Ordinary
        // summaries already have their input and should not trigger another
        // history request just to look for an optional reference.
        if (args.Length > 2)
        {
            return null;
        }

        var replyRef = FindReplyReference(context);
        var replyId = context.Message.Content.ReplyToMessageId ?? replyRef?.MessageRefId;
        if (replyId is not long anchorId || anchorId <= 0 || context.Clan is null)
        {
            return null;
        }

        var now = _time.GetUtcNow();
        var cutoff = now.AddHours(-1);
        var history = new List<(long Id, long? CreatedAt, string Text)>(32);
        var seenIds = new HashSet<long>();
        long? anchorCreatedAt = null;
        if (_messages is not null)
        {
            try
            {
                var stored = await _messages.ListMessagesFromAsync(
                    context.Channel.Id,
                    anchorId,
                    100,
                    context.CancellationToken);
                for (var i = 0; i < stored.Count; i++)
                {
                    var message = stored[i];
                    if (message.MessageId < anchorId || message.MessageId == context.Message.Id)
                    {
                        continue;
                    }

                    var content = MessageContent.Parse(message.Content);
                    if (string.IsNullOrWhiteSpace(content.Text)
                        || !AiReplyWindow.IsConversationMessage(
                            message.MessageId,
                            anchorId,
                            message.SenderId,
                            context.Client.BotId,
                            content.Text!,
                            _commandOptions.Prefix))
                    {
                        continue;
                    }

                    var created = message.CreateTimeSeconds is long createdSeconds && createdSeconds > 0
                        ? DateTimeOffset.FromUnixTimeSeconds(createdSeconds)
                        : (DateTimeOffset?)null;
                    if (message.MessageId == anchorId && created is { } anchorCreated)
                    {
                        anchorCreatedAt = anchorCreated.ToUnixTimeSeconds();
                    }

                    if (created is { } timestamp && timestamp < cutoff)
                    {
                        continue;
                    }

                    if (seenIds.Add(message.MessageId))
                    {
                        history.Add((message.MessageId, created?.ToUnixTimeSeconds(), content.Text!));
                    }
                }
            }
            catch
            {
            }
        }

        if (!seenIds.Contains(anchorId) && context.Channel.Messages.TryGet(anchorId, out var cached))
        {
            var anchorContent = cached.Content.Text;
            if (!string.IsNullOrWhiteSpace(anchorContent))
            {
                history.Insert(0, (anchorId, anchorCreatedAt, anchorContent));
                seenIds.Add(anchorId);
            }
        }

        if (!seenIds.Contains(anchorId) && replyRef is { } reference && !string.IsNullOrWhiteSpace(reference.Content))
        {
            try
            {
                var refText = MessageContent.Parse(reference.Content).Text;
                if (!string.IsNullOrWhiteSpace(refText))
                {
                    history.Insert(0, (anchorId, anchorCreatedAt, refText));
                    seenIds.Add(anchorId);
                }
            }
            catch
            {
                history.Insert(0, (anchorId, anchorCreatedAt, reference.Content));
                seenIds.Add(anchorId);
            }
        }

        var anchorTimestamp = anchorCreatedAt is long createdAtSeconds
            ? DateTimeOffset.FromUnixTimeSeconds(createdAtSeconds)
            : (DateTimeOffset?)null;
        var withinWindow = anchorTimestamp is not null
            ? AiReplyWindow.Contains(anchorTimestamp, now, TimeSpan.FromHours(1))
            : history.Count > 0;
        if (history.Count == 0)
        {
            return new AiRequestContext(anchorId, null, withinWindow);
        }

        history.Sort(static (left, right) => left.Id.CompareTo(right.Id));
        var builder = new StringBuilder(Math.Min(8_000, history.Count * 120));
        for (var i = 0; i < history.Count; i++)
        {
            if (builder.Length > 0)
            {
                builder.Append('\n');
            }

            builder.Append(history[i].Text);
            if (builder.Length >= 8_000)
            {
                builder.Length = 8_000;
                break;
            }
        }

        return new AiRequestContext(anchorId, builder.ToString(), withinWindow);
    }

    private string ResolveMonzeCommand(ICommandContext context)
    {
        if (!_commandOptions.HasRoot && !string.IsNullOrWhiteSpace(context.Name))
        {
            return context.Name;
        }

        return context.Args.Count == 0 ? MonzeCommandNames.Help : context.Args[0];
    }

    private static long? TryGetSingleMentionedUserId(ICommandContext context)
    {
        var mentions = context.Message.Mentions;
        if (mentions.Count != 1 || mentions[0].UserId <= 0)
        {
            return null;
        }

        return mentions[0].UserId;
    }

}

