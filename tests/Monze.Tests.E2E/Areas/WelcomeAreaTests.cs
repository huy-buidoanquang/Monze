using System.Text.Json;
using Monze.Application.Commands;
using Monze.Simulator;
using Monze.Testing;
using Monze.Tests.E2E.Harness;
using Monze.Ui;
using Xunit;
using static Monze.Tests.E2E.Harness.AreaWorld;

namespace Monze.Tests.E2E.Areas;

/// <summary>
/// Welcome: commands switch it on and off and store the text; the embed form
/// is edited through buttons and extra_data, previewed, saved once per draft
/// token and only on the configuration version it was opened on; a human
/// joining gets exactly one welcome in the welcome channel with resolved
/// mentions, a bot gets none, and a duplicated join push still gives one.
/// </summary>
public sealed class WelcomeAreaTests
{
    private const string Template = "Chào {user}! Đọc {channel:general} và nhận {role:Developer}.";

    [DbFact]
    [Req("REQ-WEL-001")]
    [Covers("cmd:welcome", "msg:WelcomeEnabled", "msg:WelcomeDisabled", "msg:WelcomeMessageSaved", "msg:WelcomeAdminOnly", "msg:WelcomePreview")]
    public async Task Welcome_commands_switch_it_and_store_the_text_for_admins_only()
    {
        await using var host = await E2EActions.StartAsync("welcome_cmd");
        var mark = await E2EOracles.MarkAsync(host);
        var on = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome on");
        var text = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome message " + Template);
        var preview = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*monze welcome preview");
        var off = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome off");
        var onCard = E2EActions.NewMessageAfter(host, on, GeneralId);
        var quickPreview = await E2EActions.ClickAsync(host, GeneralId, onCard.MessageId, OwnerId, MonzeButtonId.WelcomeQuickPreview);
        var quickClose = await E2EActions.ClickAsync(host, GeneralId, onCard.MessageId, OwnerId, MonzeButtonId.HelpClose);
        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of(
            (on, ResponseKind.Ephemeral),
            (text, ResponseKind.Ephemeral),
            (preview, ResponseKind.Ephemeral),
            (off, ResponseKind.Ephemeral),
            (quickPreview, ResponseKind.Update),
            (quickClose, ResponseKind.Delete)));
        Assert.Contains(MonzeMessages.WelcomeEnabled, Answer(host, on));
        Assert.Contains(MonzeMessages.WelcomeMessageSaved, Answer(host, text));
        Assert.Contains("#general", Answer(host, preview));
        Assert.Contains("@Developer", Answer(host, preview));
        Assert.Contains(MonzeMessages.WelcomeDisabled, Answer(host, off));
        Assert.Contains(MonzeButtonId.WelcomeSettings, E2EContent.Buttons(onCard));
        Assert.Contains(MonzeButtonId.WelcomeQuickPreview, E2EContent.Buttons(onCard));
        var quickPreviewUpdate = E2EActions.LastUpdateAfter(host, quickPreview, onCard.MessageId);
        Assert.Contains("#general", E2EContent.Visible(quickPreviewUpdate));
        Assert.Contains("@Developer", E2EContent.Visible(quickPreviewUpdate));
        Assert.True(host.World.FindMessage(onCard.MessageId)!.Deleted);
        var stored = Assert.Single(await host.RowsAsync(
            "SELECT welcome_enabled, welcome_text, version FROM clan_settings WHERE clan_id = @clan;",
            ("clan", ClanId)));
        Assert.Equal(false, stored[0]);
        Assert.Equal(Template, stored[1]);
        Assert.Equal(4L, stored[2]);

        var refused = await E2EOracles.MarkAsync(host, snapshot: true);
        var memberOn = await E2EActions.CommandAsync(host, GeneralId, MemberId, "*welcome on");
        var memberSetup = await E2EActions.CommandAsync(host, GeneralId, MemberId, "*welcome setup");
        await E2EOracles.AssertAsync(host, refused, new ScenarioExpectation
        {
            Inputs = ScenarioExpectation.Of((memberOn, ResponseKind.Ephemeral), (memberSetup, ResponseKind.Ephemeral)).Inputs,
            Unauthorized = true
        });
        Assert.Contains(MonzeMessages.WelcomeAdminOnly, Answer(host, memberOn));
        Assert.Contains(MonzeMessages.WelcomeAdminOnly, Answer(host, memberSetup));
    }

    [DbFact]
    [Req("REQ-WEL-001")]
    public async Task A_long_welcome_is_sent_under_the_frame_limit()
    {
        await using var host = await E2EActions.StartAsync("welcome_long");
        var longText = "Chào {user}! " + string.Concat(Enumerable.Repeat("Chúc bạn có những ngày làm việc vui vẻ cùng cả nhóm. ", 60));
        var mark = await E2EOracles.MarkAsync(host);
        var on = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome on");
        var text = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome message " + longText);
        await E2EOracles.AssertAsync(host, mark, ScenarioExpectation.Of((on, ResponseKind.Ephemeral), (text, ResponseKind.Ephemeral)));
        Assert.Contains(MonzeMessages.WelcomeMessageSaved, Answer(host, text));

        var join = await E2EOracles.MarkAsync(host);
        await host.Inbound.UserAddedAsync(ClanId, JoinerId);
        var welcome = await host.Recorder.WaitForAsync(static action => action.Kind == SimActionKind.SendMessage, E2EOracles.Timeout, join.Sequence);
        var bytes = System.Text.Encoding.UTF8.GetByteCount(welcome.ContentJson ?? string.Empty);
        Assert.True(bytes <= MessageFrameBudget.ContentBytes, $"the welcome has {bytes} bytes");
        Assert.Contains("Chúc bạn có những ngày làm việc vui vẻ", E2EContent.Visible(welcome));
        await E2EOracles.AssertAsync(host, join, new ScenarioExpectation { OtherOutputs = 1 });
    }

    [DbFact]
    [Req("REQ-WEL-002")]
    [Covers("btn:monze_welcome_images", "btn:monze_welcome_preview", "btn:monze_welcome_save", "btn:monze_welcome_cancel", "msg:WelcomeEmbedSaved", "msg:WelcomeDraftInvalid", "msg:WelcomeConfigurationChanged", "msg:WelcomeSetupCancelled", "msg:TitleWelcomeSetup")]
    public async Task Welcome_form_previews_and_saves_once_on_the_version_it_was_opened_on()
    {
        await using var host = await E2EActions.StartAsync("welcome_form");
        var mark = await E2EOracles.MarkAsync(host);
        var inputs = new List<InputExpectation>();

        var setup = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome setup");
        inputs.Add(new(setup, ResponseKind.Ephemeral));
        var form = E2EActions.NewMessageAfter(host, setup, GeneralId);
        Assert.Equal(MonzeMessages.TitleWelcomeSetup, E2EContent.Parse(form).Embeds![0].Title);
        Assert.Contains(MonzeButtonId.WelcomeSave, E2EContent.Buttons(form));
        var card = form.MessageId;

        var images = await E2EActions.ClickAsync(host, GeneralId, card, OwnerId, MonzeButtonId.WelcomeImages, Form(("monze_welcome_thumbnail", "https://cdn.example.test/thumb.png")));
        inputs.Add(new(images, ResponseKind.Update));
        Assert.Contains("Ảnh nhỏ", E2EContent.Visible(E2EActions.LastUpdateAfter(host, images, card)));

        var preview = await E2EActions.ClickAsync(host, GeneralId, card, OwnerId, MonzeButtonId.WelcomePreview, Form(
            ("monze_welcome_status", "on"),
            ("monze_welcome_title", "Chào thành viên mới"),
            ("monze_welcome_description", "Xin chào {user}"),
            ("monze_welcome_color", "#22aa55")));
        inputs.Add(new(preview, ResponseKind.Update));
        var previewCard = E2EActions.LastUpdateAfter(host, preview, card);
        Assert.Equal("Chào thành viên mới", E2EContent.Parse(previewCard).Embeds![0].Title);
        var submit = Assert.Single(E2EContent.Buttons(previewCard), static id => id.StartsWith(MonzeButtonId.WelcomeSavePrefix, StringComparison.Ordinal));

        var save = await E2EActions.ClickAsync(host, GeneralId, card, OwnerId, submit);
        inputs.Add(new(save, ResponseKind.Update));
        Assert.Contains(MonzeMessages.WelcomeEmbedSaved, E2EContent.Visible(E2EActions.LastUpdateAfter(host, save, card)));
        var saved = await WelcomeAsync(host);
        Assert.Equal(true, saved[0]);
        Assert.Equal(2L, saved[1]);
        using (var embed = JsonDocument.Parse((string)saved[2]!))
        {
            Assert.Equal("Chào thành viên mới", embed.RootElement.GetProperty("Title").GetString());
            Assert.Equal("Xin chào {user}", embed.RootElement.GetProperty("Description").GetString());
            Assert.Equal("#22AA55", embed.RootElement.GetProperty("Color").GetString());
            Assert.Equal("https://cdn.example.test/thumb.png", embed.RootElement.GetProperty("ThumbnailUrl").GetString());
        }

        var reuse = await E2EActions.ClickAsync(host, GeneralId, card, OwnerId, submit);
        inputs.Add(new(reuse, ResponseKind.Update));
        Assert.Contains(MonzeMessages.WelcomeDraftInvalid, E2EContent.Visible(E2EActions.LastUpdateAfter(host, reuse, card)));

        var reopen = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome setup");
        inputs.Add(new(reopen, ResponseKind.Ephemeral));
        var second = E2EActions.NewMessageAfter(host, reopen, GeneralId).MessageId;
        var off = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome off");
        inputs.Add(new(off, ResponseKind.Ephemeral));
        var stale = await E2EActions.ClickAsync(host, GeneralId, second, OwnerId, MonzeButtonId.WelcomeSave, Form(("monze_welcome_title", "Stale title")));
        inputs.Add(new(stale, ResponseKind.Update));
        Assert.Contains(MonzeMessages.WelcomeConfigurationChanged, E2EContent.Visible(E2EActions.LastUpdateAfter(host, stale, second)));
        var cancel = await E2EActions.ClickAsync(host, GeneralId, second, OwnerId, MonzeButtonId.WelcomeCancel);
        inputs.Add(new(cancel, ResponseKind.Update));
        Assert.Contains(MonzeMessages.WelcomeSetupCancelled, E2EContent.Visible(E2EActions.LastUpdateAfter(host, cancel, second)));

        await E2EOracles.AssertAsync(host, mark, new ScenarioExpectation { Inputs = inputs });
        var final = await WelcomeAsync(host);
        Assert.Equal(false, final[0]);
        Assert.Equal(3L, final[1]);
        Assert.DoesNotContain("Stale title", (string)final[2]!, StringComparison.Ordinal);
    }

    [DbFact]
    [Req("REQ-WEL-001", "REQ-WEL-002", "REQ-WEL-003")]
    public async Task Welcome_setup_edits_plain_message_and_message_remove_delivers_embed_only()
    {
        await using var host = await E2EActions.StartAsync("welcome_custom_modes");
        var setupMark = await E2EOracles.MarkAsync(host);
        var setup = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome setup");
        var form = E2EActions.NewMessageAfter(host, setup, GeneralId);
        var savePlain = await E2EActions.ClickAsync(host, GeneralId, form.MessageId, OwnerId, MonzeButtonId.WelcomeSave, Form(
            ("monze_welcome_status", "on"),
            ("monze_welcome_message", Template)));
        await E2EOracles.AssertAsync(host, setupMark, ScenarioExpectation.Of(
            (setup, ResponseKind.Ephemeral),
            (savePlain, ResponseKind.Update)));

        var plainJoin = await E2EOracles.MarkAsync(host);
        await host.Inbound.UserAddedAsync(ClanId, JoinerId);
        await E2EActions.WaitForLogsAsync(host, static entry => entry.Message.StartsWith("Welcome message sent", StringComparison.Ordinal), 1);
        var plainSent = Assert.Single(host.Recorder.Since(plainJoin.Sequence), static action => action.Kind == SimActionKind.SendMessage);
        var plainContent = E2EContent.Parse(plainSent);
        Assert.Equal("Chào @New Joiner! Đọc #general và nhận @Developer.", plainContent.Text);
        Assert.True(plainContent.Embeds is null || plainContent.Embeds.Count == 0);
        Assert.Contains(plainSent.Mentions, static mention => mention.UserId == JoinerId);
        Assert.Contains(plainSent.Mentions, static mention => mention.RoleId == DeveloperRoleId);
        Assert.Contains(plainContent.Hashtags!, static tag => tag.ChannelId == GeneralId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await E2EOracles.AssertAsync(host, plainJoin, new ScenarioExpectation { OtherOutputs = 1 });

        var embedMark = await E2EOracles.MarkAsync(host);
        var setup2 = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome setup");
        var form2 = E2EActions.NewMessageAfter(host, setup2, GeneralId);
        var saveEmbed = await E2EActions.ClickAsync(host, GeneralId, form2.MessageId, OwnerId, MonzeButtonId.WelcomeSave, Form(
            ("monze_welcome_status", "on"),
            ("monze_welcome_title", "HERE WE GO")));
        var removeMsg = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome message remove");
        await E2EOracles.AssertAsync(host, embedMark, ScenarioExpectation.Of(
            (setup2, ResponseKind.Ephemeral),
            (saveEmbed, ResponseKind.Update),
            (removeMsg, ResponseKind.Ephemeral)));

        await host.Inbound.UserRemovedAsync(ClanId, JoinerId);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT count(*) FROM welcome_delivery WHERE clan_id = @clan AND user_id = @user;", ("clan", ClanId), ("user", JoinerId)) == 0,
            "claim release before embed-only rejoin");

        var embedJoin = await E2EOracles.MarkAsync(host);
        await host.Inbound.UserAddedAsync(ClanId, JoinerId);
        await E2EActions.WaitForLogsAsync(host, static entry => entry.Message.StartsWith("Welcome message sent", StringComparison.Ordinal), 2);
        var embedSent = Assert.Single(host.Recorder.Since(embedJoin.Sequence), static action => action.Kind == SimActionKind.SendMessage);
        var embedContent = E2EContent.Parse(embedSent);
        Assert.Null(embedContent.Text);
        Assert.Equal("HERE WE GO", Assert.Single(embedContent.Embeds!).Title);
        await E2EOracles.AssertAsync(host, embedJoin, new ScenarioExpectation { OtherOutputs = 1 });
    }

    [DbFact]
    [Req("REQ-WEL-003")]
    [Covers("msg:DefaultWelcomeText")]
    public async Task A_human_join_gets_one_welcome_a_bot_none_and_a_duplicated_join_one()
    {
        const long LateJoinerId = 1_840_000_000_000_000_299L;
        await using var host = await E2EActions.StartAsync("welcome_join");
        host.World.User(LateJoinerId, "late-joiner", "Late Joiner");
        var setupMark = await E2EOracles.MarkAsync(host);
        var text = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome message " + Template);
        var on = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome on");
        await E2EOracles.AssertAsync(host, setupMark, ScenarioExpectation.Of((text, ResponseKind.Ephemeral), (on, ResponseKind.Ephemeral)));

        var mark = await E2EOracles.MarkAsync(host);
        await host.Inbound.UserAddedAsync(ClanId, JoinerId);
        await E2EActions.WaitForLogsAsync(host, static entry => entry.Message.StartsWith("Welcome message sent", StringComparison.Ordinal), 1);
        await host.Inbound.UserAddedAsync(ClanId, OtherBotId, isBot: true);
        await E2EActions.WaitForLogsAsync(host, static entry => entry.Message.StartsWith("Welcome event ignored. IsBot=True", StringComparison.Ordinal), 1);
        host.Simulator.Faults.DuplicatePush(SimPushKind.AddClanUserEvent);
        var duplicated = await host.Inbound.UserAddedAsync(ClanId, LateJoinerId);
        Assert.Equal(SimFaultKind.DuplicatePush, duplicated.Fault);
        await E2EActions.WaitForLogsAsync(host, static entry => entry.Message.StartsWith("Welcome message sent", StringComparison.Ordinal), 2);
        await E2EActions.WaitForLogsAsync(host, static entry => entry.Message.StartsWith("Welcome event ignored because delivery was already claimed", StringComparison.Ordinal), 1);

        await E2EOracles.AssertAsync(host, mark, new ScenarioExpectation { OtherOutputs = 2 });
        var welcomes = host.Recorder.Since(mark.Sequence).Where(static action => action.Kind == SimActionKind.SendMessage).ToList();
        Assert.Equal(2, welcomes.Count);
        Assert.All(welcomes, static welcome => Assert.Equal(LobbyId, welcome.ChannelId));
        var first = welcomes[0];
        var content = E2EContent.Parse(first);
        Assert.Equal("Chào @New Joiner! Đọc #general và nhận @Developer.", content.Text);
        Assert.Contains(first.Mentions, static mention => mention.UserId == JoinerId);
        Assert.Contains(first.Mentions, static mention => mention.RoleId == DeveloperRoleId);
        Assert.Contains(content.Hashtags!, static hashtag => hashtag.ChannelId == GeneralId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Contains(welcomes[1].Mentions, static mention => mention.UserId == LateJoinerId);
        Assert.Equal(
            new[] { JoinerId, LateJoinerId },
            (await host.RowsAsync("SELECT user_id FROM welcome_delivery WHERE clan_id = @clan ORDER BY user_id;", ("clan", ClanId)))
                .Select(static row => (long)row[0]!));

        var rejoinMark = await E2EOracles.MarkAsync(host);
        await host.Inbound.UserRemovedAsync(ClanId, JoinerId);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT count(*) FROM welcome_delivery WHERE clan_id = @clan AND user_id = @user;", ("clan", ClanId), ("user", JoinerId)) == 0,
            "welcome delivery claim to be released on leave");
        await host.Inbound.UserAddedAsync(ClanId, JoinerId);
        await E2EActions.WaitForLogsAsync(host, static entry => entry.Message.StartsWith("Welcome message sent", StringComparison.Ordinal), 3);
        await E2EOracles.AssertAsync(host, rejoinMark, new ScenarioExpectation { OtherOutputs = 1 });
    }

    /// <summary>extra_data as the web client sends it for embed inputs and the status radio.</summary>
    private static string Form(params (string Id, string Value)[] values)
        => JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["data"] = values.ToDictionary(static value => value.Id, static value => (object)new Dictionary<string, string> { ["value"] = value.Value })
        });

    private static string Answer(MonzeE2EHost host, SimPush command)
        => E2EContent.Visible(E2EActions.NewMessageAfter(host, command, GeneralId));

    private static async Task<object?[]> WelcomeAsync(MonzeE2EHost host)
        => Assert.Single(await host.RowsAsync(
            "SELECT welcome_enabled, version, welcome_embed::text FROM clan_settings WHERE clan_id = @clan;",
            ("clan", ClanId)));

    /// <summary>
    /// With no embed saved, the preview put the greeting in the embed
    /// description, while a welcome without an embed shows only a title.
    /// Saving that preview made every newcomer read the greeting twice.
    /// </summary>
    [DbFact]
    [Req("REQ-WEL-002")]
    public async Task Saving_the_preview_of_a_welcome_without_an_embed_shows_the_greeting_once()
    {
        const string Greeting = "Rất vui được gặp bạn";
        await using var host = await E2EActions.StartAsync("welcome_preview_once");
        await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*welcome on");
        await E2EActions.CommandAsync(host, GeneralId, OwnerId, $"*welcome message Chào {{user}}! {Greeting}.");
        var preview = await E2EActions.CommandAsync(host, GeneralId, OwnerId, "*monze welcome preview");
        var previewCard = E2EActions.NewMessageAfter(host, preview, GeneralId);
        var submit = Assert.Single(E2EContent.Buttons(previewCard), static id => id.StartsWith(MonzeButtonId.WelcomeSavePrefix, StringComparison.Ordinal));
        var save = await E2EActions.ClickAsync(host, GeneralId, previewCard.MessageId, OwnerId, submit);
        Assert.Contains(MonzeMessages.WelcomeEmbedSaved, E2EContent.Visible(E2EActions.LastUpdateAfter(host, save, previewCard.MessageId)));

        var join = await E2EOracles.MarkAsync(host);
        await host.Inbound.UserAddedAsync(ClanId, JoinerId);
        var welcome = await host.Recorder.WaitForAsync(static action => action.Kind == SimActionKind.SendMessage && action.ChannelId == LobbyId, E2EOracles.Timeout, join.Sequence);
        var visible = E2EContent.Visible(welcome);
        Assert.Equal(1, (visible.Length - visible.Replace(Greeting, string.Empty, StringComparison.Ordinal).Length) / Greeting.Length);
    }

    /// <summary>
    /// A leave used to be written straight from the SDK callback while joins
    /// waited in the welcome lane, so a leave right after a join that was
    /// still queued found no row, and the join then recorded the member as
    /// present. Leaves now go through the same lane, after the joins before them.
    /// </summary>
    [DbFact]
    [Req("REQ-WEL-003")]
    public async Task A_leave_right_after_a_queued_join_leaves_the_member_gone()
    {
        await using var host = await E2EActions.StartAsync("welcome_join_leave_order");
        var newcomers = Enumerable.Range(1, 40).Select(static i => 1_840_000_000_000_100_000L + i).ToArray();
        foreach (var newcomer in newcomers)
        {
            await host.Inbound.UserAddedAsync(ClanId, newcomer);
        }

        await host.Inbound.UserAddedAsync(ClanId, JoinerId);
        await host.Inbound.UserRemovedAsync(ClanId, JoinerId);
        await E2EActions.WaitUntilAsync(
            host,
            async () => await host.ScalarAsync<long>("SELECT count(*) FROM clan_user_profile WHERE clan_id = @clan AND user_id = ANY(@users);", ("clan", ClanId), ("users", newcomers)) == newcomers.Length,
            "the queued joins to be recorded");
        await E2EActions.WaitUntilAsync(
            host,
            async () => await RosterAsync(host, JoinerId) == "gone",
            "the joiner to be recorded as gone after the queued joins");
    }

    /// <summary>
    /// A message refreshes its sender's profile and, when it was written after
    /// the member was recorded as gone, brings them back (they rejoined while
    /// Monze missed the join). A message written before the leave but handled
    /// after it brought them back as well.
    /// </summary>
    [DbFact]
    [Req("REQ-WEL-003")]
    public async Task A_message_older_than_the_leave_does_not_bring_the_member_back()
    {
        await using var host = await E2EActions.StartAsync("welcome_late_message");
        await host.Inbound.UserAddedAsync(ClanId, JoinerId);
        await E2EActions.WaitUntilAsync(host, async () => await RosterAsync(host, JoinerId) == "present", "the joiner to be recorded");
        var beforeLeave = host.World.Time.GetUtcNow().AddSeconds(-5);
        await host.Inbound.UserRemovedAsync(ClanId, JoinerId);
        await E2EActions.WaitUntilAsync(host, async () => await RosterAsync(host, JoinerId) == "gone", "the joiner to be recorded as gone");

        host.World.AddMember(ClanId, JoinerId, clanNick: "joiner-before");
        await host.Inbound.SayAsync(ClanId, GeneralId, JoinerId, "tin nhắn viết trước khi rời", createdAt: beforeLeave);
        await E2EActions.WaitUntilAsync(host, async () => await NickAsync(host, JoinerId) == "joiner-before", "the late message to refresh the profile");
        Assert.Equal("gone", await RosterAsync(host, JoinerId));

        host.World.RemoveMember(ClanId, JoinerId);
        host.World.AddMember(ClanId, JoinerId, clanNick: "joiner-back");
        await host.Inbound.SayAsync(ClanId, GeneralId, JoinerId, "tôi quay lại rồi", createdAt: host.World.Time.GetUtcNow().AddSeconds(2));
        await E2EActions.WaitUntilAsync(host, async () => await NickAsync(host, JoinerId) == "joiner-back", "the new message to refresh the profile");
        Assert.Equal("present", await RosterAsync(host, JoinerId));
    }

    private static Task<string?> RosterAsync(MonzeE2EHost host, long userId)
        => host.ScalarAsync<string>(
            "SELECT CASE WHEN left_at IS NULL THEN 'present' ELSE 'gone' END FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user;",
            ("clan", ClanId),
            ("user", userId));

    private static Task<string?> NickAsync(MonzeE2EHost host, long userId)
        => host.ScalarAsync<string>(
            "SELECT clan_nick FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user;",
            ("clan", ClanId),
            ("user", userId));
}
