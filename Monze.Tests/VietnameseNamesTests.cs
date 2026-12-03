using System.Text.RegularExpressions;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Ui;
using Xunit;

namespace Monze.Tests;

public sealed class VietnameseNamesTests
{
    public static TheoryData<string, string> Texts => new()
    {
        { nameof(MonzeMessages.TitleMeeting), MonzeMessages.TitleMeeting },
        { nameof(MonzeMessages.TitleSummary), MonzeMessages.TitleSummary },
        { nameof(MonzeMessages.TitleRole), MonzeMessages.TitleRole },
        { nameof(MonzeMessages.TitleWelcome), MonzeMessages.TitleWelcome },
        { nameof(MonzeMessages.TitleWelcomeSetup), MonzeMessages.TitleWelcomeSetup },
        { nameof(MonzeMessages.TitleAvatar), MonzeMessages.TitleAvatar },
        { nameof(MonzeMessages.WelcomeAdminOnly), MonzeMessages.WelcomeAdminOnly },
        { nameof(MonzeMessages.SummaryAdminOnly), MonzeMessages.SummaryAdminOnly },
        { nameof(MonzeMessages.WelcomeEnabled), MonzeMessages.WelcomeEnabled },
        { nameof(MonzeMessages.WelcomeDisabled), MonzeMessages.WelcomeDisabled },
        { nameof(MonzeMessages.WelcomeEmbedSaved), MonzeMessages.WelcomeEmbedSaved },
        { nameof(MonzeMessages.WelcomeEmbedRemoved), MonzeMessages.WelcomeEmbedRemoved },
        { nameof(MonzeMessages.WelcomeMessageSaved), MonzeMessages.WelcomeMessageSaved },
        { nameof(MonzeMessages.WelcomeMessageRemoved), MonzeMessages.WelcomeMessageRemoved },
        { nameof(MonzeMessages.WelcomeMessageRequired), MonzeMessages.WelcomeMessageRequired },
        { nameof(MonzeMessages.WelcomeSetupCancelled), MonzeMessages.WelcomeSetupCancelled },
        { nameof(MonzeMessages.WelcomeDraftInvalid), MonzeMessages.WelcomeDraftInvalid },
        { nameof(MonzeMessages.WelcomeConfigurationChanged), MonzeMessages.WelcomeConfigurationChanged },
        { nameof(MonzeMessages.WelcomePreview), MonzeMessages.WelcomePreview },
        { nameof(MonzeMessages.RoleGatewayNotReady), MonzeMessages.RoleGatewayNotReady },
        { nameof(MonzeMessages.RoleNotFound), MonzeMessages.RoleNotFound },
        { nameof(MonzeMessages.RoleSelfNotAllowed), MonzeMessages.RoleSelfNotAllowed },
        { nameof(MonzeMessages.RoleAssignFailed), MonzeMessages.RoleAssignFailed },
        { nameof(MonzeMessages.RoleAssigned), MonzeMessages.RoleAssigned },
        { nameof(MonzeMessages.RoleRuleInvalid), MonzeMessages.RoleRuleInvalid },
        { nameof(MonzeMessages.RoleRuleNotFound), MonzeMessages.RoleRuleNotFound },
        { nameof(MonzeMessages.RoleAutomationEnabled), MonzeMessages.RoleAutomationEnabled },
        { nameof(MonzeMessages.RoleAutomationDisabled), MonzeMessages.RoleAutomationDisabled },
        { nameof(MonzeMessages.AvatarUnavailable), MonzeMessages.AvatarUnavailable },
        { nameof(MonzeMessages.AvatarReplyRequired), MonzeMessages.AvatarReplyRequired }
    };

    [Theory]
    [MemberData(nameof(Texts))]
    public void Texts_use_vietnamese_names_and_one_spelling(string name, string text)
        => Assert.False(
            Regex.IsMatch(Regex.Replace(text, @"\*[a-z]+(?: [a-z]+)*", string.Empty), @"\b(meeting|summary|role|rule|welcome|embed|setup|gateway|avatar|reply)\b|huỷ|xoá", RegexOptions.IgnoreCase),
            $"{name}: {text}");

    [Fact]
    public void Permission_refusals_name_the_same_two_roles()
    {
        foreach (var text in new[] { MonzeMessages.AdminOnly, MonzeMessages.WelcomeAdminOnly, MonzeMessages.SummaryAdminOnly })
        {
            Assert.StartsWith("Chỉ owner của clan hoặc admin được ủy quyền mới ", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task A_refused_welcome_command_is_titled_with_the_feature()
    {
        var outcome = await new MonzeAppTestDependencies().CreateApp().HandleMonzeAsync(
            1001,
            2001,
            3001,
            new CommandArguments([MonzeCommandNames.Welcome, "on"]),
            CancellationToken.None);

        Assert.Equal(MonzeMessages.WelcomeAdminOnly, outcome.Text);
        Assert.Equal(MonzeMessages.TitleWelcome, outcome.Title);
    }

    [Fact]
    public void The_avatar_card_uses_the_vietnamese_title()
        => Assert.Equal(
            MonzeMessages.TitleAvatar,
            Assert.Single(MonzeMessageBuilder.Avatar(new MonzeAvatarTarget(7, "An", "https://cdn.example/a.png")).Embeds!).Title);

    [Fact]
    public void A_card_titled_monze_is_not_signed_monze_again()
        => Assert.Null(Assert.Single(MonzeMessageBuilder.Card(MonzeMessages.TitleMonze, "x", MonzeTone.Warn).Embeds!).Footer);
}
