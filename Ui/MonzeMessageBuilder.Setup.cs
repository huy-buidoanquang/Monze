using Mezon.Net.Client;
using Mezon.Net.Sdk.Builders;
using Monze.Application;
using Monze.Application.Commands;

namespace Monze.Ui;

public static partial class MonzeMessageBuilder
{
    public static MessageContent SetupDashboard(
        SetupDashboardSummary dashboard,
        MonzeCommandOptions options)
        => LargestFitting(Math.Min(20, dashboard.Delegates.Count), count => SetupDashboard(dashboard, options, count));

    private static MessageContent SetupDashboard(
        SetupDashboardSummary dashboard,
        MonzeCommandOptions options,
        int count)
    {
        var fields = new List<MessageEmbedField>(count + 2)
        {
            new(
                "Quyền quản trị",
                count == 0
                    ? $"Chưa có admin được ủy quyền. Dùng {options.DirectCommand(MonzeCommandNames.Setup, MonzeCommandActions.Admin, MonzeCommandActions.Add, "@user")} để thêm."
                    : $"Đang có {dashboard.Delegates.Count} admin được ủy quyền.")
        };

        for (var i = 0; i < count; i++)
        {
            var entry = dashboard.Delegates[i];
            var label = string.IsNullOrWhiteSpace(entry.Label) ? $"Admin {i + 1}" : TrimLabel(entry.Label);
            fields.Add(new MessageEmbedField(
                $"{i + 1}. {label}",
                "Admin được ủy quyền",
                inline: true));
        }

        var rows = new List<IReadOnlyList<MessageComponent>>(1 + ((count + 4) / 5))
        {
            new ButtonBuilder()
                .AddButton(MonzeButtonId.SetupRefresh, "Làm mới", style: (int)MessageButtonStyle.Secondary)
                .AddButton(MonzeButtonId.WelcomeSettings, "Cấu hình lời chào", style: (int)MessageButtonStyle.Primary)
                .AddButton(MonzeButtonId.SetupHelp, "Hướng dẫn", style: (int)MessageButtonStyle.Secondary)
                .AddButton(MonzeButtonId.HelpClose, "Đóng", style: (int)MessageButtonStyle.Secondary)
                .BuildComponents()
        };

        for (var offset = 0; offset < count; offset += 5)
        {
            var row = new ButtonBuilder();
            var end = Math.Min(offset + 5, count);
            for (var i = offset; i < end; i++)
            {
                row.AddButton(
                    MonzeButtonId.SetupRemoveFor(dashboard.Delegates[i].UserId),
                    $"Gỡ {i + 1}",
                    style: (int)MessageButtonStyle.Secondary);
            }

            rows.Add(row.BuildComponents());
        }

        return BuildWithRows(
            MonzeMessages.TitleClanSetup,
            MonzeEmbedColors.For(MonzeTone.Info),
            fields,
            rows);
    }

    private static IReadOnlyList<MessageComponent> SetupQuickActions()
        => new ButtonBuilder()
            .AddButton(MonzeButtonId.SetupRefresh, "Danh sách admin", style: (int)MessageButtonStyle.Primary)
            .AddButton(MonzeButtonId.SetupHelp, "Hướng dẫn", style: (int)MessageButtonStyle.Secondary)
            .AddButton(MonzeButtonId.HelpClose, "Đóng", style: (int)MessageButtonStyle.Secondary)
            .BuildComponents();
}
