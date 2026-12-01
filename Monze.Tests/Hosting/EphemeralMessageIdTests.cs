using Monze;
using Xunit;

namespace Monze.Tests.Hosting;

public sealed class EphemeralMessageIdTests
{
    [Fact]
    public void Aligned_anchor_stays_between_anchor_and_next_server_message()
    {
        const long anchor = 1_840_651_252_644_447_232L;
        const long nextServerMessage = (anchor & ~((1L << 22) - 1)) + (1L << 22);

        var ids = new HashSet<long>();
        for (var i = 0; i < 64; i++)
        {
            var id = MonzeBot.AllocateEphemeralMessageId(anchor);
            Assert.InRange(id, anchor + 1, nextServerMessage - 1);
            Assert.NotEqual(0L, id & ((1L << 10) - 1));
            ids.Add(id);
        }

        Assert.True(ids.Count > 1);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(1_900_000_000_000_000_001L)]
    public void Unaligned_or_missing_anchor_produces_positive_non_colliding_ids(long anchor)
    {
        var ids = new HashSet<long>();
        for (var i = 0; i < 64; i++)
        {
            var id = MonzeBot.AllocateEphemeralMessageId(anchor);
            Assert.True(id > 2_200_000_000_000_000_000L);
            ids.Add(id);
        }

        Assert.Equal(64, ids.Count);
    }
}
