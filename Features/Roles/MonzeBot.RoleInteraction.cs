using Mezon.Net.Sdk.Interactions;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Ui;

namespace Monze;

public sealed partial class MonzeBot
{
    private async Task HandleRoleRefreshAsync(IInteractionContext context)
    {
        if (!await EnsurePrivateInteractionAsync(context))
        {
            return;
        }

        var outcome = await _app.GetRoleDashboardAsync(
            context.Channel.ClanId,
            context.User.Id,
            context.CancellationToken);
        await UpdatePrivateInteractionAsync(context, MonzeMessageBuilder.Card(outcome, _commandOptions));
    }

    private async Task HandleRoleToggleAsync(IInteractionContext context)
    {
        if (!await EnsurePrivateInteractionAsync(context))
        {
            return;
        }

        if (!await _authorization.IsAdminAsync(
                context.Channel.ClanId,
                context.User.Id,
                context.CancellationToken))
        {
            await UpdatePrivateInteractionAsync(
                context,
                MonzeMessageBuilder.Card(MonzeMessages.TitleRole, MonzeMessages.AdminOnly, MonzeTone.Error));
            return;
        }

        var enabled = await _roles.IsRoleAutomationEnabledAsync(
            context.Channel.ClanId,
            context.CancellationToken);
        await _roles.SetRoleAutomationEnabledAsync(
            context.Channel.ClanId,
            context.User.Id,
            !enabled,
            context.CancellationToken);
        var outcome = await _app.GetRoleDashboardAsync(
            context.Channel.ClanId,
            context.User.Id,
            context.CancellationToken);
        await UpdatePrivateInteractionAsync(context, MonzeMessageBuilder.Card(outcome, _commandOptions));
    }

    private async Task HandleRoleRemoveAsync(IInteractionContext context)
    {
        if (!await EnsurePrivateInteractionAsync(context))
        {
            return;
        }

        if (!await _authorization.IsAdminAsync(
                context.Channel.ClanId,
                context.User.Id,
                context.CancellationToken))
        {
            await UpdatePrivateInteractionAsync(
                context,
                MonzeMessageBuilder.Card(MonzeMessages.TitleRole, MonzeMessages.AdminOnly, MonzeTone.Error));
            return;
        }

        if (context.Interaction is ButtonInteraction button
            && MonzeButtonId.TryReadRoleRemove(button.CustomId, out var kind, out var roleId))
        {
            await _roles.RemoveRoleRuleAsync(
                context.Channel.ClanId,
                context.User.Id,
                roleId,
                kind,
                context.CancellationToken);
        }

        var outcome = await _app.GetRoleDashboardAsync(
            context.Channel.ClanId,
            context.User.Id,
            context.CancellationToken);
        await UpdatePrivateInteractionAsync(context, MonzeMessageBuilder.Card(outcome, _commandOptions));
    }
}
