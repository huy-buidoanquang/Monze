using Monze.Domain;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Infrastructure.Persistence;
using Monze.Testing;
using Xunit;

namespace Monze.Tests;

public class DomainRulesTests
{
    /// <summary>Regression for DEF-06: a capped list still registers the clans it lists, and retires none.</summary>
    [Fact]
    public void Capped_clan_list_inserts_what_it_lists_and_drops_nothing()
    {
        var known = new[] { new KnownClan(1, 10) };
        var listed = new[] { new ClanScanItem(2, 20) };
        var merged = ClanDiscovery.Merge(known, listed);
        Assert.Equal(ClanScanDisposition.Inserted, Assert.Single(merged).Disposition);
        Assert.True(ClanDiscovery.ListLooksIncomplete(true, listed.Length, known.Length));
    }

    [Fact]
    public void Empty_discovery_does_not_deactivate_known_clans()
    {
        Assert.True(ClanDiscovery.ListLooksIncomplete(false, 0, 1));
        Assert.False(ClanDiscovery.ListLooksIncomplete(false, 0, 0));
    }

    [Fact]
    public void Only_a_discovery_cut_short_is_incomplete_whatever_its_size()
    {
        Assert.False(ClanDiscovery.ListLooksIncomplete(false, 150, 150));
        Assert.True(ClanDiscovery.ListLooksIncomplete(true, 100, 150));
    }

    [Fact]
    public void Clan_join_plan_retries_only_failed_or_new_clans_after_discovery()
    {
        var clans = new[]
        {
            new KnownClan(1, 10),
            new KnownClan(2, 20),
            new KnownClan(3, 30)
        };

        var pending = ClanDiscovery.PendingJoins(clans, new HashSet<long> { 1, 3 });

        var clan = Assert.Single(pending);
        Assert.Equal(2, clan.ClanId);
        Assert.Equal(20, clan.OwnerId);
    }

    [Theory]
    [InlineData(OutboxKind.Announcement, false, 0, OutboxAction.Send)]
    [InlineData(OutboxKind.Announcement, false, 1, OutboxAction.Send)]
    [InlineData(OutboxKind.Announcement, false, OutboxPolicy.MaxAttempts - 1, OutboxAction.Send)]
    [InlineData(OutboxKind.Announcement, false, OutboxPolicy.MaxAttempts, OutboxAction.HoldForAdmin)]
    [InlineData(OutboxKind.MeetingSummary, true, 0, OutboxAction.AlreadyDelivered)]
    public void Outbox_policy(OutboxKind kind, bool hasId, int attempts, OutboxAction expected)
        => Assert.Equal(expected, OutboxPolicy.Decide(kind, hasId, attempts));

    [Fact]
    public void Meeting_parser_accepts_now()
    {
        Assert.True(MeetingCommandParser.TryParse(["now"], out var request));
        Assert.Equal(MeetingScheduleKind.Now, request!.Kind);
        Assert.False(MeetingCommandParser.TryParse(["later"], out _));
    }

    [Fact]
    public void Meeting_parser_is_case_insensitive_without_normalizing_input()
    {
        Assert.True(MeetingCommandParser.TryParse(["DAILY", "09:00", "local"], out var request));
        Assert.Equal(MeetingScheduleKind.Daily, request!.Kind);
        Assert.Equal("09:00 local", request.WhenText);
    }

    [Fact]
    public void Meeting_parser_rejects_removed_repeat_syntax()
    {
        Assert.False(MeetingCommandParser.TryParse(
            ["Sprint", "Review", "28/09/2026", "18:30", "repeat", "30"],
            out _));
    }

    [Theory]
    [InlineData("once", MeetingScheduleKind.Once)]
    [InlineData("daily", MeetingScheduleKind.Daily)]
    [InlineData("weekly", MeetingScheduleKind.Weekly)]
    public void Meeting_parser_accepts_named_schedule_suffix(string suffix, MeetingScheduleKind expected)
    {
        Assert.True(MeetingCommandParser.TryParse(
            ["Team", "Sync", "28/09/2026", "18:30", suffix],
            out var request));

        Assert.Equal(expected, request!.Kind);
    }

    [Theory]
    [InlineData("Daily")]
    [InlineData("Weekly")]
    [InlineData("Once")]
    public void Meeting_parser_allows_a_named_schedule_to_start_with_a_frequency_keyword(string name)
    {
        Assert.True(MeetingCommandParser.TryParse(
            [name, "04/10/2026", "18:30", "once"],
            out var request));

        Assert.Equal(name, request!.Name);
        Assert.Equal(MeetingScheduleKind.Once, request.Kind);
        Assert.Equal("04/10/2026 18:30", request.WhenText);
    }

    [Fact]
    public void Meeting_parser_accepts_cancel_id_and_rejects_invalid_ids()
    {
        Assert.True(MeetingCommandParser.TryParse(["cancel", "42"], out var request));
        Assert.Equal(42, request!.CancelScheduleId);
        Assert.False(MeetingCommandParser.TryParse(["cancel", "0"], out _));
        Assert.False(MeetingCommandParser.TryParse(["cancel", "abc"], out _));
    }

    [Fact]
    public void Meeting_schedule_calculator_accepts_vietnamese_date_format()
    {
        var now = new DateTimeOffset(2026, 9, 28, 8, 0, 0, TimeSpan.Zero);
        var ok = MeetingScheduleCalculator.TryGetNext(
            MeetingScheduleKind.Once,
            "29/09/2026 18:30",
            "Asia/Ho_Chi_Minh",
            now,
            out var next,
            out var error);

        Assert.True(ok, error);
        Assert.Equal(11, next.Hour);
        Assert.Equal(30, next.Minute);
    }

    [Fact]
    public void Daily_meeting_schedule_uses_future_local_time()
    {
        var now = new DateTimeOffset(2026, 9, 26, 10, 0, 0, TimeSpan.Zero);
        var ok = MeetingScheduleCalculator.TryGetNext(
            MeetingScheduleKind.Daily,
            "18:00",
            "Asia/Ho_Chi_Minh",
            now,
            out var next,
            out var error);

        Assert.True(ok, error);
        Assert.Equal(11, next.Hour);
        Assert.True(next > now);
    }

    [Fact]
    public void Once_meeting_schedule_rejects_past_time()
    {
        var ok = MeetingScheduleCalculator.TryGetNext(
            MeetingScheduleKind.Once,
            "2020-01-01 18:00",
            "Asia/Ho_Chi_Minh",
            DateTimeOffset.UtcNow,
            out _,
            out var error);

        Assert.False(ok);
        Assert.Contains("tương lai", error, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("sun", DayOfWeek.Sunday)]
    [InlineData("sunday", DayOfWeek.Sunday)]
    [InlineData("cn", DayOfWeek.Sunday)]
    [InlineData("mon", DayOfWeek.Monday)]
    [InlineData("monday", DayOfWeek.Monday)]
    [InlineData("t2", DayOfWeek.Monday)]
    [InlineData("tue", DayOfWeek.Tuesday)]
    [InlineData("tuesday", DayOfWeek.Tuesday)]
    [InlineData("t3", DayOfWeek.Tuesday)]
    [InlineData("wed", DayOfWeek.Wednesday)]
    [InlineData("wednesday", DayOfWeek.Wednesday)]
    [InlineData("t4", DayOfWeek.Wednesday)]
    [InlineData("thu", DayOfWeek.Thursday)]
    [InlineData("thursday", DayOfWeek.Thursday)]
    [InlineData("t5", DayOfWeek.Thursday)]
    [InlineData("fri", DayOfWeek.Friday)]
    [InlineData("Friday", DayOfWeek.Friday)]
    [InlineData("t6", DayOfWeek.Friday)]
    [InlineData("sat", DayOfWeek.Saturday)]
    [InlineData("saturday", DayOfWeek.Saturday)]
    [InlineData("T7", DayOfWeek.Saturday)]
    public void Weekly_meeting_schedule_reads_every_day_name(string day, DayOfWeek expected)
    {
        var ok = MeetingScheduleCalculator.TryGetNext(
            MeetingScheduleKind.Weekly,
            $"{day} 18:00",
            "Asia/Ho_Chi_Minh",
            new DateTimeOffset(2026, 9, 26, 10, 0, 0, TimeSpan.Zero),
            out var next,
            out var error);

        Assert.True(ok, error);
        var local = TimeZoneInfo.ConvertTime(next, TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"));
        Assert.Equal(expected, local.DayOfWeek);
        Assert.Equal(18, local.Hour);
    }

    [Fact]
    public void Meeting_schedule_calculator_rejects_a_missing_time_an_unknown_zone_day_or_kind()
    {
        var now = new DateTimeOffset(2026, 9, 26, 10, 0, 0, TimeSpan.Zero);

        Assert.False(MeetingScheduleCalculator.TryGetNext(MeetingScheduleKind.Daily, " ", "Asia/Ho_Chi_Minh", now, out _, out var missing));
        Assert.Equal("Thiếu thời điểm.", missing);
        Assert.False(MeetingScheduleCalculator.TryGetNext(MeetingScheduleKind.Daily, "18:00", "Mars/Olympus_Mons", now, out _, out var zone));
        Assert.Contains("Mars/Olympus_Mons", zone, StringComparison.Ordinal);
        Assert.False(MeetingScheduleCalculator.TryGetNext(MeetingScheduleKind.Weekly, "someday 18:00", "Asia/Ho_Chi_Minh", now, out _, out var day));
        Assert.Contains("weekly 1 18:00", day, StringComparison.Ordinal);
        Assert.False(MeetingScheduleCalculator.TryGetNext((MeetingScheduleKind)99, "18:00", "Asia/Ho_Chi_Minh", now, out _, out _));
    }

    [Fact]
    public void A_repeating_meeting_without_a_time_is_not_parsed()
    {
        Assert.False(MeetingCommandParser.TryParse(["daily"], out _));
        Assert.False(MeetingCommandParser.TryParse(["weekly"], out _));
    }

    [Fact]
    public void An_unknown_role_rule_kind_has_no_storage_name()
    {
        Assert.Throws<ArgumentOutOfRangeException>(static () => RoleRules.ToStorageName((RoleRuleKind)99));
    }

    [Fact]
    public void Ai_execution_limits_are_normalized()
    {
        var options = new AiExecutionOptions(0, 1, 999).Normalize();

        Assert.Equal(1, options.DailyTokenCap);
        Assert.Equal(256, options.MaxInputCharacters);
        Assert.Equal(128, options.MaxConcurrentRequests);
    }

    [Fact]
    public void Gap_note_is_explicit()
    {
        Assert.Contains("thiếu", MessageGap.CoverageNote(true), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(string.Empty, MessageGap.CoverageNote(false));
    }

    [Fact]
    public void Maintenance_connection_keeps_the_password()
    {
        var builder = new Npgsql.NpgsqlConnectionStringBuilder("Host=127.0.0.1;Database=monze_new;Username=postgres;Password=abc#def");
        builder.Database = "postgres";
        builder.PersistSecurityInfo = true;
        var roundTrip = new Npgsql.NpgsqlConnectionStringBuilder(builder.ConnectionString);
        Assert.Equal("postgres", roundTrip.Database);
        Assert.Equal("abc#def", roundTrip.Password);
    }

    [Fact]
    public void Database_name_is_quoted_for_create_database()
    {
        Assert.Equal("\"monze\"", PostgresMigrator.QuoteIdentifier("monze"));
        Assert.Equal("\"monze\"\"db\"", PostgresMigrator.QuoteIdentifier("monze\"db"));
    }

    [Fact]
    public void Ho_Chi_Minh_converts_without_dst_gap()
    {
        var ok = LocalSchedule.TryToUtc(new DateOnly(2026, 9, 26), new TimeOnly(18, 0), "Asia/Ho_Chi_Minh", out var utc, out var note);
        Assert.True(ok);
        Assert.Null(note);
        Assert.Equal(11, utc.Hour);
    }

    [Fact]
    public void Command_options_can_remove_the_monze_root()
    {
        var options = new MonzeCommandOptions("*", null);

        Assert.Equal("*role", options.Command(MonzeCommandNames.Role));
        Assert.Equal("*help", options.HelpCommand);
    }

    [Fact]
    public void Command_options_can_remove_the_prefix()
    {
        var options = new MonzeCommandOptions(string.Empty, null);

        Assert.Equal("role", options.Command(MonzeCommandNames.Role));
        Assert.Equal("help", options.HelpCommand);
    }

    [Fact]
    public void Command_rate_limiter_is_scoped_to_clan_and_user()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 10, 9, 0, 0, 0, TimeSpan.Zero));
        var limiter = new MonzeCommandRateLimiter(new MonzeRateLimitOptions(
            UserLimit: 1,
            UserWindow: TimeSpan.FromMinutes(1),
            AiLimit: 1,
            AiWindow: TimeSpan.FromMinutes(1),
            MeetingLimit: 1,
            MeetingWindow: TimeSpan.FromMinutes(1),
            AdminLimit: 1,
            AdminWindow: TimeSpan.FromMinutes(1),
            MaxEntries: 16), time);

        Assert.True(limiter.TryAcquire(1, 10, MonzeCommandNames.Role, out _));
        Assert.False(limiter.TryAcquire(1, 10, MonzeCommandNames.Role, out var retry));
        Assert.True(retry > TimeSpan.Zero);
        Assert.True(limiter.TryAcquire(2, 10, MonzeCommandNames.Role, out _));
    }

    /// <summary>Regression for DEF-10: a wall-clock jump neither ends a window early nor extends a lockout.</summary>
    [Fact]
    public void Command_rate_limiter_ignores_wall_clock_jumps()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 10, 9, 0, 0, 0, TimeSpan.Zero));
        var limiter = new MonzeCommandRateLimiter(new MonzeRateLimitOptions(
            UserLimit: 1,
            UserWindow: TimeSpan.FromSeconds(10),
            AiLimit: 1,
            AiWindow: TimeSpan.FromSeconds(10),
            MeetingLimit: 1,
            MeetingWindow: TimeSpan.FromSeconds(10),
            AdminLimit: 1,
            AdminWindow: TimeSpan.FromSeconds(10),
            MaxEntries: 16), time);

        Assert.True(limiter.TryAcquire(1, 10, MonzeCommandNames.Role, out _));
        time.JumpWallClock(TimeSpan.FromHours(2));
        Assert.False(limiter.TryAcquire(1, 10, MonzeCommandNames.Role, out var retry));
        Assert.Equal(TimeSpan.FromSeconds(10), retry);

        time.JumpWallClock(TimeSpan.FromHours(-4));
        time.Advance(TimeSpan.FromSeconds(10));
        Assert.True(limiter.TryAcquire(1, 10, MonzeCommandNames.Role, out _));
    }

    [Fact]
    public void Command_rate_limiter_removes_expired_entry_before_capacity_check()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 10, 9, 0, 0, 0, TimeSpan.Zero));
        var limiter = new MonzeCommandRateLimiter(new MonzeRateLimitOptions(
            UserLimit: 1,
            UserWindow: TimeSpan.FromSeconds(10),
            AiLimit: 1,
            AiWindow: TimeSpan.FromSeconds(10),
            MeetingLimit: 1,
            MeetingWindow: TimeSpan.FromSeconds(10),
            AdminLimit: 1,
            AdminWindow: TimeSpan.FromSeconds(10),
            MaxEntries: 1), time);

        Assert.True(limiter.TryAcquire(1, 1, MonzeCommandNames.Role, out _));
        time.Advance(TimeSpan.FromSeconds(11));
        Assert.True(limiter.TryAcquire(2, 2, MonzeCommandNames.Role, out _));
    }

    [Fact]
    public void Command_rate_limiter_isolated_by_command_within_same_policy_group()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 10, 9, 0, 0, 0, TimeSpan.Zero));
        var limiter = new MonzeCommandRateLimiter(new MonzeRateLimitOptions(
            UserLimit: 2,
            UserWindow: TimeSpan.FromMinutes(1),
            AiLimit: 2,
            AiWindow: TimeSpan.FromMinutes(1),
            MeetingLimit: 2,
            MeetingWindow: TimeSpan.FromMinutes(1),
            AdminLimit: 1,
            AdminWindow: TimeSpan.FromMinutes(1),
            MaxEntries: 16), time);

        Assert.True(limiter.TryAcquire(1, 10, MonzeCommandNames.Welcome, out _));
        Assert.True(limiter.TryAcquire(1, 10, MonzeCommandNames.Setup, out _));
        Assert.False(limiter.TryAcquire(1, 10, MonzeCommandNames.Welcome, out _));
    }

    [Fact]
    public void Command_rate_limiter_normalizes_command_before_selecting_policy()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 10, 9, 0, 0, 0, TimeSpan.Zero));
        var limiter = new MonzeCommandRateLimiter(new MonzeRateLimitOptions(
            UserLimit: 10,
            UserWindow: TimeSpan.FromMinutes(1),
            AiLimit: 10,
            AiWindow: TimeSpan.FromMinutes(1),
            MeetingLimit: 10,
            MeetingWindow: TimeSpan.FromMinutes(1),
            AdminLimit: 1,
            AdminWindow: TimeSpan.FromMinutes(1),
            MaxEntries: 16), time);

        Assert.True(limiter.TryAcquire(1, 10, " WELCOME ", out _));
        Assert.False(limiter.TryAcquire(1, 10, "WELCOME", out _));
    }

    [Fact]
    public void Top_level_summary_uses_the_meeting_bucket_instead_of_the_ai_bucket()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 10, 9, 0, 0, 0, TimeSpan.Zero));
        var limiter = new MonzeCommandRateLimiter(new MonzeRateLimitOptions(
            UserLimit: 8,
            UserWindow: TimeSpan.FromSeconds(10),
            AiLimit: 5,
            AiWindow: TimeSpan.FromMinutes(1),
            MeetingLimit: 1,
            MeetingWindow: TimeSpan.FromSeconds(10),
            AdminLimit: 5,
            AdminWindow: TimeSpan.FromMinutes(1),
            MaxEntries: 100), time);

        Assert.True(limiter.TryAcquire(1, 10, MonzeCommandNames.Summary, out _));
        Assert.False(limiter.TryAcquire(1, 10, MonzeCommandNames.Summary, out _));
        Assert.True(limiter.TryAcquire(1, 10, MonzeCommandNames.Ai, out _));
        Assert.True(limiter.TryAcquire(1, 10, MonzeCommandNames.Ai, out _));
    }

    [Fact]
    public void Command_rate_limiter_reuses_typed_key_without_hotpath_allocation()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 10, 9, 0, 0, 0, TimeSpan.Zero));
        var limiter = new MonzeCommandRateLimiter(new MonzeRateLimitOptions(
            UserLimit: 10_000,
            UserWindow: TimeSpan.FromMinutes(1),
            AiLimit: 10_000,
            AiWindow: TimeSpan.FromMinutes(1),
            MeetingLimit: 10_000,
            MeetingWindow: TimeSpan.FromMinutes(1),
            AdminLimit: 10_000,
            AdminWindow: TimeSpan.FromMinutes(1),
            MaxEntries: 16), time);
        Assert.True(limiter.TryAcquire(1, 10, MonzeCommandNames.Role, out _));

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < 1000; i++)
        {
            Assert.True(limiter.TryAcquire(1, 10, MonzeCommandNames.Role, out _));
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Command_rate_limiter_evicts_expired_entries_and_rejects_full_table_without_allocation()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 10, 9, 0, 0, 0, TimeSpan.Zero));
        var limiter = new MonzeCommandRateLimiter(new MonzeRateLimitOptions(
            UserLimit: 2,
            UserWindow: TimeSpan.FromSeconds(10),
            AiLimit: 2,
            AiWindow: TimeSpan.FromSeconds(10),
            MeetingLimit: 2,
            MeetingWindow: TimeSpan.FromSeconds(10),
            AdminLimit: 2,
            AdminWindow: TimeSpan.FromSeconds(10),
            MaxEntries: 4), time);

        Assert.True(limiter.TryAcquire(1, 1, MonzeCommandNames.Role, out _));
        time.Advance(TimeSpan.FromSeconds(2));
        Assert.True(limiter.TryAcquire(1, 2, MonzeCommandNames.Role, out _));
        Assert.True(limiter.TryAcquire(1, 3, MonzeCommandNames.Role, out _));
        Assert.True(limiter.TryAcquire(1, 4, MonzeCommandNames.Role, out _));
        Assert.False(limiter.TryAcquire(1, 5, MonzeCommandNames.Role, out _));

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 200; i++)
        {
            Assert.False(limiter.TryAcquire(1, 100 + i, MonzeCommandNames.Role, out _));
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        time.Advance(TimeSpan.FromSeconds(9));
        Assert.True(limiter.TryAcquire(1, 5, MonzeCommandNames.Role, out _));

        Assert.True(limiter.TryAcquire(1, 2, MonzeCommandNames.Role, out _));
        time.Advance(TimeSpan.FromSeconds(11));
        Assert.True(limiter.TryAcquire(1, 2, MonzeCommandNames.Role, out _));
        Assert.True(limiter.TryAcquire(1, 6, MonzeCommandNames.Composer, out _));
        Assert.True(limiter.TryAcquire(1, 7, MonzeCommandNames.Simplify, out _));
        Assert.True(limiter.TryAcquire(1, 8, MonzeCommandNames.Monze, out _));

        var defaultLimiter = new MonzeCommandRateLimiter();
        Assert.True(defaultLimiter.TryAcquire(1, 1, MonzeCommandNames.Help, out _));
    }

    [Fact]
    public void Role_rule_aliases_and_conditions_are_explicit()
    {
        Assert.True(RoleRules.TryParseKind("join", out var join));
        Assert.Equal(RoleRuleKind.OnJoin, join);
        Assert.False(RoleRules.TryParseKind("points", out _));
        Assert.False(RoleRules.TryParseKind("min_points", out _));
        Assert.False(RoleRules.TryParseKind("self_select", out _));
        Assert.False(RoleRules.TryParseKind("existing_role", out _));
    }

    [Fact]
    public void Automatic_role_conditions_require_valid_positive_values()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.True(RoleRules.MatchesTenure(now.AddDays(-30), now, TimeSpan.FromDays(30)));
        Assert.False(RoleRules.MatchesTenure(now.AddDays(-29), now, TimeSpan.FromDays(30)));
        Assert.Throws<ArgumentOutOfRangeException>(() => RoleRules.ToStorageName((RoleRuleKind)99));
    }
}
