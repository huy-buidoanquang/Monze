using Mezon.Net.Client;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Ui;
using Xunit;

namespace Monze.Tests;

public sealed class MeetingCardTests
{
    [Fact]
    public void The_invitation_names_the_meeting_and_shows_the_instruction_as_the_description()
    {
        var content = MonzeMessageBuilder.MeetingInvitation(
            new MeetingInvitation(42, "voice-room", "Sprint Review"),
            MonzeMessages.MeetingAgentInstruction);
        var embed = Assert.Single(content.Embeds!);

        Assert.Equal("@here Mọi người tham gia phòng voice-room để bắt đầu cuộc họp.", content.Text);
        Assert.Equal("Cuộc họp: Sprint Review", embed.Title);
        Assert.Equal(MonzeMessages.MeetingAgentInstruction, embed.Description);
        Assert.Empty(embed.Fields ?? []);
        Assert.Equal("Monze · Cuộc họp", embed.Footer?.Text);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_agent_status_keeps_the_title_of_the_invitation(bool summarizing)
    {
        var content = MonzeMessageBuilder.MeetingAgentStatus(
            new MeetingSessionBinding(42, 7, 8, 9, false, 100, MeetingTitle: "Sprint Review", VoiceChannelLabel: "voice-room"),
            summarizing);
        var embed = Assert.Single(content.Embeds!);

        Assert.Equal("Cuộc họp: Sprint Review", embed.Title);
        Assert.False(string.IsNullOrEmpty(embed.Description));
        Assert.Empty(embed.Fields ?? []);
    }

    [Fact]
    public void Direct_agent_statuses_use_the_meeting_title()
    {
        Assert.Equal("Cuộc họp", Assert.Single(MonzeMessageBuilder.AgentWaiting().Embeds!).Title);
        Assert.Equal("Cuộc họp", Assert.Single(MonzeMessageBuilder.AgentSummarizing().Embeds!).Title);
    }

    [Fact]
    public void A_failed_summary_is_a_warning_with_its_text_as_the_description()
    {
        var embed = Assert.Single(MonzeMessageBuilder.MeetingSummary(MonzeMessages.SummaryFailed).Embeds!);

        Assert.Equal(MonzeEmbedColors.Warning, embed.Color);
        Assert.Equal(MonzeMessages.SummaryFailed, embed.Description);
        Assert.Empty(embed.Fields ?? []);
    }

    [Fact]
    public void The_summary_shows_its_content_as_the_description_and_links_the_transcript_once()
    {
        const string url = "https://mezon.ai/developers/transcript-calls/room-1";
        var delivery = MonzeMessageBuilder.MeetingSummaryMessages(new MeetingSummaryPresentation(
            "Tóm tắt cuộc họp #42 · 🔊 voice-room",
            "Việc cần làm sau cuộc họp #42 · 🔊 voice-room",
            "Thứ 5, ngày 01 tháng 10 năm 2026\nCuộc họp diễn ra trong 30 phút. 16:10 - 16:40",
            "- Clan Nick: 2 phút (50%)",
            "Nội dung",
            url,
            [new MeetingSummaryActionItem("Clan Nick", "1. Việc cần làm")]));
        var summary = MessageContent.Parse(delivery.SummaryContentJson);
        var embed = Assert.Single(summary.Embeds!);

        Assert.Equal("Nội dung", embed.Description);
        Assert.Equal(["Thời gian", "Người tham gia"], embed.Fields!.Select(static field => field.Name));
        Assert.DoesNotContain(embed.Fields!, static field => field.Value.Contains(url, StringComparison.Ordinal));
        Assert.Equal(url, Assert.IsType<ButtonMessageComponent>(Assert.Single(Assert.Single(summary.Components!).Components)).Url);
    }
}
