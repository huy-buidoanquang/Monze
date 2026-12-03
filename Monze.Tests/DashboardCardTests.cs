using System.Text.RegularExpressions;
using Mezon.Net.Client;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Domain;
using Monze.Ui;
using Xunit;

namespace Monze.Tests;

public sealed class DashboardCardTests
{
    private static readonly MonzeCommandOptions Options = new("*", MonzeCommandNames.Monze);

    [Fact]
    public void Role_rules_are_numbered_like_a_list_and_removed_with_grey_buttons()
    {
        var content = MonzeMessageBuilder.RoleDashboard(
            new RoleDashboardSummary(true, [new RoleDashboardRule(11, RoleRuleKind.OnJoin, "Developer", null), new RoleDashboardRule(12, RoleRuleKind.Tenure, "Veteran", "30")]),
            Options);
        var buttons = Buttons(content);
        var remove = buttons.Where(static button => button.Id.StartsWith(MonzeButtonId.RoleRemovePrefix, StringComparison.Ordinal)).ToArray();

        Assert.Equal(["1. Developer", "2. Veteran"], content.Embeds![0].Fields!.Skip(1).Select(static field => field.Name));
        Assert.Equal(["Xóa 1", "Xóa 2"], remove.Select(static button => button.Label));
        Assert.All(remove, static button => Assert.Equal((int)MessageButtonStyle.Secondary, button.Style));
        Assert.Equal(MonzeButtonId.RoleToggle, Assert.Single(buttons, static button => button.Style == (int)MessageButtonStyle.Danger).Id);
    }

    [Fact]
    public void Role_dashboard_says_vai_tro_and_quy_tac()
    {
        var texts = new[]
            {
                MonzeMessageBuilder.RoleDashboard(new RoleDashboardSummary(false, []), Options),
                MonzeMessageBuilder.RoleDashboard(new RoleDashboardSummary(true, []), Options),
                MonzeMessageBuilder.Card(new CommandOutcome { Title = MonzeMessages.TitleRole, Text = "ok", Tone = MonzeTone.Ok, ShowRoleActions = true }, Options)
            }
            .SelectMany(static content => (content.Embeds![0].Fields ?? []).SelectMany(static field => new[] { field.Name, field.Value })
                .Append(content.Embeds![0].Description ?? string.Empty)
                .Concat(Buttons(content).Select(static button => button.Label)));

        Assert.All(texts, static text => Assert.False(
            Regex.IsMatch(Regex.Replace(text, @"\*[a-z]+(?: (?:[a-z|]+|<[^>]+>))*", string.Empty), @"\b(role|rule)\b", RegexOptions.IgnoreCase),
            text));
    }

    [Fact]
    public void Delegated_admins_are_numbered_like_a_list_and_removed_with_grey_buttons()
    {
        var content = MonzeMessageBuilder.SetupDashboard(
            new SetupDashboardSummary([new SetupDelegateEntry(21, "An"), new SetupDelegateEntry(22, " ")]),
            Options);
        var buttons = Buttons(content);
        var remove = buttons.Where(static button => button.Id.StartsWith(MonzeButtonId.SetupRemovePrefix, StringComparison.Ordinal)).ToArray();

        Assert.Equal(["1. An", "2. Admin 2"], content.Embeds![0].Fields!.Skip(1).Select(static field => field.Name));
        Assert.Equal(["Gỡ 1", "Gỡ 2"], remove.Select(static button => button.Label));
        Assert.DoesNotContain(buttons, static button => button.Style == (int)MessageButtonStyle.Danger);
        Assert.Contains(buttons, static button => button.Id == MonzeButtonId.WelcomeSettings && button.Label == "Cấu hình lời chào");
    }

    [Fact]
    public void Closing_a_dashboard_or_its_quick_actions_is_not_shown_as_dangerous()
    {
        var cards = new[]
        {
            MonzeMessageBuilder.RoleDashboard(new RoleDashboardSummary(false, []), Options),
            MonzeMessageBuilder.SetupDashboard(new SetupDashboardSummary([]), Options),
            MonzeMessageBuilder.Card(new CommandOutcome { Title = MonzeMessages.TitleRole, Text = "ok", Tone = MonzeTone.Ok, ShowRoleActions = true }, Options),
            MonzeMessageBuilder.Card(new CommandOutcome { Title = MonzeMessages.TitleClanSetup, Text = "ok", Tone = MonzeTone.Ok, ShowSetupActions = true }, Options)
        };

        Assert.All(cards, static card => Assert.Equal(
            (int)MessageButtonStyle.Secondary,
            Buttons(card).Single(static button => button.Id == MonzeButtonId.HelpClose).Style));
    }

    private static IReadOnlyList<ButtonMessageComponent> Buttons(MessageContent content)
        => content.Components!.SelectMany(static row => row.Components).OfType<ButtonMessageComponent>().ToArray();
}
