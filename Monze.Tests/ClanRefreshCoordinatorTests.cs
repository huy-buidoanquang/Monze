using Monze.Testing;
using Xunit;

namespace Monze.Tests;

public sealed class ClanRefreshCoordinatorTests
{
    [Fact]
    public async Task Refresh_joined_clan_stops_immediately_when_clan_is_discovered_on_first_attempt()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero));
        using var coordinator = new ClanRefreshCoordinator(time);
        var known = new HashSet<long>();
        var attempts = 0;

        var discovered = await coordinator.RefreshJoinedClanAsync(
            42,
            _ =>
            {
                attempts++;
                known.Add(42);
                return Task.CompletedTask;
            },
            known.Contains,
            CancellationToken.None);

        Assert.True(discovered);
        Assert.Equal(1, attempts);
        Assert.Equal(0, time.ActiveTimerCount);
    }

    [Fact]
    public async Task Refresh_joined_clan_retries_with_exponential_backoff_until_clan_is_discovered()
    {
        var start = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
        var time = new ManualTimeProvider(start);
        using var coordinator = new ClanRefreshCoordinator(
            time,
            botJoinRetryBase: TimeSpan.FromMilliseconds(250),
            botJoinMaxAttempts: 4);
        var known = new HashSet<long>();
        var attemptTimes = new List<DateTimeOffset>();
        var attemptSignals = new[]
        {
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously),
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously),
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)
        };

        var task = coordinator.RefreshJoinedClanAsync(
            42,
            _ =>
            {
                var index = attemptTimes.Count;
                attemptTimes.Add(time.GetUtcNow());
                if (attemptTimes.Count == 3)
                {
                    known.Add(42);
                }

                attemptSignals[index].TrySetResult();
                return Task.CompletedTask;
            },
            known.Contains,
            CancellationToken.None);

        await attemptSignals[0].Task.WaitAsync(TimeSpan.FromSeconds(5));
        await WaitForActiveTimerAsync(time);
        Assert.False(task.IsCompleted);

        time.Advance(TimeSpan.FromMilliseconds(249));
        Assert.False(attemptSignals[1].Task.IsCompleted);
        time.Advance(TimeSpan.FromMilliseconds(1));
        await attemptSignals[1].Task.WaitAsync(TimeSpan.FromSeconds(5));
        await WaitForActiveTimerAsync(time);
        Assert.False(task.IsCompleted);

        time.Advance(TimeSpan.FromMilliseconds(499));
        Assert.False(attemptSignals[2].Task.IsCompleted);
        time.Advance(TimeSpan.FromMilliseconds(1));

        Assert.True(await task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(
            [start, start.AddMilliseconds(250), start.AddMilliseconds(750)],
            attemptTimes);
    }

    [Fact]
    public async Task Refresh_joined_clan_returns_false_after_exhausting_attempts()
    {
        var start = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
        var time = new ManualTimeProvider(start);
        using var coordinator = new ClanRefreshCoordinator(
            time,
            botJoinRetryBase: TimeSpan.FromMilliseconds(100),
            botJoinMaxAttempts: 4);
        var attemptTimes = new List<DateTimeOffset>();
        var attemptSignals = new[]
        {
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously),
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously),
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously),
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)
        };

        var task = coordinator.RefreshJoinedClanAsync(
            99,
            _ =>
            {
                var index = attemptTimes.Count;
                attemptTimes.Add(time.GetUtcNow());
                attemptSignals[index].TrySetResult();
                return Task.CompletedTask;
            },
            static _ => false,
            CancellationToken.None);

        await attemptSignals[0].Task.WaitAsync(TimeSpan.FromSeconds(5));
        await WaitForActiveTimerAsync(time);
        time.Advance(TimeSpan.FromMilliseconds(100));

        await attemptSignals[1].Task.WaitAsync(TimeSpan.FromSeconds(5));
        await WaitForActiveTimerAsync(time);
        time.Advance(TimeSpan.FromMilliseconds(200));

        await attemptSignals[2].Task.WaitAsync(TimeSpan.FromSeconds(5));
        await WaitForActiveTimerAsync(time);
        time.Advance(TimeSpan.FromMilliseconds(400));

        Assert.False(await task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(
            [
                start,
                start.AddMilliseconds(100),
                start.AddMilliseconds(300),
                start.AddMilliseconds(700)
            ],
            attemptTimes);
    }

    [Fact]
    public async Task Refresh_joined_clan_skips_remaining_attempts_when_clan_becomes_known_during_backoff()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero));
        using var coordinator = new ClanRefreshCoordinator(
            time,
            botJoinRetryBase: TimeSpan.FromMilliseconds(200),
            botJoinMaxAttempts: 4);
        var known = new HashSet<long>();
        var attempts = 0;

        var task = coordinator.RefreshJoinedClanAsync(
            77,
            _ =>
            {
                attempts++;
                return Task.CompletedTask;
            },
            known.Contains,
            CancellationToken.None);

        Assert.Equal(1, attempts);
        await WaitForActiveTimerAsync(time);
        known.Add(77);
        time.Advance(TimeSpan.FromMilliseconds(200));

        Assert.True(await task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task Unknown_clan_refresh_skips_known_or_invalid_clan()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero));
        using var coordinator = new ClanRefreshCoordinator(time);
        var known = new HashSet<long> { 10 };
        var calls = 0;

        Assert.False(await coordinator.TryRefreshUnknownClanAsync(0, known.Contains, _ => { calls++; return Task.CompletedTask; }, CancellationToken.None));
        Assert.False(await coordinator.TryRefreshUnknownClanAsync(-1, known.Contains, _ => { calls++; return Task.CompletedTask; }, CancellationToken.None));
        Assert.False(await coordinator.TryRefreshUnknownClanAsync(10, known.Contains, _ => { calls++; return Task.CompletedTask; }, CancellationToken.None));
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task Unknown_clan_refresh_enforces_monotonic_cooldown_across_wall_clock_jumps()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero));
        using var coordinator = new ClanRefreshCoordinator(
            time,
            unknownClanCooldown: TimeSpan.FromSeconds(15));
        var calls = 0;

        Assert.True(await coordinator.TryRefreshUnknownClanAsync(
            55,
            static _ => false,
            _ => { calls++; return Task.CompletedTask; },
            CancellationToken.None));
        Assert.Equal(1, calls);

        time.JumpWallClock(TimeSpan.FromHours(2));
        Assert.False(await coordinator.TryRefreshUnknownClanAsync(
            55,
            static _ => false,
            _ => { calls++; return Task.CompletedTask; },
            CancellationToken.None));
        Assert.Equal(1, calls);

        time.Advance(TimeSpan.FromSeconds(14));
        Assert.False(await coordinator.TryRefreshUnknownClanAsync(
            56,
            static _ => false,
            _ => { calls++; return Task.CompletedTask; },
            CancellationToken.None));
        Assert.Equal(1, calls);

        time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(await coordinator.TryRefreshUnknownClanAsync(
            56,
            static _ => false,
            _ => { calls++; return Task.CompletedTask; },
            CancellationToken.None));
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Concurrent_unknown_clan_refreshes_coalesce_when_first_refresh_discovers_clan()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero));
        using var coordinator = new ClanRefreshCoordinator(time);
        var known = new HashSet<long>();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;

        var first = coordinator.TryRefreshUnknownClanAsync(
            88,
            known.Contains,
            async _ =>
            {
                Interlocked.Increment(ref calls);
                entered.TrySetResult();
                await release.Task;
                known.Add(88);
            },
            CancellationToken.None);

        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));

        var second = coordinator.TryRefreshUnknownClanAsync(
            88,
            known.Contains,
            _ =>
            {
                Interlocked.Increment(ref calls);
                return Task.CompletedTask;
            },
            CancellationToken.None);

        release.SetResult();

        Assert.True(await first);
        Assert.False(await second);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Unknown_clan_refresh_keeps_cooldown_when_refresh_throws()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero));
        using var coordinator = new ClanRefreshCoordinator(
            time,
            unknownClanCooldown: TimeSpan.FromSeconds(15));
        var calls = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            coordinator.TryRefreshUnknownClanAsync(
                91,
                static _ => false,
                _ =>
                {
                    calls++;
                    throw new InvalidOperationException("boom");
                },
                CancellationToken.None));

        Assert.False(await coordinator.TryRefreshUnknownClanAsync(
            91,
            static _ => false,
            _ => { calls++; return Task.CompletedTask; },
            CancellationToken.None));
        Assert.Equal(1, calls);
    }

    private static async Task WaitForActiveTimerAsync(ManualTimeProvider time)
    {
        for (var i = 0; i < 200 && time.ActiveTimerCount == 0; i++)
        {
            await Task.Yield();
        }

        Assert.True(time.ActiveTimerCount > 0);
    }
}
