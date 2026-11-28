using Monze.Application.Commands;

namespace Monze.Application;

public sealed partial class MonzeApp
{
    private async Task<CommandOutcome> SetupAsync(
        long clanId,
        long channelId,
        long userId,
        CommandArguments rest,
        long? mentionedUserId,
        CancellationToken cancellationToken)
    {
        if (!await _authorization.IsOwnerAsync(clanId, userId, cancellationToken))
        {
            return Say(MonzeMessages.OwnerOnly, title: MonzeMessages.TitleClanSetup, tone: MonzeTone.Error);
        }

        if (rest.Length == 0
            || (rest.Length == 2
                && rest[0].Equals(MonzeCommandActions.Admin, StringComparison.OrdinalIgnoreCase)
                && rest[1].Equals("list", StringComparison.OrdinalIgnoreCase)))
        {
            return await GetSetupDashboardAsync(clanId, userId, null, cancellationToken);
        }

        if (rest.Length >= 2 && rest[0].Equals(MonzeCommandActions.Admin, StringComparison.OrdinalIgnoreCase))
        {
            if (!rest[1].Equals(MonzeCommandActions.Add, StringComparison.OrdinalIgnoreCase)
                && !rest[1].Equals(MonzeCommandActions.Remove, StringComparison.OrdinalIgnoreCase))
            {
                return await SetupHelpAsync(clanId, userId, cancellationToken);
            }

            long parsedUserId = 0;
            var targetUserId = mentionedUserId;
            if (targetUserId is null
                && (rest.Length < 3 || !long.TryParse(rest[2], out parsedUserId) || parsedUserId <= 0))
            {
                return await HelpOutcomeAsync(clanId, userId, MonzeCommandNames.Setup, cancellationToken);
            }

            targetUserId ??= parsedUserId;
            if (targetUserId == userId)
            {
                return Say(MonzeMessages.OwnerAlreadyAdmin, title: MonzeMessages.TitleClanSetup, tone: MonzeTone.Warn);
            }

            var enabled = rest[1].Equals(MonzeCommandActions.Add, StringComparison.OrdinalIgnoreCase);
            if (enabled
                && (_roleGateway is null
                    || !await _roleGateway.IsMemberAsync(clanId, targetUserId.Value, cancellationToken)))
            {
                return Say(
                    MonzeMessages.DelegateMustBeClanMember,
                    title: MonzeMessages.TitleClanSetup,
                    tone: MonzeTone.Warn);
            }

            var changed = await _authorization.SetDelegateAsync(
                clanId,
                userId,
                targetUserId.Value,
                enabled,
                cancellationToken);
            return new CommandOutcome
            {
                Title = MonzeMessages.TitleClanSetup,
                Text = changed
                    ? enabled ? MonzeMessages.DelegateAdded : MonzeMessages.DelegateRemoved
                    : enabled ? MonzeMessages.DelegateAlreadyExists : MonzeMessages.DelegateNotFound,
                Tone = changed ? MonzeTone.Ok : MonzeTone.Warn,
                ShowSetupActions = true
            };
        }

        return await SetupHelpAsync(clanId, userId, cancellationToken);
    }

    public async Task<CommandOutcome> GetSetupDashboardAsync(
        long clanId,
        long userId,
        Func<long, CancellationToken, Task<string?>>? resolveLabel,
        CancellationToken cancellationToken)
    {
        if (!await _authorization.IsOwnerAsync(clanId, userId, cancellationToken))
        {
            return Say(MonzeMessages.OwnerOnly, title: MonzeMessages.TitleClanSetup, tone: MonzeTone.Error);
        }

        var delegateIds = await _authorization.ListDelegatesAsync(clanId, cancellationToken);
        var entries = new List<SetupDelegateEntry>(delegateIds.Count);
        for (var i = 0; i < delegateIds.Count; i++)
        {
            var delegateId = delegateIds[i];
            var resolved = resolveLabel is null ? null : await resolveLabel(delegateId, cancellationToken);
            var label = string.IsNullOrWhiteSpace(resolved) ? $"Admin #{i + 1}" : resolved.Trim();
            entries.Add(new SetupDelegateEntry(delegateId, label));
        }

        return new CommandOutcome
        {
            Title = MonzeMessages.TitleClanSetup,
            Text = string.Empty,
            Tone = MonzeTone.Info,
            ShowSetupDashboard = true,
            SetupDashboard = new SetupDashboardSummary(entries)
        };
    }

    private async Task<CommandOutcome> SetupHelpAsync(
        long clanId,
        long userId,
        CancellationToken cancellationToken)
    {
        var isOwner = await _authorization.IsOwnerAsync(clanId, userId, cancellationToken);
        return new CommandOutcome
        {
            Title = MonzeMessages.TitleHelp,
            Text = string.Empty,
            HelpTopic = MonzeCommandNames.Setup,
            HelpForAdmin = isOwner,
            HelpForOwner = isOwner,
            CanManageWelcome = isOwner,
            ShowWelcomeHelp = isOwner
        };
    }
}
