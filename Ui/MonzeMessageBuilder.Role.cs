using Mezon.Net.Client;
using Mezon.Net.Sdk.Builders;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Domain;

namespace Monze.Ui;

public static partial class MonzeMessageBuilder
{
    public static MessageContent RoleDashboard(
        RoleDashboardSummary dashboard,
        MonzeCommandOptions options)
        => LargestFitting(Math.Min(20, dashboard.Rules.Count), ruleCount => RoleDashboard(dashboard, options, ruleCount));

    private static MessageContent RoleDashboard(
        RoleDashboardSummary dashboard,
        MonzeCommandOptions options,
        int ruleCount)
    {
        var fields = new List<MessageEmbedField>(ruleCount + 2)
        {
            new(
                "Trạng thái",
                dashboard.Enabled
                    ? "Đang bật tự động cấp vai trò."
                    : "Đang tắt tự động cấp vai trò.")
        };

        if (ruleCount == 0)
        {
            fields.Add(new MessageEmbedField(
                "Quy tắc",
                $"Chưa có quy tắc nào. Dùng {options.DirectCommand(MonzeCommandNames.Role, "join", "<tên_role>")} hoặc {options.DirectCommand(MonzeCommandNames.Role, "tenure", "<tên_role>")} để thêm."));
        }
        else
        {
            for (var i = 0; i < ruleCount; i++)
            {
                var rule = dashboard.Rules[i];
                var label = TrimLabel(rule.RoleLabel);
                var detail = rule.Kind == RoleRuleKind.Tenure
                    ? $"Thâm niên ({(string.IsNullOrWhiteSpace(rule.ConditionValue) ? "30" : rule.ConditionValue)} ngày)"
                    : "Khi tham gia clan";
                fields.Add(new MessageEmbedField(
                    $"{i + 1}. {label}",
                    detail,
                    inline: true));
            }
        }

        var rows = new List<IReadOnlyList<MessageComponent>>(1 + ((ruleCount + 4) / 5))
        {
            new ButtonBuilder()
                .AddButton(
                    MonzeButtonId.RoleToggle,
                    dashboard.Enabled ? "Tắt tự động" : "Bật tự động",
                    style: (int)(dashboard.Enabled ? MessageButtonStyle.Danger : MessageButtonStyle.Success))
                .AddButton(MonzeButtonId.RoleRefresh, "Làm mới", style: (int)MessageButtonStyle.Secondary)
                .AddButton(MonzeButtonId.RoleHelp, "Hướng dẫn", style: (int)MessageButtonStyle.Secondary)
                .AddButton(MonzeButtonId.HelpClose, "Đóng", style: (int)MessageButtonStyle.Secondary)
                .BuildComponents()
        };

        for (var offset = 0; offset < ruleCount; offset += 5)
        {
            var row = new ButtonBuilder();
            var end = Math.Min(offset + 5, ruleCount);
            for (var i = offset; i < end; i++)
            {
                var rule = dashboard.Rules[i];
                row.AddButton(
                    MonzeButtonId.RoleRemoveFor(rule.Kind, rule.RoleId),
                    $"Xóa {i + 1}",
                    style: (int)MessageButtonStyle.Secondary);
            }

            rows.Add(row.BuildComponents());
        }

        return BuildWithRows(
            MonzeMessages.TitleRole,
            MonzeEmbedColors.For(dashboard.Enabled ? MonzeTone.Ok : MonzeTone.Warn),
            fields,
            rows);
    }

    private static IReadOnlyList<MessageComponent> RoleQuickActions()
        => new ButtonBuilder()
            .AddButton(MonzeButtonId.RoleRefresh, "Quản lý vai trò", style: (int)MessageButtonStyle.Primary)
            .AddButton(MonzeButtonId.RoleHelp, "Hướng dẫn", style: (int)MessageButtonStyle.Secondary)
            .AddButton(MonzeButtonId.HelpClose, "Đóng", style: (int)MessageButtonStyle.Secondary)
            .BuildComponents();
}
