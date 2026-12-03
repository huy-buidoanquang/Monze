using System.Text.RegularExpressions;
using Mezon.Net.Client;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Ui;
using Xunit;

namespace Monze.Tests;

public sealed class HelpPageTests
{
    private static readonly MonzeCommandOptions Options = new("*", MonzeCommandNames.Monze);

    [Theory]
    [InlineData("commands", "Hướng dẫn")]
    [InlineData("meeting", "Hướng dẫn · Cuộc họp")]
    [InlineData("summary", "Hướng dẫn · Tóm tắt")]
    [InlineData("welcome", "Hướng dẫn · Lời chào")]
    [InlineData("role", "Hướng dẫn · Vai trò")]
    [InlineData("ai", "Hướng dẫn · AI")]
    [InlineData("setup", "Hướng dẫn · Cấu hình")]
    [InlineData("avatar", "Hướng dẫn · Ảnh đại diện")]
    public void Each_help_page_names_its_topic_and_is_signed_as_help(string page, string title)
    {
        var embed = Assert.Single(MonzeMessageBuilder.HelpPage(page, Options, isAdmin: true, canManageWelcome: true, isOwner: true).Embeds!);

        Assert.Equal(title, embed.Title);
        Assert.Equal("Monze · Hướng dẫn", embed.Footer?.Text);
    }

    [Fact]
    public void Navigation_buttons_are_vietnamese_and_only_the_open_page_stands_out()
    {
        var buttons = Buttons(MonzeMessageBuilder.HelpPage("role", Options, isAdmin: true, canManageWelcome: true, isOwner: true));

        Assert.Equal(["Cuộc họp", "Tóm tắt", "Lời chào", "Vai trò", "AI", "Cấu hình", "Đóng"], buttons.Select(static button => button.Label));
        Assert.Equal((int)MessageButtonStyle.Primary, buttons.Single(static button => button.Id == MonzeButtonId.HelpRole).Style);
        Assert.All(
            buttons.Where(static button => button.Id != MonzeButtonId.HelpRole),
            static button => Assert.Equal((int)MessageButtonStyle.Secondary, button.Style));
    }

    [Fact]
    public void The_command_list_highlights_no_page()
        => Assert.All(
            Buttons(MonzeMessageBuilder.HelpPage("commands", Options, isOwner: true)),
            static button => Assert.Equal((int)MessageButtonStyle.Secondary, button.Style));

    [Fact]
    public void Closing_a_quick_help_card_is_not_shown_as_dangerous()
    {
        var card = MonzeMessageBuilder.Card(new CommandOutcome { Text = "x", Tone = MonzeTone.Warn, ShowQuickHelp = true }, Options);

        Assert.Equal((int)MessageButtonStyle.Secondary, Buttons(card).Single(static button => button.Id == MonzeButtonId.HelpClose).Style);
    }

    [Fact]
    public void Help_texts_explain_commands_in_vietnamese()
    {
        var pages = new[] { MonzeCommandNames.Meeting, MonzeCommandNames.Summary, MonzeCommandNames.Welcome, MonzeCommandNames.Role, MonzeCommandNames.Ai, MonzeCommandNames.Setup, MonzeCommandNames.Avatar };
        var entries = MonzeHelpCatalog.Commands(Options, isAdmin: true, canManageWelcome: true, isOwner: true)
            .Concat(MonzeHelpCatalog.Commands(Options, isAdmin: false, canManageWelcome: false))
            .Concat(pages.SelectMany(static page => MonzeHelpCatalog.ForModule(page, Options, isAdmin: true, canManageWelcome: true, isOwner: true)))
            .Concat(MonzeHelpCatalog.ForModule("unknown", Options, isAdmin: true, canManageWelcome: true));

        Assert.All(entries, static entry => Assert.False(
            Regex.IsMatch(Regex.Replace(entry.Value, @"\{[^}]*\}", string.Empty), @"\b(summary|role|rule|welcome|embed|text|form|placeholder|avatar|module|mention|reply)\b", RegexOptions.IgnoreCase),
            entry.Value));
    }

    private static IReadOnlyList<ButtonMessageComponent> Buttons(MessageContent content)
        => content.Components!.SelectMany(static row => row.Components).OfType<ButtonMessageComponent>().ToArray();
}
