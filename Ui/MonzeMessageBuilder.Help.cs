using Mezon.Net.Client;
using Mezon.Net.Sdk.Builders;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Domain;

namespace Monze.Ui;

public static partial class MonzeMessageBuilder
{
    public static MessageContent HelpPage(
        string page,
        MonzeCommandOptions options,
        bool isAdmin = true,
        bool canManageWelcome = false,
        bool isOwner = false)
        => page.ToLowerInvariant() switch
        {
            "" or "commands" or "monze" => BuildCommandsHelp(options, isAdmin, canManageWelcome, isOwner),
            "meeting" => BuildMeetingHelp(options, isOwner),
            _ => BuildModuleHelp(page, options, isAdmin, canManageWelcome, isOwner)
        };

    private static MessageContent BuildCommandsHelp(
        MonzeCommandOptions options,
        bool isAdmin,
        bool canManageWelcome,
        bool isOwner)
    {
        var entries = MonzeHelpCatalog.Commands(options, isAdmin, canManageWelcome, isOwner);
        var fields = new List<MessageEmbedField>(entries.Count);
        for (var i = 0; i < entries.Count; i++)
        {
            fields.Add(new MessageEmbedField(entries[i].Name, entries[i].Value));
        }

        return BuildWithRows(
            MonzeMessages.TitleHelp,
            MonzeEmbedColors.For(MonzeTone.Info),
            fields,
            HelpNavigationRows(isOwner));
    }

    private static MessageContent BuildMeetingHelp(MonzeCommandOptions options, bool isOwner)
        => BuildHelpEntries(
            MonzeCommandNames.Meeting,
            MonzeHelpCatalog.ForModule(MonzeCommandNames.Meeting, options, false, false, isOwner),
            HelpNavigationRows(isOwner, MonzeCommandNames.Meeting));

    private static MessageContent BuildModuleHelp(
        string page,
        MonzeCommandOptions options,
        bool isAdmin,
        bool canManageWelcome,
        bool isOwner)
        => BuildHelpEntries(
            MonzeCommandNames.Normalize(page),
            MonzeHelpCatalog.ForModule(
                page,
                options,
                isAdmin,
                page.Equals(MonzeCommandNames.Welcome, StringComparison.OrdinalIgnoreCase)
                    ? canManageWelcome
                    : isAdmin,
                isOwner),
            HelpNavigationRows(isOwner, MonzeCommandNames.Normalize(page)));

    private static MessageContent BuildHelpEntries(
        string topic,
        IReadOnlyList<MonzeHelpEntry> entries,
        IReadOnlyList<IReadOnlyList<MessageComponent>> rows)
    {
        var fields = new List<MessageEmbedField>(entries.Count);
        for (var i = 0; i < entries.Count; i++)
        {
            fields.Add(new MessageEmbedField(entries[i].Name, entries[i].Value));
        }

        return BuildWithRows(
            TopicLabel(topic) is { } label ? $"{MonzeMessages.TitleHelp} · {label}" : MonzeMessages.TitleHelp,
            MonzeEmbedColors.For(MonzeTone.Info),
            fields,
            rows);
    }

    private static IReadOnlyList<IReadOnlyList<MessageComponent>> HelpNavigationRows(bool isOwner, string? current = null)
    {
        var rows = new List<IReadOnlyList<MessageComponent>>
        {
            new ButtonBuilder()
                .AddButton(MonzeButtonId.HelpMeeting, TopicLabel(MonzeCommandNames.Meeting)!, style: NavigationStyle(MonzeCommandNames.Meeting, current))
                .AddButton(MonzeButtonId.HelpSummary, TopicLabel(MonzeCommandNames.Summary)!, style: NavigationStyle(MonzeCommandNames.Summary, current))
                .AddButton(MonzeButtonId.HelpWelcome, TopicLabel(MonzeCommandNames.Welcome)!, style: NavigationStyle(MonzeCommandNames.Welcome, current))
                .AddButton(MonzeButtonId.HelpRole, TopicLabel(MonzeCommandNames.Role)!, style: NavigationStyle(MonzeCommandNames.Role, current))
                .AddButton(MonzeButtonId.HelpAi, TopicLabel(MonzeCommandNames.Ai)!, style: NavigationStyle(MonzeCommandNames.Ai, current))
                .BuildComponents()
        };

        var secondary = new ButtonBuilder();

        if (isOwner)
        {
            secondary.AddButton(MonzeButtonId.HelpSetup, TopicLabel(MonzeCommandNames.Setup)!, style: NavigationStyle(MonzeCommandNames.Setup, current));
        }

        secondary.AddButton(MonzeButtonId.HelpClose, "Đóng", style: (int)MessageButtonStyle.Secondary);
        rows.Add(secondary.BuildComponents());
        return rows;
    }

    private static int NavigationStyle(string topic, string? current)
        => (int)(topic == current ? MessageButtonStyle.Primary : MessageButtonStyle.Secondary);

    private static string? TopicLabel(string topic)
        => topic switch
        {
            MonzeCommandNames.Meeting => "Cuộc họp",
            MonzeCommandNames.Summary => "Tóm tắt",
            MonzeCommandNames.Welcome => "Lời chào",
            MonzeCommandNames.Role => "Vai trò",
            MonzeCommandNames.Ai => "AI",
            MonzeCommandNames.Setup => "Cấu hình",
            MonzeCommandNames.Avatar => "Ảnh đại diện",
            _ => null
        };
}
