using Mezon.Net.Client;
using Mezon.Net.Sdk.Builders;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Domain;

namespace Monze.Ui;

public static partial class MonzeMessageBuilder
{
    public static MessageContent Card(CommandOutcome outcome)
        => Card(outcome, MonzeCommandOptions.Default);

    public static MessageContent Card(CommandOutcome outcome, MonzeCommandOptions options)
    {
        if (outcome.HelpTopic is not null)
        {
            return HelpPage(
                outcome.HelpTopic,
                options,
                outcome.HelpForAdmin,
                outcome.CanManageWelcome,
                outcome.HelpForOwner);
        }

        if (outcome.ShowWelcomeSettings)
        {
            return WelcomeSettings(outcome.WelcomeSettings);
        }

        if (outcome.ShowWelcomePreview && outcome.WelcomeDraft is not null)
        {
            return WelcomePreview(
                outcome.WelcomeDraft,
                options,
                outcome.WelcomeDraftToken,
                outcome.WelcomeMessageText);
        }

        if (outcome.ShowMeetingSchedules && outcome.MeetingSchedules is not null)
        {
            return MeetingSchedules(outcome.MeetingSchedules, options);
        }

        if (outcome.ShowRoleDashboard && outcome.RoleDashboard is not null)
        {
            return RoleDashboard(outcome.RoleDashboard, options);
        }

        if (outcome.ShowSetupDashboard && outcome.SetupDashboard is not null)
        {
            return SetupDashboard(outcome.SetupDashboard, options);
        }

        var fields = ToEmbedFields(outcome);

        if (outcome.ShowWelcomeHelp)
        {
            return Build(
                outcome.Title,
                MonzeEmbedColors.For(outcome.Tone),
                fields,
                WelcomeHelpButton());
        }

        if (outcome.ShowRoleActions)
        {
            return Build(
                outcome.Title,
                MonzeEmbedColors.For(outcome.Tone),
                fields,
                RoleQuickActions());
        }

        if (outcome.ShowSetupActions)
        {
            return Build(
                outcome.Title,
                MonzeEmbedColors.For(outcome.Tone),
                fields,
                SetupQuickActions());
        }

        if (outcome.QuickMeetingScheduleId is long scheduleId and > 0)
        {
            return Build(
                outcome.Title,
                MonzeEmbedColors.For(outcome.Tone),
                fields,
                MeetingScheduleQuickActions(scheduleId));
        }

        if (outcome.ShowHelpButtons)
        {
            return BuildWithRows(
                outcome.Title,
                MonzeEmbedColors.For(outcome.Tone),
                fields,
                HelpNavigationRows(outcome.HelpForOwner));
        }

        if (outcome.ShowQuickHelp)
        {
            return Build(
                outcome.Title,
                MonzeEmbedColors.For(outcome.Tone),
                fields,
                QuickHelpActions());
        }

        return Build(outcome.Title, MonzeEmbedColors.For(outcome.Tone), fields, components: null);
    }

    public static IReadOnlyList<MessageContent> CardParts(CommandOutcome outcome, MonzeCommandOptions options)
    {
        var card = Card(outcome, options);
        if (MessageFrameBudget.WireBytes(card) <= MessageFrameBudget.ContentBytes
            || outcome.Fields is not { Count: > 0 })
        {
            return [card];
        }

        var fields = ToEmbedFields(outcome);
        var longest = 0;
        for (var i = 1; i < fields.Count; i++)
        {
            if (MessageFrameBudget.TextBytes(fields[i].Value) > MessageFrameBudget.TextBytes(fields[longest].Value))
            {
                longest = i;
            }
        }

        var color = MonzeEmbedColors.For(outcome.Tone);
        var frame = new List<MessageEmbedField>(fields);
        frame[longest] = new MessageEmbedField(fields[longest].Name, string.Empty, inline: fields[longest].Inline);
        var budget = MessageFrameBudget.ContentBytes
            - MessageFrameBudget.WireBytes(Build(outcome.Title + " (99/99)", color, frame, components: null));
        if (budget < 512)
        {
            return [card];
        }

        var chunks = MessageFrameBudget.Split(fields[longest].Value, budget);
        var parts = new List<MessageContent>(chunks.Count);
        for (var part = 0; part < chunks.Count; part++)
        {
            var partFields = new List<MessageEmbedField>();
            if (part == 0)
            {
                partFields.AddRange(fields.Take(longest));
            }

            partFields.Add(new MessageEmbedField(fields[longest].Name, chunks[part], inline: fields[longest].Inline));
            if (part == chunks.Count - 1)
            {
                partFields.AddRange(fields.Skip(longest + 1));
            }

            parts.Add(Build($"{outcome.Title} ({part + 1}/{chunks.Count})", color, partFields, components: null));
        }

        return parts;
    }

    private static MessageContent LargestFitting(int count, Func<int, MessageContent> build)
    {
        var content = build(count);
        while (count > 1 && MessageFrameBudget.WireBytes(content) > MessageFrameBudget.ContentBytes)
        {
            content = build(--count);
        }

        return content;
    }

    public static MessageContent Card(string title, string body, MonzeTone tone)
        => Build(
            title,
            MonzeEmbedColors.For(tone),
            [new MessageEmbedField(string.Empty, body)],
            components: null);

    public static MessageContent AiLoading(string? task = null)
        => BuildWithRows(
            MonzeApp.AiTitleFor(task),
            MonzeEmbedColors.For(MonzeTone.Info),
            [new MessageEmbedField(string.Empty, "Đang xử lý yêu cầu…")],
            [new ButtonBuilder()
                .AddAnimation(
                    "monze_ai_loading",
                    pool: ["⏳", "⌛", "⏳"],
                    repeat: 0,
                    duration: 900)
                .BuildComponents()]);

    public static MessageContent Avatar(MonzeAvatarTarget target)
    {
        var embed = new MessageEmbedBuilder()
            .SetTitle("Avatar")
            .SetColor(MonzeEmbedColors.For(MonzeTone.Info))
            .AddField("Người dùng", target.Label)
            .SetFooter("Monze · Avatar");

        var contentBuilder = new MessageContentBuilder();
        if (!string.IsNullOrWhiteSpace(target.AvatarUrl))
        {
            embed.SetImage(target.AvatarUrl);
        }

        contentBuilder.AddEmbed(embed.Build());
        if (IsHttpsUrl(target.AvatarUrl))
        {
            contentBuilder.AddActionRow(new ButtonBuilder()
                .AddButton(
                    MonzeButtonId.AvatarOpenLink,
                    "Mở ảnh gốc",
                    style: (int)MessageButtonStyle.Link,
                    url: target.AvatarUrl)
                .BuildComponents());
        }

        return contentBuilder.Build();
    }

    private static IReadOnlyList<MessageComponent> QuickHelpActions()
        => new ButtonBuilder()
            .AddButton(MonzeButtonId.HelpHome, "Mở hướng dẫn", style: (int)MessageButtonStyle.Primary)
            .AddButton(MonzeButtonId.HelpClose, "Đóng", style: (int)MessageButtonStyle.Danger)
            .BuildComponents();

    private static bool IsHttpsUrl(string? url)
        => !string.IsNullOrWhiteSpace(url)
            && Uri.TryCreate(url, UriKind.Absolute, out var parsed)
            && parsed.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);

    private static string ResolveFooter(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return "Monze";
        }

        if (title.StartsWith("AI", StringComparison.OrdinalIgnoreCase))
        {
            return "Monze · AI";
        }

        if (title.Equals(MonzeMessages.TitleMonze, StringComparison.OrdinalIgnoreCase))
        {
            return "Monze";
        }

        return $"Monze · {title.Trim()}";
    }

    private static IReadOnlyList<MessageEmbedField> ToEmbedFields(CommandOutcome outcome)
    {
        if (outcome.Fields is not { Count: > 0 })
        {
            return [new MessageEmbedField(string.Empty, outcome.Text)];
        }

        var count = Math.Min(outcome.Fields.Count, 25);
        var fields = new List<MessageEmbedField>(count);
        for (var i = 0; i < count; i++)
        {
            var field = outcome.Fields[i];
            fields.Add(new MessageEmbedField(field.Name, field.Value, inline: field.Inline));
        }

        return fields;
    }
    private static MessageContent Build(
        string title,
        string color,
        IReadOnlyList<MessageEmbedField> fields,
        IReadOnlyList<MessageComponent>? components)
    {
        var embedBuilder = new MessageEmbedBuilder()
            .SetColor(color)
            .SetTitle(title)
            .SetFooter(ResolveFooter(title));
        AddBody(embedBuilder, fields);

        var contentBuilder = new MessageContentBuilder().AddEmbed(embedBuilder.Build());
        if (components is not null)
        {
            contentBuilder.AddActionRow(components);
        }

        return contentBuilder.Build();
    }

    private static MessageContent BuildWithRows(
        string title,
        string color,
        IReadOnlyList<MessageEmbedField> fields,
        IReadOnlyList<IReadOnlyList<MessageComponent>> rows)
    {
        var embedBuilder = new MessageEmbedBuilder()
            .SetColor(color)
            .SetTitle(title)
            .SetFooter(ResolveFooter(title));
        AddBody(embedBuilder, fields);

        var contentBuilder = new MessageContentBuilder().AddEmbed(embedBuilder.Build());
        for (var i = 0; i < rows.Count; i++)
        {
            contentBuilder.AddActionRow(rows[i]);
        }

        return contentBuilder.Build();
    }

    private static void AddBody(MessageEmbedBuilder embedBuilder, IReadOnlyList<MessageEmbedField> fields)
    {
        var start = 0;
        if (fields.Count > 0
            && string.IsNullOrEmpty(fields[0].Name)
            && !string.IsNullOrEmpty(fields[0].Value)
            && fields[0].Input is null
            && fields[0].Buttons is not { Count: > 0 })
        {
            embedBuilder.SetDescription(fields[0].Value);
            start = 1;
        }

        for (var i = start; i < fields.Count; i++)
        {
            embedBuilder.AddFieldValue(fields[i]);
        }
    }
}
