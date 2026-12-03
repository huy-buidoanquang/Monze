using Monze.Application.Commands;
using Monze.Simulator;
using Monze.Testing;
using Monze.Tests.E2E.Harness;
using Xunit;
using static Monze.Tests.E2E.Harness.AreaWorld;

namespace Monze.Tests.E2E.Areas;

/// <summary>
/// Avatar: the caller's own avatar, a member's by username, "not found" for
/// someone outside the clan (in both directions) and "no avatar" for a member
/// without one; profiles are cached per clan only.
/// </summary>
public sealed class AvatarAreaTests
{
    [DbFact]
    [Req("REQ-AVA-001")]
    [Covers("cmd:avatar", "cmd:ava", "cmd:avt", "msg:AvatarNotFound", "msg:AvatarUnavailable")]
    public async Task Avatar_shows_members_of_the_callers_clan_only()
    {
        await using var host = await E2EActions.StartAsync("avatar");
        var mark = await E2EOracles.MarkAsync(host);

        var self = await E2EActions.CommandAsync(host, GeneralId, MemberId, "*avatar");
        var byName = await E2EActions.CommandAsync(host, GeneralId, Member2Id, "*ava member");
        var outsider = await E2EActions.CommandAsync(host, GeneralId, MemberId, "*avatar outsider");
        var noAvatar = await E2EActions.CommandAsync(host, GeneralId, MemberId, "*avt member2");
        var fromOtherClan = await E2EActions.CommandAsync(host, OtherGeneralId, OutsiderId, "*avatar member", clanId: OtherClanId);

        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of(
            (self, ResponseKind.Reply),
            (byName, ResponseKind.Reply),
            (outsider, ResponseKind.Ephemeral),
            (noAvatar, ResponseKind.Ephemeral),
            (fromOtherClan, ResponseKind.Ephemeral)));
        foreach (var command in new[] { self, byName })
        {
            var card = E2EContent.Parse(E2EActions.NewMessageAfter(host, command, GeneralId));
            var embed = Assert.Single(card.Embeds!);
            Assert.Equal(MonzeMessages.TitleAvatar, embed.Title);
            Assert.Equal(MemberNick, Assert.Single(embed.Fields!).Value);
            Assert.Equal(MemberAvatar, embed.Image?.Url);
            var link = Assert.IsType<Mezon.Net.Client.ButtonMessageComponent>(Assert.Single(Assert.Single(card.Components!).Components));
            Assert.Equal(Monze.Ui.MonzeButtonId.AvatarOpenLink, link.Id);
            Assert.Equal((int)Mezon.Net.Client.MessageButtonStyle.Link, link.Style);
            Assert.Equal(MemberAvatar, link.Url);
        }

        Assert.Contains(MonzeMessages.AvatarNotFound, E2EContent.Visible(E2EActions.NewMessageAfter(host, outsider, GeneralId)));
        Assert.Contains(MonzeMessages.AvatarUnavailable, E2EContent.Visible(E2EActions.NewMessageAfter(host, noAvatar, GeneralId)));
        Assert.Contains(MonzeMessages.AvatarNotFound, E2EContent.Visible(E2EActions.NewMessageAfter(host, fromOtherClan, OtherGeneralId)));
        var profiles = await host.RowsAsync("SELECT clan_id, user_id FROM clan_user_profile WHERE user_id IN (@member, @outsider) ORDER BY clan_id, user_id;",
            ("member", MemberId),
            ("outsider", OutsiderId));
        Assert.DoesNotContain(profiles, static row => (long)row[0]! == ClanId && (long)row[1]! == OutsiderId);
        Assert.DoesNotContain(profiles, static row => (long)row[0]! == OtherClanId && (long)row[1]! == MemberId);
        Assert.Contains(profiles, static row => (long)row[0]! == ClanId && (long)row[1]! == MemberId);
    }

    [DbFact]
    [Req("REQ-AVA-001")]
    [Covers("msg:AvatarReplyRequired")]
    public async Task Avatar_reply_message_resolves_the_replied_sender_from_references_without_blocked_apis()
    {
        await using var host = await E2EActions.StartAsync("avatar_reply");
        var mark = await E2EOracles.MarkAsync(host);

        var original = await E2EActions.IgnoredAsync(host, () => host.Inbound.SayAsync(ClanId, GeneralId, MemberId, "chào mọi người"));
        var replyOk = await E2EActions.CommandAsync(host, GeneralId, Member2Id, "*avatar reply message", replyTo: original.MessageId);
        var replyMissing = await E2EActions.CommandAsync(host, GeneralId, Member2Id, "*avatar reply message");

        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of(
            (original, ResponseKind.None),
            (replyOk, ResponseKind.Reply),
            (replyMissing, ResponseKind.Ephemeral)));
        var card = E2EContent.Parse(E2EActions.NewMessageAfter(host, replyOk, GeneralId));
        var embed = Assert.Single(card.Embeds!);
        Assert.Equal(MonzeMessages.TitleAvatar, embed.Title);
        Assert.Equal(MemberNick, Assert.Single(embed.Fields!).Value);
        Assert.Equal(MemberAvatar, embed.Image?.Url);
        Assert.Contains(MonzeMessages.AvatarReplyRequired, E2EContent.Visible(E2EActions.NewMessageAfter(host, replyMissing, GeneralId)));
    }

    /// <summary>
    /// A voice join names the participant but carries no avatar. Recording it
    /// used to store that missing avatar over the one Monze had, so joining a
    /// voice room wiped the member's avatar.
    /// </summary>
    [DbFact]
    [Req("REQ-AVA-001")]
    public async Task Joining_a_voice_room_keeps_the_stored_avatar()
    {
        await using var host = await E2EActions.StartAsync("avatar_voice");
        await E2EActions.IgnoredAsync(host, () => host.Inbound.SayAsync(ClanId, GeneralId, MemberId, "chào mọi người"));
        await E2EActions.WaitUntilAsync(
            host,
            async () => await StoredAvatarAsync(host, MemberId) == MemberAvatar,
            "the member's avatar to be stored");
        await host.Inbound.VoiceJoinAsync(ClanId, VoiceId, MemberId);
        await host.Inbound.VoiceJoinAsync(ClanId, VoiceId, Member2Id);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT count(*) FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user;", ("clan", ClanId), ("user", Member2Id)) == 1,
            "the later voice join to be recorded");

        Assert.Equal(MemberAvatar, await StoredAvatarAsync(host, MemberId));
        var mark = await E2EOracles.MarkAsync(host);
        var avatar = await E2EActions.CommandAsync(host, GeneralId, Member2Id, "*avatar member");
        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of((avatar, ResponseKind.Reply)));
        Assert.Equal(MemberAvatar, Assert.Single(E2EContent.Parse(E2EActions.NewMessageAfter(host, avatar, GeneralId)).Embeds!).Image?.Url);
    }

    private static Task<string?> StoredAvatarAsync(MonzeE2EHost host, long userId)
        => host.ScalarAsync<string>(
            "SELECT COALESCE(avatar_url, '') FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user;",
            ("clan", ClanId),
            ("user", userId));

    /// <summary>
    /// A reply's reference (sender id, names, avatar) is filled in by the
    /// replying client and copied by the server unchecked. Where Monze keeps
    /// the channel's history, the command takes the sender from it; elsewhere
    /// it shows only the stored profile of the claimed sender. It never shows
    /// the reference's names or avatar and writes no profile, so a member who
    /// left stays gone.
    /// </summary>
    [DbFact]
    [Req("REQ-AVA-001")]
    public async Task Avatar_reply_message_ignores_a_forged_reference_and_writes_no_profile()
    {
        const string ForgedNick = "Chủ clan";
        const string ForgedAvatar = "https://forged.example.test/owner.png";
        await using var host = await E2EActions.StartAsync("avatar_forged_reply");
        await host.ScalarAsync<int>(
            "INSERT INTO channel_policy(clan_id, channel_id, persist_messages) VALUES (@clan, @channel, TRUE) RETURNING 1;",
            ("clan", ClanId),
            ("channel", GeneralId));
        await host.Inbound.UserAddedAsync(ClanId, Member2Id);
        await host.Inbound.UserRemovedAsync(ClanId, Member2Id);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT count(*) FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user AND left_at IS NOT NULL;", ("clan", ClanId), ("user", Member2Id)) == 1,
            "member2 to be recorded as gone");
        var mark = await E2EOracles.MarkAsync(host);

        var kept = await E2EActions.IgnoredAsync(host, () => host.Inbound.SayAsync(ClanId, GeneralId, MemberId, "chào mọi người"));
        var forgedKept = await E2EActions.CommandAsync(host, GeneralId, AdminId, "*avatar reply message", replyTo: kept.MessageId, forgeReference: Forge);
        var notKept = await E2EActions.IgnoredAsync(host, () => host.Inbound.SayAsync(ClanId, LobbyId, MemberId, "chào sảnh"));
        var forgedNotKept = await E2EActions.CommandAsync(host, LobbyId, AdminId, "*avatar reply message", replyTo: notKept.MessageId, forgeReference: Forge);

        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of(
            (kept, ResponseKind.None),
            (forgedKept, ResponseKind.Reply),
            (notKept, ResponseKind.None),
            (forgedNotKept, ResponseKind.Ephemeral)));
        var embed = Assert.Single(E2EContent.Parse(E2EActions.NewMessageAfter(host, forgedKept, GeneralId)).Embeds!);
        Assert.Equal(MemberNick, Assert.Single(embed.Fields!).Value);
        Assert.Equal(MemberAvatar, embed.Image?.Url);
        var claimed = E2EActions.NewMessageAfter(host, forgedNotKept, LobbyId);
        Assert.DoesNotContain(ForgedNick, E2EContent.Visible(claimed));
        Assert.DoesNotContain(ForgedAvatar, claimed.ContentJson);
        Assert.Equal(0L, await host.ScalarAsync<long>(
            "SELECT count(*) FROM clan_user_profile WHERE clan_nick = @nick OR avatar_url = @avatar;",
            ("nick", ForgedNick),
            ("avatar", ForgedAvatar)));
        Assert.Equal(1L, await host.ScalarAsync<long>(
            "SELECT count(*) FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user AND left_at IS NOT NULL;",
            ("clan", ClanId),
            ("user", Member2Id)));

        static void Forge(Mezon.Net.Internal.Api.MessageRef reference)
        {
            reference.MessageSenderId = Member2Id;
            reference.MessageSenderClanNick = ForgedNick;
            reference.MessageSenderAvatar = ForgedAvatar;
        }
    }
}
