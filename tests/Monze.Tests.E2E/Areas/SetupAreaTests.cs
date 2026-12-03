using Monze.Application.Commands;
using Monze.Testing;
using Monze.Tests.E2E.Harness;
using Monze.Ui;
using Xunit;
using static Monze.Tests.E2E.Harness.AreaWorld;

namespace Monze.Tests.E2E.Areas;

/// <summary>
/// Setup and delegates: only the owner adds or removes a delegate, a
/// delegate gets admin help, and non-owners, self-delegation and delegating
/// someone outside the clan are refused without changing anything.
/// </summary>
public sealed class SetupAreaTests
{
    [DbFact]
    [Req("REQ-SETUP-001")]
    [Covers("cmd:setup", "msg:DelegateAdded", "msg:DelegateAlreadyExists", "msg:DelegateRemoved", "msg:DelegateNotFound")]
    public async Task Owner_adds_and_removes_a_delegate()
    {
        await using var host = await E2EActions.StartAsync("setup_owner");
        await host.Inbound.UserAddedAsync(ClanId, AdminId);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT count(*) FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user AND left_at IS NULL;", ("clan", ClanId), ("user", AdminId)) == 1,
            "admin member to be recorded in local roster");
        var mark = await E2EOracles.MarkAsync(host);

        var add = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*setup admin add @admin", [AdminId]);
        var addAgain = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*setup admin add @admin", [AdminId]);
        Assert.Equal(1L, await DelegatesAsync(host));
        var adminHelp = await E2EActions.CommandAsync(host, GeneralId, AdminId, "*monze help");
        var remove = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*monze setup admin remove @admin", [AdminId]);
        var removeAgain = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*monze setup admin remove @admin", [AdminId]);

        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of(
            (add, ResponseKind.Ephemeral),
            (addAgain, ResponseKind.Ephemeral),
            (adminHelp, ResponseKind.Ephemeral),
            (remove, ResponseKind.Ephemeral),
            (removeAgain, ResponseKind.Ephemeral)));
        Assert.Contains(MonzeMessages.DelegateAdded, Answer(host, add));
        Assert.Contains(MonzeMessages.DelegateAlreadyExists, Answer(host, addAgain));
        Assert.Equal(
            MonzeHelpCatalog.Commands(MonzeCommandOptions.Default, isAdmin: true, canManageWelcome: true).Select(static entry => entry.Value),
            E2EContent.Parse(E2EActions.NewMessageAfter(host, adminHelp, GeneralId)).Embeds![0].Fields!.Select(static field => field.Value));
        Assert.Contains(MonzeMessages.DelegateRemoved, Answer(host, remove));
        Assert.Contains(MonzeMessages.DelegateNotFound, Answer(host, removeAgain));
        Assert.Equal(0L, await DelegatesAsync(host));
    }

    [DbFact]
    [Req("REQ-SETUP-001")]
    [Covers("msg:OwnerOnly", "msg:OwnerAlreadyAdmin", "msg:DelegateMustBeClanMember")]
    public async Task Non_owners_self_delegation_and_non_members_are_refused()
    {
        await using var host = await E2EActions.StartAsync("setup_refused", seedDelegate: true);
        var mark = await E2EOracles.MarkAsync(host, snapshot: true);

        var byMember = await E2EActions.CommandAsync(host, GeneralId, MemberId, "*setup admin add @member2", [Member2Id]);
        var byDelegate = await E2EActions.CommandAsync(host, GeneralId, AdminId, "*setup admin remove @admin", [AdminId]);
        var self = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*setup admin add @owner", [OwnerId]);
        var outsider = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*setup admin add @outsider", [OutsiderId]);

        await E2EOracles.AssertAsync(host, mark, new ScenarioExpectation
        {
            Inputs = ScenarioExpectation.Of(
                (byMember, ResponseKind.Ephemeral),
                (byDelegate, ResponseKind.Ephemeral),
                (self, ResponseKind.Ephemeral),
                (outsider, ResponseKind.Ephemeral)).Inputs,
            Unauthorized = true
        });
        Assert.Contains(MonzeMessages.OwnerOnly, Answer(host, byMember));
        Assert.Contains(MonzeMessages.OwnerOnly, Answer(host, byDelegate));
        Assert.Contains(MonzeMessages.OwnerAlreadyAdmin, Answer(host, self));
        Assert.Contains(MonzeMessages.DelegateMustBeClanMember, Answer(host, outsider));
        Assert.Equal(1L, await DelegatesAsync(host));
    }

    [DbFact]
    [Req("REQ-SETUP-001")]
    public async Task A_member_removed_from_the_clan_is_refused_as_delegate()
    {
        await using var host = await E2EActions.StartAsync("setup_removed");
        await host.Inbound.UserAddedAsync(ClanId, Member2Id);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT count(*) FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user AND left_at IS NULL;", ("clan", ClanId), ("user", Member2Id)) == 1,
            "member2 to be recorded in local roster");
        await host.Inbound.UserRemovedAsync(ClanId, Member2Id);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT count(*) FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user AND left_at IS NOT NULL;", ("clan", ClanId), ("user", Member2Id)) == 1,
            "member2 removal to be recorded in local roster");

        var mark = await E2EOracles.MarkAsync(host, snapshot: true);
        var addRemoved = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*setup admin add @member2", [Member2Id]);

        await E2EOracles.AssertAsync(host, mark, new ScenarioExpectation
        {
            Inputs = ScenarioExpectation.Of((addRemoved, ResponseKind.Ephemeral)).Inputs,
            Unauthorized = true
        });
        Assert.Contains(MonzeMessages.DelegateMustBeClanMember, Answer(host, addRemoved));
        Assert.Equal(0L, await DelegatesAsync(host));
    }

    [DbFact]
    [Req("REQ-SETUP-001")]
    [Covers("btn:monze_setup_refresh", "btn:monze_setup_help", "btn:monze_setup_remove:")]
    public async Task Setup_dashboard_lists_delegates_removes_via_button_and_blocks_non_owners_and_forged_clicks()
    {
        await using var host = await E2EActions.StartAsync("setup_dashboard");
        await host.Inbound.UserAddedAsync(ClanId, AdminId);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT count(*) FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user AND left_at IS NULL;", ("clan", ClanId), ("user", AdminId)) == 1,
            "admin member to be recorded in local roster");

        var mark = await E2EOracles.MarkAsync(host);
        var inputs = new List<InputExpectation>();

        var add = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*setup admin add @admin", [AdminId]);
        inputs.Add(new(add, ResponseKind.Ephemeral));
        var addCard = E2EActions.NewMessageAfter(host, add, GeneralId);
        Assert.Contains(MonzeButtonId.SetupRefresh, E2EContent.Buttons(addCard));

        var refresh = await E2EActions.ClickAsync(host, GeneralId, addCard.MessageId, OwnerId, MonzeButtonId.SetupRefresh);
        inputs.Add(new(refresh, ResponseKind.Update));
        var dashboard = E2EActions.LastUpdateAfter(host, refresh, addCard.MessageId);
        Assert.Contains("Đang có 1 admin được ủy quyền", E2EContent.Visible(dashboard));
        Assert.Contains(MonzeButtonId.SetupRemoveFor(AdminId), E2EContent.Buttons(dashboard));

        var directOpen = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*setup");
        inputs.Add(new(directOpen, ResponseKind.Ephemeral));
        var directCard = E2EActions.NewMessageAfter(host, directOpen, GeneralId);
        Assert.Contains(MonzeButtonId.SetupRemoveFor(AdminId), E2EContent.Buttons(directCard));

        var help = await E2EActions.ClickAsync(host, GeneralId, directCard.MessageId, OwnerId, MonzeButtonId.SetupHelp);
        inputs.Add(new(help, ResponseKind.Update));
        Assert.Equal($"{MonzeMessages.TitleHelp} · Cấu hình", E2EContent.Parse(E2EActions.LastUpdateAfter(host, help, directCard.MessageId)).Embeds![0].Title);

        await E2EOracles.AssertAsync(host, mark, new ScenarioExpectation { Inputs = inputs });

        var attack = await E2EOracles.MarkAsync(host, snapshot: true);
        var byDelegate = await E2EActions.CommandAsync(host, GeneralId, AdminId, "*setup");
        var byMember = await E2EActions.CommandAsync(host, GeneralId, MemberId, "*setup");
        var chat = await E2EActions.IgnoredAsync(host, () => host.Inbound.SayAsync(ClanId, GeneralId, Member2Id, "probe"));
        var forged = await E2EActions.ForgeClickAsync(host, GeneralId, chat.MessageId, OwnerId, MonzeButtonId.SetupRemoveFor(AdminId));
        await E2EOracles.AssertAsync(host, attack, new ScenarioExpectation
        {
            Inputs = ScenarioExpectation.Of(
                (byDelegate, ResponseKind.Ephemeral),
                (byMember, ResponseKind.Ephemeral),
                (chat, ResponseKind.None),
                (forged, ResponseKind.None)).Inputs,
            Unauthorized = true
        });
        Assert.Contains(MonzeMessages.OwnerOnly, Answer(host, byDelegate));
        Assert.Contains(MonzeMessages.OwnerOnly, Answer(host, byMember));
        Assert.Equal(1L, await DelegatesAsync(host));

        var removeMark = await E2EOracles.MarkAsync(host);
        var removeBtn = await E2EActions.ClickAsync(host, GeneralId, addCard.MessageId, OwnerId, MonzeButtonId.SetupRemoveFor(AdminId));
        var closeBtn = await E2EActions.ClickAsync(host, GeneralId, addCard.MessageId, OwnerId, MonzeButtonId.HelpClose);
        await E2EOracles.AssertAsync(host, removeMark, ScenarioExpectation.Of(
            (removeBtn, ResponseKind.Update),
            (closeBtn, ResponseKind.Delete)));
        Assert.Contains("Chưa có admin được ủy quyền", E2EContent.Visible(E2EActions.LastUpdateAfter(host, removeBtn, addCard.MessageId)));
        Assert.Equal(0L, await DelegatesAsync(host));
        Assert.True(host.World.FindMessage(addCard.MessageId)!.Deleted);
    }

    [DbFact]
    [Req("REQ-SETUP-001")]
    public async Task An_ownership_transfer_gives_owner_rights_to_the_new_owner_and_clears_delegates()
    {
        await using var host = await E2EActions.StartAsync("setup_transfer", seedDelegate: true);
        await host.Inbound.UserAddedAsync(ClanId, Member2Id);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT count(*) FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user AND left_at IS NULL;", ("clan", ClanId), ("user", Member2Id)) == 1,
            "member2 to be recorded in local roster");
        Assert.Equal(1L, await DelegatesAsync(host));

        await host.Inbound.OwnershipTransferredAsync(ClanId, MemberId);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT owner_id FROM clan_registry WHERE clan_id = @clan;", ("clan", ClanId)) == MemberId,
            "the new owner to be recorded");
        Assert.Equal(0L, await DelegatesAsync(host));

        var mark = await E2EOracles.MarkAsync(host);
        var byNewOwner = await E2EActions.CommandAsync(host, GeneralId, MemberId, "*setup admin add @member2", [Member2Id]);
        var byOldOwner = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*setup admin remove @member2", [Member2Id]);
        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of(
            (byNewOwner, ResponseKind.Ephemeral),
            (byOldOwner, ResponseKind.Ephemeral)));
        Assert.Contains(MonzeMessages.DelegateAdded, Answer(host, byNewOwner));
        Assert.Contains(MonzeMessages.OwnerOnly, Answer(host, byOldOwner));
        Assert.Equal(1L, await DelegatesAsync(host));
    }

    private static string Answer(MonzeE2EHost host, Monze.Simulator.SimPush command)
        => E2EContent.Visible(E2EActions.NewMessageAfter(host, command, GeneralId));

    private static Task<long> DelegatesAsync(MonzeE2EHost host)
        => host.ScalarAsync<long>("SELECT count(*) FROM clan_admin WHERE clan_id = @clan;", ("clan", ClanId));
}
