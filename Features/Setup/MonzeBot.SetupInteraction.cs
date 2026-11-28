using Mezon.Net.Sdk.Interactions;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Ui;

namespace Monze;

public sealed partial class MonzeBot
{
    private Task<CommandOutcome> EnrichSetupDashboardAsync(
        long clanId,
        long userId,
        CancellationToken cancellationToken)
        => _app.GetSetupDashboardAsync(
            clanId,
            userId,
            async (delegateId, ct) =>
            {
                var profile = await _userProfiles.GetByIdAsync(clanId, delegateId, ct);
                return profile?.Label;
            },
            cancellationToken);

    private async Task HandleSetupRefreshAsync(IInteractionContext context)
    {
        if (!await EnsurePrivateInteractionAsync(context))
        {
            return;
        }

        var outcome = await EnrichSetupDashboardAsync(
            context.Channel.ClanId,
            context.User.Id,
            context.CancellationToken);
        await UpdatePrivateInteractionAsync(context, MonzeMessageBuilder.Card(outcome, _commandOptions));
    }

    private async Task HandleSetupRemoveAsync(IInteractionContext context)
    {
        if (!await EnsurePrivateInteractionAsync(context))
        {
            return;
        }

        if (!await _authorization.IsOwnerAsync(
                context.Channel.ClanId,
                context.User.Id,
                context.CancellationToken))
        {
            await UpdatePrivateInteractionAsync(
                context,
                MonzeMessageBuilder.Card(MonzeMessages.TitleClanSetup, MonzeMessages.OwnerOnly, MonzeTone.Error));
            return;
        }

        if (context.Interaction is ButtonInteraction button
            && MonzeButtonId.TryReadSetupRemove(button.CustomId, out var targetUserId))
        {
            await _authorization.SetDelegateAsync(
                context.Channel.ClanId,
                context.User.Id,
                targetUserId,
                enabled: false,
                context.CancellationToken);
        }

        var outcome = await EnrichSetupDashboardAsync(
            context.Channel.ClanId,
            context.User.Id,
            context.CancellationToken);
        await UpdatePrivateInteractionAsync(context, MonzeMessageBuilder.Card(outcome, _commandOptions));
    }
}
