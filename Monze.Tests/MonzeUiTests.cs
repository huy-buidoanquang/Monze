using System.Text.Json;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Ui;
using Xunit;

namespace Monze.Tests;

public sealed class MonzeUiTests
{
    [Fact]
    public void Status_colors_are_stable_and_info_colors_are_from_palette()
    {
        Assert.Equal(MonzeEmbedColors.Success, ReadColor(MonzeMessageBuilder.Card(
            new CommandOutcome { Title = "x", Text = "ok", Tone = MonzeTone.Ok }).RawJson));
        Assert.Equal(MonzeEmbedColors.Warning, ReadColor(MonzeMessageBuilder.Card(
            new CommandOutcome { Title = "x", Text = "warn", Tone = MonzeTone.Warn }).RawJson));
        Assert.Equal(MonzeEmbedColors.Error, ReadColor(MonzeMessageBuilder.Card(
            new CommandOutcome { Title = "x", Text = "error", Tone = MonzeTone.Error }).RawJson));

        var colors = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < 40; i++)
        {
            colors.Add(ReadColor(MonzeMessageBuilder.Card(
                new CommandOutcome { Title = "x", Text = "info", Tone = MonzeTone.Info }).RawJson));
        }

        Assert.All(colors, color => Assert.True(MonzeEmbedColors.IsInformational(color)));
        Assert.True(colors.Count > 1);
    }

    [Fact]
    public void Help_uses_compact_title_and_hides_admin_commands_for_members()
    {
        var options = new MonzeCommandOptions("*", MonzeCommandNames.Monze);
        var member = Parse(MonzeMessageBuilder.HelpPage("commands", options, isAdmin: false).RawJson);
        var memberEmbed = member.GetProperty("embed")[0];

        Assert.Equal("Hướng dẫn", memberEmbed.GetProperty("title").GetString());
        Assert.DoesNotContain("Kết quả", member.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("*monze welcome on", member.GetRawText(), StringComparison.Ordinal);
        Assert.Contains("*role", member.GetRawText(), StringComparison.Ordinal);
        Assert.Contains("*ai", member.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("*event", member.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("*points", member.GetRawText(), StringComparison.Ordinal);

        var adminWithoutOwnership = Parse(MonzeMessageBuilder.HelpPage(
            "commands",
            options,
            isAdmin: true,
            canManageWelcome: false).RawJson);
        Assert.DoesNotContain("*monze welcome on", adminWithoutOwnership.GetRawText(), StringComparison.Ordinal);

        var admin = Parse(MonzeMessageBuilder.HelpPage("commands", options, isAdmin: true, canManageWelcome: true).RawJson);
        Assert.Contains("*welcome", admin.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public void Help_uses_one_embed_field_per_command_suggestion()
    {
        var options = new MonzeCommandOptions("*", MonzeCommandNames.Monze);
        var root = Parse(MonzeMessageBuilder.HelpPage("commands", options, isAdmin: true, canManageWelcome: true).RawJson);
        var fields = root.GetProperty("embed")[0].GetProperty("fields");

        Assert.InRange(fields.GetArrayLength(), 1, 25);
        foreach (var field in fields.EnumerateArray())
        {
            Assert.DoesNotContain('\n', field.GetProperty("value").GetString() ?? string.Empty);
        }

        var meeting = Parse(MonzeMessageBuilder.HelpPage("meeting", options).RawJson);
        foreach (var field in meeting.GetProperty("embed")[0].GetProperty("fields").EnumerateArray())
        {
            Assert.DoesNotContain('\n', field.GetProperty("value").GetString() ?? string.Empty);
        }

        Assert.All(root.GetProperty("embed")[0].GetProperty("fields").EnumerateArray(), field =>
        {
            var name = field.GetProperty("name").GetString() ?? string.Empty;
            Assert.DoesNotContain(" · ", name, StringComparison.Ordinal);
            Assert.StartsWith("*", name, StringComparison.Ordinal);
        });

        Assert.Equal("*welcome on|off", Parse(MonzeMessageBuilder.HelpPage(
            "welcome",
            options,
            isAdmin: true,
            canManageWelcome: true).RawJson)
            .GetProperty("embed")[0]
            .GetProperty("fields")[0]
            .GetProperty("name")
            .GetString());

        Assert.Equal("*meeting", meeting.GetProperty("embed")[0].GetProperty("fields")[0].GetProperty("name").GetString());
    }

    [Fact]
    public void Help_navigation_keeps_module_buttons_and_close_on_every_page()
    {
        var options = new MonzeCommandOptions("*", MonzeCommandNames.Monze);
        var root = MonzeMessageBuilder.HelpPage(
            "commands",
            options,
            isAdmin: true,
            canManageWelcome: true,
            isOwner: true).RawJson;
        var meeting = MonzeMessageBuilder.HelpPage(
            "meeting",
            options,
            isAdmin: true,
            canManageWelcome: true,
            isOwner: true).RawJson;
        var ai = MonzeMessageBuilder.HelpPage(
            "ai",
            options,
            isAdmin: false,
            canManageWelcome: false,
            isOwner: false).RawJson;

        foreach (var buttonId in new[]
        {
            MonzeButtonId.HelpMeeting,
            MonzeButtonId.HelpSummary,
            MonzeButtonId.HelpWelcome,
            MonzeButtonId.HelpRole,
            MonzeButtonId.HelpAi,
            MonzeButtonId.HelpClose
        })
        {
            Assert.Contains(buttonId, root, StringComparison.Ordinal);
            Assert.Contains(buttonId, meeting, StringComparison.Ordinal);
            Assert.Contains(buttonId, ai, StringComparison.Ordinal);
        }

        Assert.Contains(MonzeButtonId.HelpSetup, root, StringComparison.Ordinal);
        Assert.Contains(MonzeButtonId.HelpSetup, meeting, StringComparison.Ordinal);
        Assert.DoesNotContain(MonzeButtonId.HelpSetup, ai, StringComparison.Ordinal);
        Assert.DoesNotContain("Chung", root, StringComparison.Ordinal);
        Assert.DoesNotContain("Chung", meeting, StringComparison.Ordinal);
        Assert.DoesNotContain("Chung", ai, StringComparison.Ordinal);
    }

    [Fact]
    public void Root_help_lists_setup_only_for_the_clan_owner()
    {
        var options = new MonzeCommandOptions("*", MonzeCommandNames.Monze);

        var owner = MonzeMessageBuilder.HelpPage(
            "commands",
            options,
            isAdmin: true,
            canManageWelcome: true,
            isOwner: true).RawJson;
        var admin = MonzeMessageBuilder.HelpPage(
            "commands",
            options,
            isAdmin: true,
            canManageWelcome: true,
            isOwner: false).RawJson;

        Assert.Contains("*setup", owner, StringComparison.Ordinal);
        Assert.DoesNotContain("*setup", admin, StringComparison.Ordinal);
    }

    [Fact]
    public void Structured_outcome_fields_render_as_separate_embed_fields()
    {
        var content = MonzeMessageBuilder.Card(new CommandOutcome
        {
            Title = "AI",
            Text = string.Empty,
            Fields =
            [
                new CommandField("Tóm tắt", "Nội dung đã tóm tắt."),
                new CommandField("Lưu ý", "Có thể thiếu một phần lịch sử.")
            ]
        });

        var fields = Parse(content.RawJson).GetProperty("embed")[0].GetProperty("fields");

        Assert.Equal(2, fields.GetArrayLength());
        Assert.Equal("Tóm tắt", fields[0].GetProperty("name").GetString());
        Assert.Equal("Nội dung đã tóm tắt.", fields[0].GetProperty("value").GetString());
        Assert.Equal("Lưu ý", fields[1].GetProperty("name").GetString());
        Assert.Equal("Có thể thiếu một phần lịch sử.", fields[1].GetProperty("value").GetString());
        Assert.DoesNotContain("Kết quả", content.RawJson, StringComparison.Ordinal);
    }

    [Fact]
    public void Welcome_help_explains_owner_and_admin_access()
    {
        var options = new MonzeCommandOptions("*", MonzeCommandNames.Monze);

        var memberHelp = MonzeHelpCatalog.ForModule(
            MonzeCommandNames.Welcome,
            options,
            isAdmin: false,
            canManageWelcome: false);
        Assert.Contains(MonzeMessages.WelcomeAdminOnly, string.Join(" ", memberHelp.Select(static entry => entry.Value)), StringComparison.Ordinal);

        var adminHelp = MonzeHelpCatalog.ForModule(
            MonzeCommandNames.Welcome,
            options,
            isAdmin: true,
            canManageWelcome: true);
        var adminText = string.Join("\n", adminHelp.Select(static entry => entry.Name + " " + entry.Value));
        Assert.Contains("*welcome setup", adminText, StringComparison.Ordinal);
        Assert.Contains("*welcome setup remove", adminText, StringComparison.Ordinal);
    }

    [Fact]
    public void Welcome_settings_use_radio_inputs_and_embed_fields()
    {
        var content = MonzeMessageBuilder.WelcomeSettings(new WelcomeSettings(
            true,
            "Xin chào",
            4,
            new WelcomeEmbedSettings(Description: "Nội dung")));

        var raw = content.RawJson;
        Assert.Contains("\"type\":5", raw, StringComparison.Ordinal);
        Assert.Contains(MonzeButtonId.WelcomeStatus, raw, StringComparison.Ordinal);
        Assert.Contains(MonzeButtonId.WelcomePreview, raw, StringComparison.Ordinal);
        Assert.Contains(MonzeButtonId.WelcomeSave, raw, StringComparison.Ordinal);
        Assert.Contains(MonzeButtonId.WelcomeCancel, raw, StringComparison.Ordinal);
        Assert.DoesNotContain("Kết quả", raw, StringComparison.Ordinal);
    }

    [Fact]
    public void Non_interactive_payloads_keep_loading_avatar_and_agent_messages_public()
    {
        var loading = MonzeMessageBuilder.AiLoading();
        var avatar = MonzeMessageBuilder.Avatar(new MonzeAvatarTarget(
            7,
            "Người dùng",
            "https://cdn.example/avatar.png"));
        var waiting = MonzeMessageBuilder.AgentWaiting();
        var summarizing = MonzeMessageBuilder.AgentSummarizing();
        var summary = MonzeMessageBuilder.MeetingSummary("Nội dung cuộc họp.");

        Assert.Contains("\"type\":6", loading.RawJson, StringComparison.Ordinal);
        Assert.DoesNotContain("\"type\":1", loading.RawJson, StringComparison.Ordinal);
        Assert.False(MonzeBot.HasInteractiveComponents(loading));
        Assert.False(MonzeBot.HasInteractiveComponents(avatar));
        Assert.NotNull(avatar.Components);
        var link = Assert.IsType<Mezon.Net.Client.ButtonMessageComponent>(Assert.Single(Assert.Single(avatar.Components!).Components));
        Assert.Equal(MonzeButtonId.AvatarOpenLink, link.Id);
        Assert.Equal((int)Mezon.Net.Client.MessageButtonStyle.Link, link.Style);
        Assert.Equal("https://cdn.example/avatar.png", link.Url);
        Assert.Null(waiting.Components);
        Assert.Null(summarizing.Components);
        Assert.Null(summary.Components);
    }

    [Fact]
    public void Avatar_omits_link_button_for_non_https_urls()
    {
        var avatar = MonzeMessageBuilder.Avatar(new MonzeAvatarTarget(
            7,
            "Người dùng",
            "http://insecure.example/avatar.png"));

        Assert.Null(avatar.Components);
        Assert.False(MonzeBot.HasInteractiveComponents(avatar));
        Assert.Equal($"Monze · {MonzeMessages.TitleAvatar}", Parse(avatar.RawJson).GetProperty("embed")[0].GetProperty("footer").GetProperty("text").GetString());
    }

    [Fact]
    public void Role_dashboard_renders_status_rules_controls_and_caps_at_20_rules_within_the_frame_budget()
    {
        var options = new MonzeCommandOptions("*", MonzeCommandNames.Monze);
        var empty = MonzeMessageBuilder.RoleDashboard(new RoleDashboardSummary(false, []), options);
        var emptyEmbed = Parse(empty.RawJson).GetProperty("embed")[0];
        Assert.Equal(MonzeMessages.TitleRole, emptyEmbed.GetProperty("title").GetString());
        Assert.Equal(MonzeEmbedColors.Warning, emptyEmbed.GetProperty("color").GetString());
        Assert.Equal($"Monze · {MonzeMessages.TitleRole}", emptyEmbed.GetProperty("footer").GetProperty("text").GetString());
        Assert.True(MonzeBot.HasInteractiveComponents(empty));
        Assert.Contains(MonzeButtonId.RoleToggle, empty.RawJson, StringComparison.Ordinal);
        var emptyToggle = Assert.IsType<Mezon.Net.Client.ButtonMessageComponent>(empty.Components![0].Components[0]);
        Assert.Equal("Bật tự động", emptyToggle.Label);

        var rules = Enumerable.Range(1, 25)
            .Select(static i => new RoleDashboardRule(
                1_000_000_000_000_000_000L + i,
                i % 2 == 0 ? Monze.Domain.RoleRuleKind.Tenure : Monze.Domain.RoleRuleKind.OnJoin,
                $"Role {i}",
                i % 2 == 0 ? "30" : null))
            .ToArray();
        var full = MonzeMessageBuilder.RoleDashboard(new RoleDashboardSummary(true, rules), options);
        var fullEmbed = Parse(full.RawJson).GetProperty("embed")[0];
        Assert.Equal(MonzeEmbedColors.Success, fullEmbed.GetProperty("color").GetString());
        var shownRules = fullEmbed.GetProperty("fields").GetArrayLength() - 1;
        Assert.InRange(shownRules, 10, 20);
        Assert.True(MessageFrameBudget.WireBytes(full) <= MessageFrameBudget.ContentBytes);
        Assert.All(full.Components!, row => Assert.InRange(row.Components.Count, 1, 5));
        Assert.Equal(shownRules, full.Components!.SelectMany(static r => r.Components).Count(static c => c.Id.StartsWith(MonzeButtonId.RoleRemovePrefix, StringComparison.Ordinal)));
        var fullToggle = Assert.IsType<Mezon.Net.Client.ButtonMessageComponent>(full.Components![0].Components[0]);
        Assert.Equal("Tắt tự động", fullToggle.Label);

        var joinId = MonzeButtonId.RoleRemoveFor(Monze.Domain.RoleRuleKind.OnJoin, 42);
        var tenureId = MonzeButtonId.RoleRemoveFor(Monze.Domain.RoleRuleKind.Tenure, 99);
        Assert.True(MonzeButtonId.TryReadRoleRemove(joinId, out var parsedKind1, out var parsedRole1));
        Assert.Equal((Monze.Domain.RoleRuleKind.OnJoin, 42L), (parsedKind1, parsedRole1));
        Assert.True(MonzeButtonId.TryReadRoleRemove(tenureId, out var parsedKind2, out var parsedRole2));
        Assert.Equal((Monze.Domain.RoleRuleKind.Tenure, 99L), (parsedKind2, parsedRole2));
        Assert.False(MonzeButtonId.TryReadRoleRemove(MonzeButtonId.RoleRemovePrefix + "bad:42", out _, out _));
        Assert.False(MonzeButtonId.TryReadRoleRemove(MonzeButtonId.RoleRemovePrefix + "join:0", out _, out _));
    }

    [Fact]
    public void Setup_dashboard_renders_delegates_without_raw_ids_and_caps_at_20_within_the_frame_budget()
    {
        var options = new MonzeCommandOptions("*", MonzeCommandNames.Monze);
        var delegates = Enumerable.Range(1, 24)
            .Select(static i => new SetupDelegateEntry(2_000_000_000_000_000_000L + i, $"Admin Nick {i}"))
            .ToArray();
        var content = MonzeMessageBuilder.SetupDashboard(new SetupDashboardSummary(delegates), options);
        var embed = Parse(content.RawJson).GetProperty("embed")[0];

        Assert.Equal(MonzeMessages.TitleClanSetup, embed.GetProperty("title").GetString());
        Assert.Equal("Monze · Cấu hình clan", embed.GetProperty("footer").GetProperty("text").GetString());
        var shownDelegates = embed.GetProperty("fields").GetArrayLength() - 1;
        Assert.InRange(shownDelegates, 10, 20);
        Assert.True(MessageFrameBudget.WireBytes(content) <= MessageFrameBudget.ContentBytes);
        Assert.True(MonzeBot.HasInteractiveComponents(content));
        Assert.All(content.Components!, row => Assert.InRange(row.Components.Count, 1, 5));
        Assert.Equal(shownDelegates, content.Components!.SelectMany(static r => r.Components).Count(static c => c.Id.StartsWith(MonzeButtonId.SetupRemovePrefix, StringComparison.Ordinal)));

        var removeId = MonzeButtonId.SetupRemoveFor(777);
        Assert.True(MonzeButtonId.TryReadSetupRemove(removeId, out var parsedUserId));
        Assert.Equal(777L, parsedUserId);
        Assert.False(MonzeButtonId.TryReadSetupRemove(MonzeButtonId.SetupRemovePrefix + "0", out _));
        Assert.False(MonzeButtonId.TryReadSetupRemove(MonzeButtonId.SetupRemovePrefix + "abc", out _));
    }

    [Fact]
    public void Quick_action_cards_attach_interactive_buttons_for_modules()
    {
        var options = new MonzeCommandOptions("*", MonzeCommandNames.Monze);
        var cards = new[]
        {
            MonzeMessageBuilder.Card(new CommandOutcome { Title = MonzeMessages.TitleRole, Text = "ok", Tone = MonzeTone.Ok, ShowRoleActions = true }, options),
            MonzeMessageBuilder.Card(new CommandOutcome { Title = MonzeMessages.TitleClanSetup, Text = "ok", Tone = MonzeTone.Ok, ShowSetupActions = true }, options),
            MonzeMessageBuilder.Card(new CommandOutcome { Title = MonzeMessages.TitleWelcome, Text = "ok", Tone = MonzeTone.Ok, ShowWelcomeHelp = true }, options),
            MonzeMessageBuilder.Card(new CommandOutcome { Title = MonzeMessages.TitleMeeting, Text = "ok", Tone = MonzeTone.Ok, QuickMeetingScheduleId = 15 }, options),
            MonzeMessageBuilder.Card(new CommandOutcome { Title = MonzeMessages.TitleMonze, Text = "unknown", Tone = MonzeTone.Warn, ShowQuickHelp = true }, options)
        };

        foreach (var card in cards)
        {
            Assert.True(MonzeBot.HasInteractiveComponents(card));
            Assert.All(card.Components!, row => Assert.InRange(row.Components.Count, 1, 5));
            var embed = Parse(card.RawJson).GetProperty("embed")[0];
            Assert.Equal(embed.GetProperty("title").GetString() != MonzeMessages.TitleMonze, embed.TryGetProperty("footer", out _));
        }
    }

    [Fact]
    public void Ai_loading_cards_reflect_the_requested_task_and_stay_public()
    {
        foreach (var (task, expectedTitle) in new[]
        {
            ("summary", "AI · Tóm tắt"),
            ("translate", "AI · Dịch thuật"),
            ("composer", "AI · Biên soạn"),
            ("simplify", "AI · Đơn giản hóa"),
            (null, "AI")
        })
        {
            var loading = MonzeMessageBuilder.AiLoading(task);
            var embed = Parse(loading.RawJson).GetProperty("embed")[0];
            Assert.Equal(expectedTitle, embed.GetProperty("title").GetString());
            Assert.Equal("Monze · AI", embed.GetProperty("footer").GetProperty("text").GetString());
            Assert.False(MonzeBot.HasInteractiveComponents(loading));
        }
    }

    [Fact]
    public void Interactive_help_and_setup_payloads_keep_controls()
    {
        var options = new MonzeCommandOptions("*", MonzeCommandNames.Monze);
        var help = MonzeMessageBuilder.HelpPage("commands", options, isOwner: true);
        var setup = MonzeMessageBuilder.WelcomeSettings(null);

        Assert.NotNull(help.Components);
        Assert.NotNull(setup.Components);
        Assert.Contains("\"type\":1", help.RawJson, StringComparison.Ordinal);
        Assert.Contains("\"type\":5", setup.RawJson, StringComparison.Ordinal);
    }

    [Fact]
    public void Welcome_preview_carries_the_server_draft_token_on_save_button()
    {
        const string token = "ABC123";
        var content = MonzeMessageBuilder.WelcomePreview(
            new WelcomeEmbedSettings(Title: "Mẫu"),
            new MonzeCommandOptions("*", MonzeCommandNames.Monze),
            token,
            "Chào {user}");

        var raw = content.RawJson;
        var payload = Parse(raw);
        Assert.Equal("Chào {user}", payload.GetProperty("t").GetString());
        Assert.Equal("Mẫu", payload.GetProperty("embed")[0].GetProperty("title").GetString());
        Assert.Contains(MonzeButtonId.WelcomeSaveFor(token), raw, StringComparison.Ordinal);
        Assert.True(MonzeButtonId.TryReadWelcomeSaveToken(
            MonzeButtonId.WelcomeSaveFor(token),
            out var parsed));
        Assert.Equal(token, parsed);
    }

    [Fact]
    public void Welcome_setup_explains_that_submit_saves_the_draft()
    {
        var raw = MonzeMessages.WelcomeSetupText();

        Assert.Contains("Preview để xem trước, Submit để lưu.", raw, StringComparison.Ordinal);
        Assert.DoesNotContain("apply", raw, StringComparison.OrdinalIgnoreCase);
    }

    private static string ReadColor(string raw)
        => Parse(raw).GetProperty("embed")[0].GetProperty("color").GetString()!;

    private static JsonElement Parse(string raw)
        => JsonDocument.Parse(raw).RootElement.Clone();

}
