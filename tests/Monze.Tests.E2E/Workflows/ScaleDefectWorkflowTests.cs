using System.Diagnostics;
using Monze.Application.Commands;
using Monze.Simulator;
using Monze.Testing;
using Monze.Tests.E2E.Harness;
using Xunit;
using Xunit.Abstractions;
using static Monze.Tests.E2E.Harness.AreaWorld;

namespace Monze.Tests.E2E.Workflows;

/// <summary>
/// Scale defects end to end: DEF-04 (regression: one welcome worker for
/// every clan let a slow welcome in clan A delay clan B) and DEF-06 (clan
/// discovery gets at most 100 clans from the platform, so a bot in 150 clans
/// never joins 50 of them).
/// </summary>
public sealed class ScaleDefectWorkflowTests(ITestOutputHelper output)
{
    /// <summary>
    /// Regression for DEF-04: the welcome ingress used to be one bounded
    /// channel with a single reader that awaited every lookup and send inline,
    /// so clan B's welcome waited for clan A's 4 s member lookup. Joins are
    /// now laned by clan (Features/Welcome/MonzeBot.WelcomeIngress.cs, eight
    /// lanes; these two clans hash to different ones): clan B is welcomed
    /// within 1.5 s of its join.
    /// </summary>
    [DbFact]
    [Req("REQ-WEL-003")]
    public async Task A_slow_welcome_in_one_clan_does_not_delay_another_clan()
    {
        await using var host = await WelcomeWorkflowTests.StartWithWelcomeAsync("wf_def04");
        var setup = await E2EOracles.MarkAsync(host);
        var otherOn = await E2EActions.CommandAsync(host, OtherGeneralId, OutsiderId, "*welcome on", clanId: OtherClanId);
        await E2EOracles.AssertAsync(host, setup, ScenarioExpectation.Of((otherOn, ResponseKind.Ephemeral)));

        var mark = await E2EOracles.MarkAsync(host);
        host.Simulator.Faults.Delay(SimOperations.ListRoles, TimeSpan.FromSeconds(4));
        await host.Inbound.UserAddedAsync(ClanId, JoinerId);

        // The SDK dispatches pushes without ordering; join B once A's welcome is under way.
        await E2EActions.WaitForLogsAsync(host, static entry => entry.Message.StartsWith("Welcome target channel resolved", StringComparison.Ordinal), 1);
        var joinedB = Stopwatch.StartNew();
        await host.Inbound.UserAddedAsync(OtherClanId, Member2Id);
        var welcomeB = await host.Recorder.WaitForAsync(static action => action.Kind == SimActionKind.SendMessage && action.ClanId == OtherClanId, TimeSpan.FromSeconds(15), mark.Sequence);
        var latency = joinedB.Elapsed;
        await host.Recorder.WaitForAsync(static action => action.Kind == SimActionKind.SendMessage && action.ClanId == ClanId, TimeSpan.FromSeconds(15), mark.Sequence);
        output.WriteLine($"clan B welcome latency: {latency.TotalMilliseconds:0} ms");

        Assert.True(latency < TimeSpan.FromSeconds(1.5), $"Clan B waited {latency.TotalMilliseconds:0} ms.");
        await E2EOracles.AssertAsync(host, mark, new ScenarioExpectation { OtherOutputs = 2 });
        Assert.Equal(OtherGeneralId, welcomeB.ChannelId);
        Assert.Equal(MonzeMessages.DefaultWelcomeText, E2EContent.Parse(welcomeB).Text);
        await E2EOracles.AssertInvariantsAsync(host);
    }

    /// <summary>
    /// DEF-06: mezon-api answers ListClanDescs with at most 100 clans and
    /// ignores limit and cursor (server/core_clan_desc.go: LIMIT 100 without
    /// ORDER BY, cached per user), and the simulator caps it the same way
    /// (ClanDiscoveryLimit = 100). Regression: Monze used to take a list of
    /// 100 as untrustworthy and register none of it, so on a fresh database
    /// the owner of a joined clan was refused every admin command; the 100
    /// listed clans are now registered and their owners served. Still open
    /// (platform): the other 50 are never discovered.
    /// </summary>
    [DbFact]
    [Req("REQ-CONN-001")]
    public async Task A_bot_in_150_clans_registers_the_100_listed_and_never_sees_50_DEF_06()
    {
        const int clans = 150;
        const long firstClan = 1_840_000_000_100_000_000L;
        const long firstChannel = 1_840_000_000_200_000_000L;
        var world = new SimWorld()
            .WithBot(BotId, "monze-area", E2ECanaries.MezonToken, "Monze")
            .User(OwnerId, "owner", "Clan Owner");
        for (var i = 0; i < clans; i++)
        {
            world.Clan(firstClan + i, $"Scale Clan {i:000}", OwnerId)
                .TextChannel(firstChannel + i, "general");
        }

        await using var host = await E2EActions.StartAsync("wf_def06", world);
        var mark = await E2EOracles.MarkAsync(host);
        var session = Assert.Single(host.OwnSessions);
        var registered = await host.ScalarAsync<long>("SELECT count(*) FROM clan_registry;");
        output.WriteLine($"registered {registered}, joined {session.JoinedClans.Count} of {clans}");
        var on = await E2EActions.CommandAsync(host, firstChannel, OwnerId, "*welcome on", clanId: firstClan);
        var answer = E2EContent.Visible(E2EActions.NewMessageAfter(host, on, firstChannel));

        Assert.Equal(100L, registered);
        Assert.Equal(100, session.JoinedClans.Count);
        Assert.Contains(MonzeMessages.WelcomeEnabled, answer);
        Assert.Single(host.Logs.Entries, static entry => entry.Message.StartsWith("Mezon clan discovery returned the server's cap", StringComparison.Ordinal));
        KnownDefect.ExpectFailure("DEF-06", () =>
        {
            Assert.Equal(clans, registered);
            Assert.Equal(clans, session.JoinedClans.Count);
        });
        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of((on, ResponseKind.Ephemeral)));
        await E2EOracles.AssertInvariantsAsync(host);
    }

    [DbFact]
    [Req("REQ-CONN-001")]
    public async Task A_bot_in_150_clans_discovers_all_clans_when_server_paginates_DEF_06()
    {
        const int clans = 150;
        const long firstClan = 1_840_000_000_300_000_000L;
        const long firstChannel = 1_840_000_000_400_000_000L;
        var world = new SimWorld()
            .WithBot(BotId, "monze-area", E2ECanaries.MezonToken, "Monze")
            .User(OwnerId, "owner", "Clan Owner");
        for (var i = 0; i < clans; i++)
        {
            world.Clan(firstClan + i, $"Paged Clan {i:000}", OwnerId)
                .TextChannel(firstChannel + i, "general");
        }

        await using var host = await E2EActions.StartAsync(
            "wf_def06_paged",
            world,
            simulatorOptions: new MezonSimulatorOptions { SupportsClanPagination = true });
        var session = Assert.Single(host.OwnSessions);
        var registered = await host.ScalarAsync<long>("SELECT count(*) FROM clan_registry;");

        Assert.Equal(clans, registered);
        Assert.Equal(clans, session.JoinedClans.Count);
        Assert.DoesNotContain(host.Logs.Entries, static entry => entry.Message.StartsWith("Mezon clan discovery returned the server's cap", StringComparison.Ordinal));
        await E2EOracles.AssertInvariantsAsync(host);
    }

    /// <summary>
    /// The SDK keeps clans in an LRU cache of Mezon:CacheCapacity entries and
    /// refetches an evicted clan only from the first ListClanDescs page. With
    /// 700 clans joined in id order, the clans joined first fall out of a
    /// 512-entry cache; those past the first page of 100 cannot come back,
    /// so their commands failed.
    /// </summary>
    [DbFact]
    [Req("REQ-CONN-001")]
    public async Task A_bot_in_700_clans_answers_commands_in_every_clan()
    {
        const int clans = 700;
        const long firstClan = 1_840_000_000_500_000_000L;
        const long firstChannel = 1_840_000_000_600_000_000L;
        var world = new SimWorld()
            .WithBot(BotId, "monze-area", E2ECanaries.MezonToken, "Monze")
            .User(OwnerId, "owner", "Clan Owner");
        for (var i = 0; i < clans; i++)
        {
            world.Clan(firstClan + i, $"Large Clan {i:000}", OwnerId)
                .TextChannel(firstChannel + i, "general");
        }

        await using var host = await E2EActions.StartAsync(
            "wf_700_clans",
            world,
            simulatorOptions: new MezonSimulatorOptions { SupportsClanPagination = true });
        Assert.Equal(clans, Assert.Single(host.OwnSessions).JoinedClans.Count);
        var mark = await E2EOracles.MarkAsync(host);
        var commands = new List<(SimPush Command, long Channel)>();
        foreach (var index in new[] { 0, 150, clans - 1 })
        {
            commands.Add((await E2EActions.CommandAsync(host, firstChannel + index, OwnerId, "*welcome on", clanId: firstClan + index), firstChannel + index));
        }

        await E2EOracles.AssertAsync(host, mark, new ScenarioExpectation
        {
            Inputs = commands.Select(static item => new InputExpectation(item.Command, ResponseKind.Ephemeral)).ToList()
        });
        Assert.All(commands, item => Assert.Contains(
            MonzeMessages.WelcomeEnabled,
            E2EContent.Visible(E2EActions.NewMessageAfter(host, item.Command, item.Channel))));
    }

    /// <summary>
    /// Discovery pages past 100 clans and knows when the list is cut short,
    /// but the deactivation step still took any list of 100 clans or more
    /// for an incomplete one, so a clan that removed Monze stayed active.
    /// </summary>
    [DbFact]
    [Req("REQ-CONN-001")]
    public async Task A_clan_that_removed_monze_is_deactivated_among_more_than_100()
    {
        const int clans = 120;
        const long firstClan = 1_840_000_000_510_000_000L;
        const long firstChannel = 1_840_000_000_610_000_000L;
        const long kicked = firstClan + 7;
        var world = new SimWorld()
            .WithBot(BotId, "monze-area", E2ECanaries.MezonToken, "Monze")
            .User(OwnerId, "owner", "Clan Owner");
        for (var i = 0; i < clans; i++)
        {
            world.Clan(firstClan + i, $"Large Clan {i:000}", OwnerId)
                .TextChannel(firstChannel + i, "general");
        }

        await using var first = await E2EActions.StartAsync(
            "wf_120_kicked",
            world,
            simulatorOptions: new MezonSimulatorOptions { SupportsClanPagination = true });
        Assert.Equal(clans, Assert.Single(first.OwnSessions).JoinedClans.Count);
        await first.StopHostAsync();

        Assert.True(first.Simulator.World.RemoveMember(kicked, BotId));
        await using var second = await E2EActions.StartAsync("wf_120_kicked_2", database: first.Database, simulator: first.Simulator, dataDirectory: first.DataDirectory);
        await E2EActions.WaitUntilAsync(
            second,
            async () => await second.ScalarAsync<string>("SELECT inactive_reason FROM clan_registry WHERE clan_id = @clan;", ("clan", kicked)) == "not returned by complete discovery",
            "the clan that removed Monze to be marked inactive");
        Assert.Equal(clans - 1, await second.ScalarAsync<long>("SELECT count(*) FROM clan_registry WHERE inactive_reason IS NULL;"));
    }

    /// <summary>
    /// Every reconnect cleared the welcome channels discovery had read, and
    /// the fallback only finds a clan on the first page of 100, so after a
    /// reconnect a clan further on welcomed newcomers in its first text
    /// channel instead of its welcome channel.
    /// </summary>
    [DbFact]
    [Req("REQ-WEL-003")]
    public async Task After_a_reconnect_a_clan_past_the_first_100_welcomes_in_its_welcome_channel()
    {
        const int clans = 120;
        const int index = 110;
        const long firstClan = 1_840_000_000_520_000_000L;
        const long firstChannel = 1_840_000_000_620_000_000L;
        const long welcomeChannel = 1_840_000_000_630_000_000L;
        var world = new SimWorld()
            .WithBot(BotId, "monze-area", E2ECanaries.MezonToken, "Monze")
            .User(OwnerId, "owner", "Clan Owner")
            .User(JoinerId, "joiner", "New Joiner");
        for (var i = 0; i < clans; i++)
        {
            var clan = world.Clan(firstClan + i, $"Large Clan {i:000}", OwnerId)
                .TextChannel(firstChannel + i, "general");
            if (i == index)
            {
                clan.TextChannel(welcomeChannel, "welcome").WelcomeChannel(welcomeChannel);
            }
        }

        await using var host = await E2EActions.StartAsync(
            "wf_120_welcome",
            world,
            simulatorOptions: new MezonSimulatorOptions { SupportsClanPagination = true });
        var on = await E2EActions.CommandAsync(host, firstChannel + index, OwnerId, "*welcome on", clanId: firstClan + index);
        Assert.Contains(MonzeMessages.WelcomeEnabled, E2EContent.Visible(E2EActions.NewMessageAfter(host, on, firstChannel + index)));

        var reconnect = await E2EOracles.MarkAsync(host);
        Assert.Equal(1, await host.Simulator.Inbound.CloseSocketAsync());
        await host.Recorder.WaitForCountAsync(static action => action.Kind == SimActionKind.ClanJoin, clans, E2EOracles.Timeout, reconnect.Sequence);

        var join = await E2EOracles.MarkAsync(host);
        await host.Inbound.UserAddedAsync(firstClan + index, JoinerId);
        var welcome = await host.Recorder.WaitForAsync(static action => action.Kind == SimActionKind.SendMessage, E2EOracles.Timeout, join.Sequence);
        Assert.Equal(welcomeChannel, welcome.ChannelId);
    }
}
