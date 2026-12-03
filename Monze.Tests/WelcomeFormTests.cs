using System.Text.RegularExpressions;
using Mezon.Net.Client;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Domain;
using Monze.Ui;
using Xunit;

namespace Monze.Tests;

public sealed class WelcomeFormTests
{
    private static readonly MonzeCommandOptions Options = new("*", MonzeCommandNames.Monze);
    private static readonly WelcomeSetupSection[] Sections = [WelcomeSetupSection.General, WelcomeSetupSection.Images, WelcomeSetupSection.Author, WelcomeSetupSection.Advanced];
    private static readonly string[] Tabs = [MonzeButtonId.WelcomeGeneral, MonzeButtonId.WelcomeImages, MonzeButtonId.WelcomeAuthorSection, MonzeButtonId.WelcomeAdvanced];

    [Theory]
    [InlineData(WelcomeSetupSection.General, MonzeButtonId.WelcomeGeneral)]
    [InlineData(WelcomeSetupSection.Images, MonzeButtonId.WelcomeImages)]
    [InlineData(WelcomeSetupSection.Author, MonzeButtonId.WelcomeAuthorSection)]
    [InlineData(WelcomeSetupSection.Advanced, MonzeButtonId.WelcomeAdvanced)]
    public void Only_the_open_tab_stands_out(WelcomeSetupSection section, string tab)
    {
        var tabs = Buttons(Settings(section)).Where(static button => Tabs.Contains(button.Id)).ToArray();

        Assert.Equal(tab, Assert.Single(tabs, static button => button.Style == (int)MessageButtonStyle.Primary).Id);
        Assert.Equal(3, tabs.Count(static button => button.Style == (int)MessageButtonStyle.Secondary));
    }

    [Fact]
    public void Actions_are_vietnamese_and_only_saving_is_coloured()
    {
        var buttons = Buttons(Settings(WelcomeSetupSection.General));
        var preview = buttons.Single(static button => button.Id == MonzeButtonId.WelcomePreview);
        var save = buttons.Single(static button => button.Id == MonzeButtonId.WelcomeSave);
        var cancel = buttons.Single(static button => button.Id == MonzeButtonId.WelcomeCancel);

        Assert.Equal(("Xem trước", (int)MessageButtonStyle.Secondary), (preview.Label, preview.Style));
        Assert.Equal(("Lưu", (int)MessageButtonStyle.Success), (save.Label, save.Style));
        Assert.Equal(("Hủy", (int)MessageButtonStyle.Secondary), (cancel.Label, cancel.Style));
    }

    [Fact]
    public void Inputs_show_an_example_instead_of_repeating_the_hint()
    {
        var inputs = Sections.SelectMany(static section => Settings(section).Embeds![0].Fields!)
            .Where(static field => field.Input is InputMessageComponent)
            .ToArray();

        Assert.Equal(13, inputs.Length);
        Assert.All(inputs, static field => Assert.NotEqual(field.Value, ((InputMessageComponent)field.Input!).Placeholder));
    }

    [Fact]
    public void Form_texts_are_vietnamese()
    {
        var texts = Sections.SelectMany(static section =>
            {
                var content = Settings(section);
                return content.Embeds![0].Fields!
                    .SelectMany(static field => new[] { field.Name, field.Value, (field.Input as InputMessageComponent)?.Placeholder ?? string.Empty })
                    .Concat(Buttons(content).Select(static button => button.Label));
            })
            .Append(MonzeMessages.WelcomeSetupText())
            .Append(MonzeMessages.WelcomeDraftReady());

        Assert.All(texts, static text => Assert.False(
            Regex.IsMatch(Regex.Replace(text, @"\{[^}]*\}", string.Empty), @"\b(embed|footer|field|thumbnail|image|preview|submit|welcome)\b", RegexOptions.IgnoreCase),
            text));
    }

    [Theory]
    [InlineData(true, "Đang bật")]
    [InlineData(false, "Đang tắt")]
    public void The_status_field_tells_the_current_state(bool enabled, string expected)
        => Assert.Contains(
            expected,
            MonzeMessageBuilder.WelcomeSettings(new WelcomeSettings(enabled, null, 1)).Embeds![0].Fields![0].Value,
            StringComparison.Ordinal);

    [Fact]
    public void The_preview_shows_only_what_members_will_see()
    {
        var content = MonzeMessageBuilder.WelcomePreview(new WelcomeEmbedSettings(Title: "Mẫu", Description: "Xin chào"), Options, "ABC123", "Chào {user}");
        var buttons = Buttons(content);

        Assert.Empty(content.Embeds![0].Fields ?? []);
        Assert.Equal(["Chỉnh sửa", "Lưu", "Đóng"], buttons.Select(static button => button.Label));
        Assert.Equal((int)MessageButtonStyle.Secondary, buttons.Single(static button => button.Id == MonzeButtonId.HelpClose).Style);
    }

    [Fact]
    public void Welcome_quick_actions_say_loi_chao_and_close_quietly()
    {
        var buttons = Buttons(MonzeMessageBuilder.Card(new CommandOutcome { Title = MonzeMessages.TitleWelcome, Text = "ok", Tone = MonzeTone.Ok, ShowWelcomeHelp = true }, Options));

        Assert.Equal("Cấu hình lời chào", buttons.Single(static button => button.Id == MonzeButtonId.WelcomeSettings).Label);
        Assert.Equal((int)MessageButtonStyle.Secondary, buttons.Single(static button => button.Id == MonzeButtonId.HelpClose).Style);
    }

    private static MessageContent Settings(WelcomeSetupSection section)
        => MonzeMessageBuilder.WelcomeSettings(new WelcomeSettings(true, "Chào {user}", 1), section);

    private static IReadOnlyList<ButtonMessageComponent> Buttons(MessageContent content)
        => content.Components!.SelectMany(static row => row.Components).OfType<ButtonMessageComponent>().ToArray();
}
