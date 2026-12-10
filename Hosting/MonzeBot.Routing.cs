using Mezon.Net.Models;
using Mezon.Net.Sdk;
using Mezon.Net.Sdk.Commands;
using Mezon.Net.Sdk.Interactions;
using Microsoft.Extensions.Logging;
using Monze.Application.Commands;
using Monze.Ui;

namespace Monze;

public sealed partial class MonzeBot
{
    private void ConfigureCommands(MezonClient client)
    {
        var commands = new CommandService(_commandOptions.Prefix);
        if (_commandOptions.HasRoot)
        {
            commands.AddCommand(_commandOptions.Root!, context => HandleMonzeAsync(client, context));
        }
        else
        {
            commands.AddCommand(MonzeCommandNames.Help, context => HandleDirectHelpAsync(client, context));
        }

        foreach (var module in MonzeCommandNames.DirectModules)
        {
            var directModule = module;
            commands.AddCommand(directModule, context => HandleDirectMonzeAsync(client, context, directModule));
        }

        commands.AddCommand(MonzeCommandNames.Meeting, context => HandleMeetingAsync(client, context));
        commands.AddCommand(MonzeCommandNames.Summary, context => HandleSummaryAsync(client, context));

        // What UseCommands does, but under the handler token and drain (RunHandlerAsync).
        client.ChannelMessageReceived += evt =>
        {
            if (((ChannelMessageResponse)evt).ClanId == 0)
            {
                return Task.CompletedTask;
            }

            _ = ObserveDetachedAsync(RunHandlerAsync(token => commands.HandleMessageAsync(client, evt, token)));
            return Task.CompletedTask;
        };
    }

    private static async Task ObserveDetachedAsync(Task handler)
    {
        try
        {
            await handler;
        }
        catch (Exception)
        {
            // HandleMessageAsync and the interaction dispatchers report handler failures themselves; as with UseCommands, nothing else is.
        }
    }

    private void ConfigureInteractions(MezonClient client)
    {
        var interactions = new InteractionRouter();
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.HelpHome,
            ctx => HandleHelpPageAsync(ctx, "commands"));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.HelpMeeting,
            ctx => HandleHelpPageAsync(ctx, "meeting"));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.HelpSummary,
            ctx => HandleHelpPageAsync(ctx, "summary"));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.HelpWelcome,
            ctx => HandleHelpPageAsync(ctx, "welcome"));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.HelpRole,
            ctx => HandleHelpPageAsync(ctx, "role"));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.HelpAi,
            ctx => HandleHelpPageAsync(ctx, "ai"));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.HelpSetup,
            ctx => HandleHelpPageAsync(ctx, "setup"));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.HelpClose,
            HandleHelpCloseAsync);
        RegisterPrivateButton(
            interactions,
            MeetingButtonId.Refresh,
            HandleMeetingListAsync);
        RegisterPrivateButton(
            interactions,
            MeetingButtonId.StartNow,
            HandleMeetingNowInteractionAsync);
        RegisterPrivateButton(
            interactions,
            MeetingButtonId.Schedule,
            HandleMeetingScheduleFormAsync);
        RegisterPrivateButton(
            interactions,
            MeetingButtonId.ScheduleSubmitPrefix + "*",
            HandleMeetingScheduleSubmitAsync);
        RegisterPrivateButton(
            interactions,
            MeetingButtonId.ScheduleCancel,
            HandleMeetingScheduleCancelAsync);
        RegisterPrivateButton(
            interactions,
            MeetingButtonId.Help,
            ctx => HandleHelpPageAsync(ctx, "meeting"));
        RegisterPrivateButton(
            interactions,
            MeetingButtonId.CancelPrefix + "*",
            HandleMeetingCancelInteractionAsync);
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.WelcomeHelp,
            HandleWelcomeSettingsAsync);
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.WelcomeSettings,
            HandleWelcomeSettingsAsync);
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.WelcomeQuickPreview,
            ctx => HandleWelcomeQuickPreviewAsync(client, ctx));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.WelcomeGeneral,
            ctx => HandleWelcomeSectionAsync(ctx, WelcomeSetupSection.General));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.WelcomeImages,
            ctx => HandleWelcomeSectionAsync(ctx, WelcomeSetupSection.Images));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.WelcomeAuthorSection,
            ctx => HandleWelcomeSectionAsync(ctx, WelcomeSetupSection.Author));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.WelcomeAdvanced,
            ctx => HandleWelcomeSectionAsync(ctx, WelcomeSetupSection.Advanced));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.WelcomePreview,
            ctx => HandleWelcomePreviewAsync(client, ctx));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.WelcomeSave,
            HandleWelcomeSaveAsync);
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.WelcomeSavePrefix + "*",
            HandleWelcomeSaveAsync);
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.WelcomeCancel,
            HandleWelcomeCancelAsync);
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.RoleToggle,
            HandleRoleToggleAsync);
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.RoleRefresh,
            HandleRoleRefreshAsync);
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.RoleHelp,
            ctx => HandleHelpPageAsync(ctx, "role"));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.RoleRemovePrefix + "*",
            HandleRoleRemoveAsync);
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.SetupRefresh,
            HandleSetupRefreshAsync);
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.SetupHelp,
            ctx => HandleHelpPageAsync(ctx, "setup"));
        RegisterPrivateButton(
            interactions,
            MonzeButtonId.SetupRemovePrefix + "*",
            HandleSetupRemoveAsync);
        client.MessageButtonClicked += evt =>
        {
            _ = ObserveDetachedAsync(RunHandlerAsync(token => DispatchButtonInteractionAsync(client, interactions, evt, token)));
            return Task.CompletedTask;
        };
        client.DropdownBoxSelected += evt =>
        {
            _ = ObserveDetachedAsync(RunHandlerAsync(token => DispatchSelectInteractionAsync(client, interactions, evt, token)));
            return Task.CompletedTask;
        };
    }

    private void RegisterPrivateButton(
        InteractionRouter router,
        string customId,
        InteractionHandler handler)
    {
        router.OnButton(customId, context => InvokePrivateButtonAsync(customId, handler, context));
    }

    private async Task InvokePrivateButtonAsync(
        string customId,
        InteractionHandler handler,
        IInteractionContext context)
    {
        _logger.LogDebug(
            "Private button route invoked. Channel={ChannelId}, Message={MessageId}, User={UserId}, CustomId={CustomId}.",
            context.Channel.Id,
            context.Interaction.MessageId,
            context.User.Id,
            customId);
        if (!_commandRateLimiter.TryAcquire(
                context.Channel.ClanId,
                context.User.Id,
                customId == MeetingButtonId.StartNow ? MonzeCommandNames.Meeting : MonzeCommandNames.Unknown,
                out _))
        {
            _logger.LogDebug(
                "Private button click dropped by the rate limiter. Channel={ChannelId}, User={UserId}, CustomId={CustomId}.",
                context.Channel.Id,
                context.User.Id,
                customId);
            return;
        }

        await handler(context).ConfigureAwait(false);
    }
}
