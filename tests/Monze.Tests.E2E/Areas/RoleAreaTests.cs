using Mezon.Net.Core;
using Monze.Application.Commands;
using Monze.Domain;
using Monze.Simulator;
using Monze.Testing;
using Monze.Tests.E2E.Harness;
using Monze.Ui;
using Xunit;
using static Monze.Tests.E2E.Harness.AreaWorld;

namespace Monze.Tests.E2E.Areas;

/// <summary>
/// Roles: admins switch automation and rules; an on-join rule assigns the
/// role to a member who joins (through UpdateRole); the tenure scan assigns
/// it once the member's platform join time passes 30 days and never again to
/// a holder; a failed UpdateRole grants nothing and is retried by the next
/// scan. Tenure is measured from the Mezon join time (ListClanUsers), so the
/// time warp moves the simulated member's join time back.
/// </summary>
public sealed class RoleAreaTests
{
    [DbFact]
    [Req("REQ-ROLE-001")]
    [Covers("cmd:role", "msg:RoleAutomationEnabled", "msg:RoleAutomationDisabled", "msg:AdminOnly", "msg:TitleRole")]
    public async Task Rules_switch_on_and_off_and_a_join_rule_assigns_the_role_to_the_joiner()
    {
        const long LateJoinerId = 1_840_000_000_000_000_298L;
        // No periodic scan during the test: only the on-join path may assign.
        await using var host = await E2EActions.StartAsync("role_join", timings: static timings => timings with { RoleScanInterval = TimeSpan.FromHours(1) });
        host.World.User(LateJoinerId, "late-joiner", "Late Joiner");
        var mark = await E2EOracles.MarkAsync(host);
        var rule = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role join Developer");
        var on = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role on");
        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of((rule, ResponseKind.Ephemeral), (on, ResponseKind.Ephemeral)));
        Assert.Contains("Đã lưu quy tắc cấp vai trò Developer khi thành viên vào clan.", Answer(host, rule));
        Assert.Contains(MonzeMessages.RoleAutomationEnabled, Answer(host, on));
        Assert.True(await host.ScalarAsync<bool>("SELECT role_enabled FROM clan_settings WHERE clan_id = @clan;", ("clan", ClanId)));
        Assert.Equal("on_join", await host.ScalarAsync<string>(
            "SELECT rule_kind FROM role_rule WHERE clan_id = @clan AND role_id = @role AND enabled;",
            ("clan", ClanId),
            ("role", DeveloperRoleId)));

        var join = await E2EOracles.MarkAsync(host);
        await host.Inbound.UserAddedAsync(ClanId, JoinerId);
        await host.Recorder.WaitForAsync(static action => action.Kind == SimActionKind.RoleAssignment, E2EOracles.Timeout, join.Sequence);
        await E2EActions.WaitForLogsAsync(host, static entry => entry.Message.StartsWith("Welcome event ignored because welcome is disabled", StringComparison.Ordinal), 1);
        await E2EOracles.AssertAsync(host, join, new ScenarioExpectation());
        var assignment = Assert.Single(host.Recorder.Since(join.Sequence), static action => action.Kind == SimActionKind.RoleAssignment);
        Assert.Equal((DeveloperRoleId, ClanId, 0), (assignment.RoleId, assignment.ClanId, assignment.ResponseCode));
        Assert.Equal(new[] { JoinerId }, assignment.AddedUserIds);
        Assert.Contains(DeveloperRoleId, host.World.FindMember(ClanId, JoinerId)!.RoleIds);
        Assert.Equal(new[] { JoinerId }, await GrantsAsync(host, DeveloperRoleId));

        var off = await E2EOracles.MarkAsync(host);
        var disable = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role off");
        await host.Inbound.UserAddedAsync(ClanId, LateJoinerId);
        await E2EActions.WaitForLogsAsync(host, static entry => entry.Message.StartsWith("Welcome event ignored because welcome is disabled", StringComparison.Ordinal), 2);
        var remove = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role join remove Developer");
        await E2EOracles.AssertAsync(host, off, ScenarioExpectation.Of((disable, ResponseKind.Ephemeral), (remove, ResponseKind.Ephemeral)));
        Assert.Contains(MonzeMessages.RoleAutomationDisabled, Answer(host, disable));
        Assert.Contains("Đã xóa quy tắc cấp vai trò Developer khi thành viên vào clan.", Answer(host, remove));
        Assert.DoesNotContain(host.Recorder.Since(off.Sequence), static action => action.Kind == SimActionKind.RoleAssignment);
        Assert.Equal(0L, await host.ScalarAsync<long>("SELECT count(*) FROM role_rule WHERE clan_id = @clan;", ("clan", ClanId)));

        var refused = await E2EOracles.MarkAsync(host, snapshot: true);
        var memberOn = await E2EActions.CommandAsync(host, GeneralId, MemberId, "*role on");
        var memberRule = await E2EActions.CommandAsync(host, GeneralId, MemberId, "*role tenure Veteran");
        await E2EOracles.AssertAsync(host, refused, new ScenarioExpectation
        {
            Inputs = ScenarioExpectation.Of((memberOn, ResponseKind.Ephemeral), (memberRule, ResponseKind.Ephemeral)).Inputs,
            Unauthorized = true
        });
        Assert.Contains(MonzeMessages.AdminOnly, Answer(host, memberOn));
        Assert.Contains(MonzeMessages.AdminOnly, Answer(host, memberRule));
    }

    [DbFact]
    [Req("REQ-ROLE-002")]
    [Covers("cmd:role")]
    public async Task Tenure_scan_assigns_after_the_threshold_and_never_to_a_holder()
    {
        await using var host = await E2EActions.StartAsync("role_tenure");
        await SeedRosterMemberAsync(host, AdminId, isBot: false, DateTimeOffset.UtcNow.AddDays(-40));
        await SeedRosterMemberAsync(host, MemberId, isBot: false, DateTimeOffset.UtcNow.AddDays(-40));
        await SeedRosterMemberAsync(host, Member2Id, isBot: false, DateTimeOffset.UtcNow.AddDays(-1));
        await host.ScalarAsync<int>(
            "INSERT INTO role_grant(clan_id, role_id, user_id) VALUES (@clan, @role, @user) ON CONFLICT DO NOTHING RETURNING 1;",
            ("clan", ClanId),
            ("role", VeteranRoleId),
            ("user", AdminId));
        var mark = await E2EOracles.MarkAsync(host);
        var rule = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role tenure Veteran");
        var on = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role on");

        // Member joined 40 days ago; member2 1 day ago; the admin holds the role already.
        var first = await host.Recorder.WaitForAsync(static action => action.Kind == SimActionKind.RoleAssignment, E2EOracles.Timeout, mark.Sequence);
        await ScanQuietAsync(host);
        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of((rule, ResponseKind.Ephemeral), (on, ResponseKind.Ephemeral)));
        Assert.Contains("Đã lưu quy tắc cấp vai trò Veteran theo thâm niên.", Answer(host, rule));
        Assert.Equal(new[] { MemberId }, first.AddedUserIds);
        Assert.Single(host.Recorder.Since(mark.Sequence), static action => action.Kind == SimActionKind.RoleAssignment);
        Assert.Equal(new[] { AdminId, MemberId }, await GrantsAsync(host, VeteranRoleId));

        var warp = await E2EOracles.MarkAsync(host);
        await SeedRosterMemberAsync(host, Member2Id, isBot: false, DateTimeOffset.UtcNow.AddDays(-31));
        var second = await host.Recorder.WaitForAsync(static action => action.Kind == SimActionKind.RoleAssignment, E2EOracles.Timeout, warp.Sequence);
        await ScanQuietAsync(host);
        await E2EOracles.AssertAsync(host, warp, new ScenarioExpectation());
        Assert.Equal(new[] { Member2Id }, second.AddedUserIds);
        Assert.Single(host.Recorder.Since(warp.Sequence), static action => action.Kind == SimActionKind.RoleAssignment);
        Assert.Equal(new[] { AdminId, MemberId, Member2Id }, await GrantsAsync(host, VeteranRoleId));
        Assert.DoesNotContain(host.Recorder.Actions, static action => action.Kind == SimActionKind.RoleAssignment && action.AddedUserIds.Contains(AdminId));
    }

    [DbFact]
    [Req("REQ-ROLE-002")]
    [Covers("cmd:role")]
    public async Task A_joiner_with_an_old_account_gets_no_tenure_role()
    {
        const long OldAccountId = 1_840_000_000_000_000_297L;
        await using var host = await E2EActions.StartAsync("role_old_account");
        host.World.User(OldAccountId, "old-account", "Old Account", createdAt: DateTimeOffset.UtcNow.AddYears(-2));
        var mark = await E2EOracles.MarkAsync(host);
        var rule = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role tenure Veteran");
        var on = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role on");
        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of((rule, ResponseKind.Ephemeral), (on, ResponseKind.Ephemeral)));

        var join = await E2EOracles.MarkAsync(host);
        await host.Inbound.UserAddedAsync(ClanId, OldAccountId);
        await E2EActions.WaitForLogsAsync(host, static entry => entry.Message.StartsWith("Welcome event ignored because welcome is disabled", StringComparison.Ordinal), 1);
        var joinedSecondsAgo = await host.ScalarAsync<long>(
            "SELECT extract(epoch FROM now() - joined_at)::bigint FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user;",
            ("clan", ClanId),
            ("user", OldAccountId));
        Assert.True(joinedSecondsAgo < 300, $"joined_at is {joinedSecondsAgo} s old, so it is not the join time");

        await ScanQuietAsync(host);
        Assert.DoesNotContain(
            host.Recorder.Since(join.Sequence),
            static action => action.Kind == SimActionKind.RoleAssignment && action.AddedUserIds.Contains(OldAccountId));
        Assert.Empty(await GrantsAsync(host, VeteranRoleId));
    }

    [DbFact]
    [Req("REQ-ROLE-002")]
    [Covers("msg:RoleAssignFailed")]
    public async Task A_failed_role_update_grants_nothing_and_the_next_scan_retries()
    {
        await using var host = await E2EActions.StartAsync("role_fail");
        await SeedRosterMemberAsync(host, MemberId, isBot: false, DateTimeOffset.UtcNow.AddDays(-40));
        host.Simulator.Faults.Fail(SimOperations.UpdateRole, MezonStatusCode.PermissionDenied, detail: "bot lacks manage-roles");
        var mark = await E2EOracles.MarkAsync(host);
        var rule = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role tenure Veteran");
        var on = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role on");

        var attempts = await host.Recorder.WaitForCountAsync(static action => action.Kind == SimActionKind.RoleAssignment, 2, E2EOracles.Timeout, mark.Sequence);
        await ScanQuietAsync(host);
        await E2EOracles.AssertAsync(host, mark, new ScenarioExpectation
        {
            Inputs = ScenarioExpectation.Of((rule, ResponseKind.Ephemeral), (on, ResponseKind.Ephemeral)).Inputs,
            AllowedWarnings = ["Role assignment API failed"]
        });
        Assert.Equal((int)MezonStatusCode.PermissionDenied, attempts[0].ResponseCode);
        Assert.Equal(0, attempts[1].ResponseCode);
        Assert.All(attempts, static attempt => Assert.Equal(new[] { MemberId }, attempt.AddedUserIds));
        Assert.Contains(host.Logs.Entries, static entry => entry.Message.StartsWith("Role assignment API failed", StringComparison.Ordinal) && entry.Exception is not null);
        Assert.Equal(new[] { MemberId }, await GrantsAsync(host, VeteranRoleId));

        // MonzeMessages.RoleAssignFailed is never sent: a failed automatic
        // assignment is only logged (Features/Roles/SdkRoleGateway.cs).
        Assert.DoesNotContain(
            host.Recorder.Actions.Where(static action => action.ContentJson is not null),
            static action => E2EContent.Visible(action).Contains(MonzeMessages.RoleAssignFailed, StringComparison.Ordinal));
    }

    /// <summary>
    /// The role listing that checks a role before granting it sat outside the
    /// gateway's error handling, so a failed listing ended the whole scan
    /// instead of failing one grant. It now fails only that grant, which the
    /// next scan retries.
    /// </summary>
    [DbFact]
    [Req("REQ-ROLE-002")]
    public async Task A_failed_role_listing_fails_one_grant_and_the_next_scan_retries()
    {
        await using var host = await E2EActions.StartAsync("role_list_fail");
        await SeedRosterMemberAsync(host, MemberId, isBot: false, DateTimeOffset.UtcNow.AddDays(-40));
        var mark = await E2EOracles.MarkAsync(host);
        var rule = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role tenure Veteran");
        host.Simulator.Faults.Fail(SimOperations.ListRoles, MezonStatusCode.Internal, detail: "roles unavailable");
        var on = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role on");

        var granted = await host.Recorder.WaitForAsync(static action => action.Kind == SimActionKind.RoleAssignment, E2EOracles.Timeout, mark.Sequence);
        await ScanQuietAsync(host);
        await E2EOracles.AssertAsync(host, mark, new ScenarioExpectation
        {
            Inputs = ScenarioExpectation.Of((rule, ResponseKind.Ephemeral), (on, ResponseKind.Ephemeral)).Inputs,
            AllowedWarnings = ["Role assignment API failed"]
        });
        Assert.Equal(0, granted.ResponseCode);
        Assert.Equal(new[] { MemberId }, granted.AddedUserIds);
        Assert.Contains(host.Logs.Entries, static entry => entry.Message.StartsWith("Role assignment API failed", StringComparison.Ordinal) && entry.Exception is not null);
        Assert.DoesNotContain(host.Logs.Entries, static entry => entry.Message.StartsWith("Automatic role rule scan failed", StringComparison.Ordinal));
        Assert.Equal(new[] { MemberId }, await GrantsAsync(host, VeteranRoleId));
    }

    /// <summary>
    /// Regression for CAND-23: the periodic scan reads the local roster
    /// populated by ClanUserAdded (carrying is_bot), so neither Monze itself
    /// nor any other observed bot is ever granted a role, and a removed member
    /// is skipped too.
    /// </summary>
    [DbFact]
    [Req("REQ-ROLE-001")]
    public async Task The_periodic_scan_never_grants_a_role_to_monze_itself()
    {
        await using var host = await E2EActions.StartAsync("role_self");
        var mark = await E2EOracles.MarkAsync(host);
        var rule = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role join Developer");
        var on = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role on");

        var future = DateTimeOffset.UtcNow.AddMinutes(1);
        await SeedRosterMemberAsync(host, Member2Id, isBot: false, future);
        await SeedRosterMemberAsync(host, BotId, isBot: true, future);
        await SeedRosterMemberAsync(host, MemberId, isBot: false, future);
        await host.Inbound.UserRemovedAsync(ClanId, MemberId);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT count(*) FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user AND left_at IS NOT NULL;", ("clan", ClanId), ("user", MemberId)) == 1,
            "removed member to be marked left");
        await host.Inbound.UserAddedAsync(ClanId, OtherBotId, isBot: true);

        // The scan grants member by member; let it finish before checking that it stays quiet.
        await host.Recorder.WaitForAsync(static action => action.Kind == SimActionKind.RoleAssignment, E2EOracles.Timeout, mark.Sequence);
        await host.Recorder.WaitForQuietAsync(TimeSpan.FromSeconds(1.5), E2EOracles.Timeout);
        await ScanQuietAsync(host);
        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of((rule, ResponseKind.Ephemeral), (on, ResponseKind.Ephemeral)));
        var granted = host.Recorder.Since(mark.Sequence)
            .Where(static action => action.Kind == SimActionKind.RoleAssignment)
            .SelectMany(static action => action.AddedUserIds)
            .ToList();
        Assert.Equal(new[] { Member2Id }, granted.Distinct());
        Assert.DoesNotContain(BotId, granted);
        Assert.DoesNotContain(OtherBotId, granted);
        Assert.DoesNotContain(MemberId, granted);
        Assert.DoesNotContain(BotId, await GrantsAsync(host, DeveloperRoleId));
        Assert.DoesNotContain(OtherBotId, await GrantsAsync(host, DeveloperRoleId));
        Assert.DoesNotContain(MemberId, await GrantsAsync(host, DeveloperRoleId));
    }

    [DbFact]
    [Req("REQ-ROLE-001")]
    [Covers("btn:monze_role_toggle", "btn:monze_role_refresh", "btn:monze_role_help", "btn:monze_role_remove:")]
    public async Task Role_dashboard_toggles_automation_removes_rules_and_rejects_non_admins_and_forged_clicks()
    {
        await using var host = await E2EActions.StartAsync("role_dashboard", timings: static timings => timings with { RoleScanInterval = TimeSpan.FromHours(1) });
        var mark = await E2EOracles.MarkAsync(host);
        var inputs = new List<InputExpectation>();

        var joinRule = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role join Developer");
        inputs.Add(new(joinRule, ResponseKind.Ephemeral));
        var tenureRule = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role tenure Veteran");
        inputs.Add(new(tenureRule, ResponseKind.Ephemeral));

        var open = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role");
        inputs.Add(new(open, ResponseKind.Ephemeral));
        var dashboard = E2EActions.NewMessageAfter(host, open, GeneralId);
        var card = dashboard.MessageId;
        Assert.Contains("Đang bật tự động cấp vai trò", E2EContent.Visible(dashboard));
        Assert.Contains("Developer", E2EContent.Visible(dashboard));
        Assert.Contains("Veteran", E2EContent.Visible(dashboard));
        Assert.Contains(MonzeButtonId.RoleToggle, E2EContent.Buttons(dashboard));
        Assert.Contains(MonzeButtonId.RoleRemoveFor(RoleRuleKind.OnJoin, DeveloperRoleId), E2EContent.Buttons(dashboard));
        Assert.Contains(MonzeButtonId.RoleRemoveFor(RoleRuleKind.Tenure, VeteranRoleId), E2EContent.Buttons(dashboard));

        var toggleOff = await E2EActions.ClickAsync(host, GeneralId, card, OwnerId, MonzeButtonId.RoleToggle);
        inputs.Add(new(toggleOff, ResponseKind.Update));
        Assert.Contains("Đang tắt tự động cấp vai trò", E2EContent.Visible(E2EActions.LastUpdateAfter(host, toggleOff, card)));
        Assert.False(await host.ScalarAsync<bool>("SELECT role_enabled FROM clan_settings WHERE clan_id = @clan;", ("clan", ClanId)));

        var toggleOn = await E2EActions.ClickAsync(host, GeneralId, card, OwnerId, MonzeButtonId.RoleToggle);
        inputs.Add(new(toggleOn, ResponseKind.Update));
        Assert.Contains("Đang bật tự động cấp vai trò", E2EContent.Visible(E2EActions.LastUpdateAfter(host, toggleOn, card)));
        Assert.True(await host.ScalarAsync<bool>("SELECT role_enabled FROM clan_settings WHERE clan_id = @clan;", ("clan", ClanId)));

        var removeJoin = await E2EActions.ClickAsync(host, GeneralId, card, OwnerId, MonzeButtonId.RoleRemoveFor(RoleRuleKind.OnJoin, DeveloperRoleId));
        inputs.Add(new(removeJoin, ResponseKind.Update));
        var afterRemove = E2EActions.LastUpdateAfter(host, removeJoin, card);
        Assert.DoesNotContain("Developer", E2EContent.Visible(afterRemove));
        Assert.Contains("Veteran", E2EContent.Visible(afterRemove));
        Assert.Equal(1L, await host.ScalarAsync<long>("SELECT count(*) FROM role_rule WHERE clan_id = @clan;", ("clan", ClanId)));

        var refresh = await E2EActions.ClickAsync(host, GeneralId, card, OwnerId, MonzeButtonId.RoleRefresh);
        inputs.Add(new(refresh, ResponseKind.Update));
        Assert.Contains("Veteran", E2EContent.Visible(E2EActions.LastUpdateAfter(host, refresh, card)));

        var help = await E2EActions.ClickAsync(host, GeneralId, card, OwnerId, MonzeButtonId.RoleHelp);
        inputs.Add(new(help, ResponseKind.Update));
        Assert.Equal($"{MonzeMessages.TitleHelp} · Vai trò", E2EContent.Parse(E2EActions.LastUpdateAfter(host, help, card)).Embeds![0].Title);

        var memberRole = await E2EActions.CommandAsync(host, GeneralId, MemberId, "*role");
        inputs.Add(new(memberRole, ResponseKind.Ephemeral));
        Assert.Equal($"{MonzeMessages.TitleHelp} · Vai trò", E2EContent.Parse(E2EActions.NewMessageAfter(host, memberRole, GeneralId)).Embeds![0].Title);

        await E2EOracles.AssertAsync(host, mark, new ScenarioExpectation { Inputs = inputs });

        var attack = await E2EOracles.MarkAsync(host, snapshot: true);
        var chat = await E2EActions.IgnoredAsync(host, () => host.Inbound.SayAsync(ClanId, GeneralId, Member2Id, "probe"));
        var forged = await E2EActions.ForgeClickAsync(host, GeneralId, chat.MessageId, OwnerId, MonzeButtonId.RoleToggle);
        await E2EOracles.AssertAsync(host, attack, new ScenarioExpectation
        {
            Inputs = ScenarioExpectation.Of((chat, ResponseKind.None), (forged, ResponseKind.None)).Inputs,
            Unauthorized = true
        });
        Assert.True(await host.ScalarAsync<bool>("SELECT role_enabled FROM clan_settings WHERE clan_id = @clan;", ("clan", ClanId)));

        var closeMark = await E2EOracles.MarkAsync(host);
        var close = await E2EActions.ClickAsync(host, GeneralId, card, OwnerId, MonzeButtonId.HelpClose);
        await E2EOracles.AssertAsync(host, closeMark, ScenarioExpectation.Of((close, ResponseKind.Delete)));
        Assert.True(host.World.FindMessage(card)!.Deleted);
    }

    private static Task<int> SeedRosterMemberAsync(MonzeE2EHost host, long userId, bool isBot, DateTimeOffset joinedAt)
        => host.ScalarAsync<int>(
            """
            INSERT INTO clan_user_profile(clan_id, user_id, is_bot, joined_at, left_at)
            VALUES (@clan, @user, @is_bot, @joined_at, NULL)
            ON CONFLICT (clan_id, user_id) DO UPDATE
            SET is_bot = EXCLUDED.is_bot, joined_at = EXCLUDED.joined_at, left_at = NULL
            RETURNING 1;
            """,
            ("clan", ClanId),
            ("user", userId),
            ("is_bot", isBot),
            ("joined_at", joinedAt));

    /// <summary>Two scan intervals without a new assignment.</summary>
    private static async Task ScanQuietAsync(MonzeE2EHost host)
    {
        var before = host.Recorder.Actions.Count(static action => action.Kind == SimActionKind.RoleAssignment);
        await Task.Delay(TimeSpan.FromSeconds(2.5));
        Assert.Equal(before, host.Recorder.Actions.Count(static action => action.Kind == SimActionKind.RoleAssignment));
    }

    private static string Answer(MonzeE2EHost host, SimPush command)
        => E2EContent.Visible(E2EActions.NewMessageAfter(host, command, GeneralId));

    /// <summary>
    /// Mezon removes a member's roles when they leave. Monze kept its record
    /// of the roles it had granted them, so a member who came back never got
    /// the on-join role again.
    /// </summary>
    [DbFact]
    [Req("REQ-ROLE-001")]
    public async Task A_member_who_left_and_came_back_gets_the_join_role_again()
    {
        await using var host = await E2EActions.StartAsync("role_rejoin", timings: static timings => timings with { RoleScanInterval = TimeSpan.FromHours(1) });
        var mark = await E2EOracles.MarkAsync(host);
        var rule = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role join Developer");
        var on = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*role on");
        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of((rule, ResponseKind.Ephemeral), (on, ResponseKind.Ephemeral)));

        var membership = await E2EOracles.MarkAsync(host);
        await host.Inbound.UserAddedAsync(ClanId, JoinerId);
        await host.Recorder.WaitForAsync(static action => action.Kind == SimActionKind.RoleAssignment, E2EOracles.Timeout, membership.Sequence);
        await E2EActions.WaitUntilAsync(
            host,
            async () => (await GrantsAsync(host, DeveloperRoleId)).SequenceEqual(new[] { JoinerId }),
            "the join role grant to be recorded");

        await host.Inbound.UserRemovedAsync(ClanId, JoinerId);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT count(*) FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user AND left_at IS NOT NULL;", ("clan", ClanId), ("user", JoinerId)) == 1,
            "the joiner to be recorded as gone");
        Assert.Empty(await GrantsAsync(host, DeveloperRoleId));

        var rejoin = await E2EOracles.MarkAsync(host);
        await host.Inbound.UserAddedAsync(ClanId, JoinerId);
        await host.Recorder.WaitForAsync(static action => action.Kind == SimActionKind.RoleAssignment, E2EOracles.Timeout, rejoin.Sequence);
        await E2EOracles.AssertAsync(host, membership, new ScenarioExpectation());
        var assignments = host.Recorder.Since(membership.Sequence).Where(static action => action.Kind == SimActionKind.RoleAssignment).ToList();
        Assert.Equal(2, assignments.Count);
        Assert.All(assignments, static assignment => Assert.Equal(new[] { JoinerId }, assignment.AddedUserIds));
        Assert.Contains(DeveloperRoleId, host.World.FindMember(ClanId, JoinerId)!.RoleIds);
        await E2EActions.WaitUntilAsync(
            host,
            async () => (await GrantsAsync(host, DeveloperRoleId)).SequenceEqual(new[] { JoinerId }),
            "the join role grant to be recorded");
    }

    private static async Task<IReadOnlyList<long>> GrantsAsync(MonzeE2EHost host, long roleId)
        => (await host.RowsAsync(
                "SELECT user_id FROM role_grant WHERE clan_id = @clan AND role_id = @role ORDER BY user_id;",
                ("clan", ClanId),
                ("role", roleId)))
            .Select(static row => (long)row[0]!)
            .ToList();
}
