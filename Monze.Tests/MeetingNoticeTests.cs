using Monze.Application;
using Monze.Application.Commands;
using Xunit;

namespace Monze.Tests;

public sealed class MeetingNoticeTests
{
    private const long ClanId = 1001;
    private const long ChannelId = 2001;
    private const long UserId = 3001;

    [Fact]
    public async Task No_free_voice_room_is_a_meeting_warning()
    {
        var app = new MonzeAppTestDependencies().CreateApp();

        var outcome = await app.HandleMeetingAsync(
            ClanId,
            ChannelId,
            UserId,
            ["now"],
            _ => Task.FromResult<MeetingVoiceCandidate?>(null),
            CancellationToken.None);

        Assert.Equal(MonzeMessages.NoVoiceRoom, outcome.Text);
        Assert.Equal(MonzeMessages.TitleMeeting, outcome.Title);
        Assert.Equal(MonzeTone.Warn, outcome.Tone);
    }

    [Fact]
    public async Task A_time_in_the_past_is_a_meeting_warning()
    {
        var app = new MonzeAppTestDependencies().CreateApp();

        var outcome = await app.HandleMeetingAsync(
            ClanId,
            ChannelId,
            UserId,
            ["Họp", "01/01/2020", "09:00", "once"],
            _ => Task.FromResult<MeetingVoiceCandidate?>(null),
            CancellationToken.None);

        Assert.Equal(MonzeMessages.TitleMeeting, outcome.Title);
        Assert.Equal(MonzeTone.Warn, outcome.Tone);
    }
}
