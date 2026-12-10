using Mezon.Net.Core;
using Xunit;

namespace Monze.Tests;

public sealed class PrivateChannelJoinTests
{
    [Theory]
    [InlineData(100, 200, (int)ChannelType.Channel, 1, true)]
    [InlineData(100, 200, (int)ChannelType.MezonVoice, 1, true)]
    [InlineData(100, 200, (int)ChannelType.Thread, 0, true)]
    [InlineData(100, 200, (int)ChannelType.Thread, 1, true)]
    [InlineData(100, 200, (int)ChannelType.Channel, 0, false)]
    [InlineData(100, 200, (int)ChannelType.MezonVoice, 0, false)]
    [InlineData(100, 200, (int)ChannelType.Dm, 1, false)]
    [InlineData(100, 200, (int)ChannelType.Group, 1, false)]
    [InlineData(0, 200, (int)ChannelType.Channel, 1, false)]
    [InlineData(100, 0, (int)ChannelType.Channel, 1, false)]
    [InlineData(100, -1, (int)ChannelType.Thread, 0, false)]
    public void Needs_explicit_channel_join_matches_clan_private_channels_and_threads(
        long clanId,
        long channelId,
        int channelType,
        int channelPrivate,
        bool expected)
    {
        Assert.Equal(expected, MonzeBot.NeedsExplicitChannelJoin(clanId, channelId, channelType, channelPrivate));
    }
}
