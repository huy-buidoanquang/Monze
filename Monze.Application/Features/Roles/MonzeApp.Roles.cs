using System.Collections.Concurrent;
using System.Globalization;
using Monze.Application.Commands;
using Monze.Domain;

namespace Monze.Application;

public sealed partial class MonzeApp
{
    private const int DefaultTenureDays = 30;
    private const int FailedGrantLimit = 10_000;
    private const int MaxSkippedScans = 64;
    private readonly ConcurrentDictionary<long, SemaphoreSlim> _roleRuleGates = new();

    // Scan grants that failed (no permission, role gone): the scans still to skip
    // and the failures so far. The next scan retries after a first failure, then
    // 1, 3, 7 ... (at most 64) scans are skipped, so a role the bot cannot grant
    // is not requested for every member on every scan (CAND-24).
    private readonly Dictionary<(long ClanId, long RoleId, long UserId), (int Failures, int SkipScans)> _failedGrants = new();

    private async Task<CommandOutcome> RoleAsync(
        long clanId,
        long userId,
        CommandArguments rest,
        CancellationToken cancellationToken)
    {
        if (rest.Length == 0)
        {
            if (await _authorization.IsAdminAsync(clanId, userId, cancellationToken))
            {
                return await GetRoleDashboardAsync(clanId, userId, cancellationToken);
            }

            return await HelpOutcomeAsync(clanId, userId, MonzeCommandNames.Role, cancellationToken);
        }

        if (!await _authorization.IsAdminAsync(clanId, userId, cancellationToken))
        {
            return Say(MonzeMessages.AdminOnly, title: MonzeMessages.TitleRole, tone: MonzeTone.Error);
        }

        if (rest.Length == 1
            && (rest[0].Equals(MonzeCommandActions.On, StringComparison.OrdinalIgnoreCase)
                || rest[0].Equals(MonzeCommandActions.Off, StringComparison.OrdinalIgnoreCase)))
        {
            var enabled = rest[0].Equals(MonzeCommandActions.On, StringComparison.OrdinalIgnoreCase);
            var changed = await _roles.SetRoleAutomationEnabledAsync(
                clanId,
                userId,
                enabled,
                cancellationToken);
            if (!changed)
            {
                return Say(MonzeMessages.AdminOnly, title: MonzeMessages.TitleRole, tone: MonzeTone.Error);
            }
            return new CommandOutcome
            {
                Title = MonzeMessages.TitleRole,
                Text = enabled ? MonzeMessages.RoleAutomationEnabled : MonzeMessages.RoleAutomationDisabled,
                Tone = MonzeTone.Ok,
                ShowRoleActions = true
            };
        }

        if (rest.Length < 2
            || (!rest[0].Equals("join", StringComparison.OrdinalIgnoreCase)
                && !rest[0].Equals(MonzeCommandActions.Tenure, StringComparison.OrdinalIgnoreCase)))
        {
            return await HelpOutcomeAsync(clanId, userId, MonzeCommandNames.Role, cancellationToken);
        }

        var kind = rest[0].Equals("join", StringComparison.OrdinalIgnoreCase)
            ? RoleRuleKind.OnJoin
            : RoleRuleKind.Tenure;
        var remove = rest.Length >= 2
            && rest[1].Equals(MonzeCommandActions.Remove, StringComparison.OrdinalIgnoreCase);
        var selectorStart = remove ? 2 : 1;
        if (rest.Length <= selectorStart)
        {
            return await HelpOutcomeAsync(clanId, userId, MonzeCommandNames.Role, cancellationToken);
        }

        var role = await ResolveRoleAsync(
            clanId,
            rest.Join(' ', selectorStart),
            cancellationToken);
        if (!role.Found)
        {
            return Say(MonzeMessages.RoleNotFound, title: MonzeMessages.TitleRole, tone: MonzeTone.Warn);
        }

        if (remove)
        {
            var removed = await _roles.RemoveRoleRuleAsync(
                clanId,
                userId,
                role.RoleId,
                kind,
                cancellationToken);
            return new CommandOutcome
            {
                Title = MonzeMessages.TitleRole,
                Text = removed ? $"Đã xóa quy tắc cấp vai trò {role.Label} {RoleRuleLabel(kind)}." : MonzeMessages.RoleRuleNotFound,
                Tone = removed ? MonzeTone.Ok : MonzeTone.Warn,
                ShowRoleActions = true
            };
        }

        var condition = kind == RoleRuleKind.Tenure
            ? DefaultTenureDays.ToString(CultureInfo.InvariantCulture)
            : null;
        var saved = await _roles.SetRoleRuleAsync(
            clanId,
            userId,
            role.RoleId,
            kind,
            condition,
            cancellationToken);
        if (!saved)
        {
            return Say(MonzeMessages.AdminOnly, title: MonzeMessages.TitleRole, tone: MonzeTone.Error);
        }
        return new CommandOutcome
        {
            Title = MonzeMessages.TitleRole,
            Text = $"Đã lưu quy tắc cấp vai trò {role.Label} {RoleRuleLabel(kind)}.",
            Tone = MonzeTone.Ok,
            ShowRoleActions = true
        };
    }

    public async Task<CommandOutcome> GetRoleDashboardAsync(
        long clanId,
        long userId,
        CancellationToken cancellationToken)
    {
        if (!await _authorization.IsAdminAsync(clanId, userId, cancellationToken))
        {
            return Say(MonzeMessages.AdminOnly, title: MonzeMessages.TitleRole, tone: MonzeTone.Error);
        }

        var enabled = await _roles.IsRoleAutomationEnabledAsync(clanId, cancellationToken);
        var rules = await _roles.ListRoleRulesAsync(clanId, cancellationToken);
        IReadOnlyDictionary<long, string> labels = _roleGateway is null
            ? new Dictionary<long, string>()
            : await _roleGateway.ListRoleLabelsAsync(clanId, cancellationToken);
        var items = new List<RoleDashboardRule>(rules.Count);
        for (var i = 0; i < rules.Count; i++)
        {
            var rule = rules[i];
            var label = labels.TryGetValue(rule.RoleId, out var resolved) && !string.IsNullOrWhiteSpace(resolved)
                ? resolved
                : $"Vai trò {i + 1}";
            items.Add(new RoleDashboardRule(rule.RoleId, rule.Kind, label, rule.ConditionValue));
        }

        return new CommandOutcome
        {
            Title = MonzeMessages.TitleRole,
            Text = string.Empty,
            Tone = enabled ? MonzeTone.Ok : MonzeTone.Warn,
            ShowRoleDashboard = true,
            RoleDashboard = new RoleDashboardSummary(enabled, items)
        };
    }

    public async Task ApplyOnJoinRoleRulesAsync(
        long clanId,
        long userId,
        CancellationToken cancellationToken)
    {
        var gateway = _roleGateway;
        if (gateway is null || !await _roles.IsRoleAutomationEnabledAsync(clanId, cancellationToken))
        {
            return;
        }

        var rules = await _roles.ListEnabledRoleRulesAsync(clanId, cancellationToken);
        if (rules.Count == 0)
        {
            return;
        }

        var gate = _roleRuleGates.GetOrAdd(clanId, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            var granted = await _roles.ListGrantedRolesAsync(clanId, cancellationToken);
            var existingRoles = granted.TryGetValue(userId, out var set)
                ? set
                : (IReadOnlySet<long>)new HashSet<long>();
            var member = new MemberRoleSnapshot(userId, IsBot: false, JoinedAt: _time.GetUtcNow(), RoleIds: existingRoles);
            await ApplyRulesToMemberAsync(clanId, member, rules, true, gateway, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task ApplyAutomaticRoleRulesAsync(CancellationToken cancellationToken)
    {
        var gateway = _roleGateway;
        if (gateway is null)
        {
            return;
        }

        lock (_failedGrants)
        {
            foreach (var key in _failedGrants.Keys.ToList())
            {
                var (failures, skip) = _failedGrants[key];
                _failedGrants[key] = (failures, Math.Max(0, skip - 1));
            }
        }

        var rules = await _roles.ListEnabledRoleRulesAsync(cancellationToken);
        if (rules.Count == 0)
        {
            return;
        }

        var byClan = new Dictionary<long, List<AutoRoleRule>>();
        for (var i = 0; i < rules.Count; i++)
        {
            if (!byClan.TryGetValue(rules[i].ClanId, out var clanRules))
            {
                clanRules = new List<AutoRoleRule>();
                byClan.Add(rules[i].ClanId, clanRules);
            }

            clanRules.Add(rules[i]);
        }

        List<Exception>? clanFailures = null;
        foreach (var pair in byClan)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await ApplyAutomaticRoleRulesForClanAsync(pair.Key, pair.Value, gateway, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                (clanFailures ??= []).Add(ex);
            }
        }

        if (clanFailures is not null)
        {
            throw new AggregateException(clanFailures);
        }
    }

    private async Task ApplyAutomaticRoleRulesForClanAsync(
        long clanId,
        IReadOnlyList<AutoRoleRule> rules,
        IMezonRoleGateway gateway,
        CancellationToken cancellationToken)
    {
        if (!await _roles.IsRoleAutomationEnabledAsync(clanId, cancellationToken))
        {
            return;
        }

        var gate = _roleRuleGates.GetOrAdd(clanId, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            var members = await gateway.ListMembersAsync(clanId, cancellationToken);
            for (var i = 0; i < members.Count; i++)
            {
                await ApplyRulesToMemberAsync(clanId, members[i], rules, false, gateway, cancellationToken);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task ApplyRulesToMemberAsync(
        long clanId,
        MemberRoleSnapshot member,
        IReadOnlyList<AutoRoleRule> rules,
        bool onJoinOnly,
        IMezonRoleGateway gateway,
        CancellationToken cancellationToken)
    {
        if (member.IsBot)
        {
            return;
        }

        HashSet<long>? assignedRoleIds = null;
        for (var i = 0; i < rules.Count; i++)
        {
            var rule = rules[i];
            if ((onJoinOnly && rule.Kind != RoleRuleKind.OnJoin)
                || rule.Kind is not (RoleRuleKind.OnJoin or RoleRuleKind.Tenure)
                || (!onJoinOnly && rule.Kind == RoleRuleKind.OnJoin && !JoinedSinceRule(member, rule))
                || member.RoleIds.Contains(rule.RoleId)
                || (assignedRoleIds is not null && assignedRoleIds.Contains(rule.RoleId))
                || !MatchesAutomaticRule(rule, member))
            {
                continue;
            }

            var grant = (clanId, rule.RoleId, member.UserId);
            if (!onJoinOnly && IsGrantBackingOff(grant))
            {
                continue;
            }

            var result = await gateway.AddUserToRoleAsync(clanId, rule.RoleId, member.UserId, cancellationToken);
            if (!onJoinOnly)
            {
                RecordGrantOutcome(grant, result.Succeeded);
            }

            if (!result.Succeeded)
            {
                continue;
            }

            assignedRoleIds ??= new HashSet<long>();
            assignedRoleIds.Add(rule.RoleId);
            await _roles.RecordRoleGrantAsync(clanId, rule.RoleId, member.UserId, cancellationToken);
        }
    }

    private bool IsGrantBackingOff((long ClanId, long RoleId, long UserId) grant)
    {
        lock (_failedGrants)
        {
            return _failedGrants.TryGetValue(grant, out var state) && state.SkipScans > 0;
        }
    }

    private void RecordGrantOutcome((long ClanId, long RoleId, long UserId) grant, bool succeeded)
    {
        lock (_failedGrants)
        {
            if (succeeded)
            {
                _failedGrants.Remove(grant);
                return;
            }

            var failures = _failedGrants.TryGetValue(grant, out var state) ? state.Failures + 1 : 1;
            if (failures == 1 && _failedGrants.Count >= FailedGrantLimit)
            {
                return;
            }

            // Counted down at the start of each scan: 1 retries on the next scan.
            _failedGrants[grant] = (failures, Math.Min(1 << Math.Min(failures - 1, 30), MaxSkippedScans + 1));
        }
    }

    /// <summary>
    /// An on-join rule is for members who join after it is set (CAND-22): the
    /// periodic scan only catches up on those (a join missed while the bot
    /// was offline, a grant that failed), never on earlier members or on a
    /// member whose join time is unknown.
    /// </summary>
    private static bool JoinedSinceRule(MemberRoleSnapshot member, AutoRoleRule rule)
        => member.JoinedAt is { } joinedAt && rule.EffectiveSince is { } since && joinedAt >= since;

    private bool MatchesAutomaticRule(AutoRoleRule rule, MemberRoleSnapshot member)
        => rule.Kind switch
        {
            RoleRuleKind.OnJoin => true,
            RoleRuleKind.Tenure => member.JoinedAt is { } joinedAt
                && TryReadPositiveLong(rule.ConditionValue, out var days)
                && RoleRules.MatchesTenure(joinedAt, _time.GetUtcNow(), TimeSpan.FromDays(days)),
            _ => false
        };

    private async Task<RoleResolutionResult> ResolveRoleAsync(
        long clanId,
        string selector,
        CancellationToken cancellationToken)
        => _roleGateway is null
            ? new RoleResolutionResult(false, 0, string.Empty)
            : await _roleGateway.ResolveRoleAsync(clanId, selector, cancellationToken);

    private static string RoleRuleLabel(RoleRuleKind kind)
        => kind == RoleRuleKind.Tenure ? "theo thâm niên" : "khi thành viên vào clan";

    private static bool TryReadPositiveLong(string? value, out long result)
        => long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result) && result > 0;
}
