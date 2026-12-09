using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Monze;
using Monze.Testing;
using Xunit;

namespace Monze.Tests.Hosting;

public sealed class ReconnectStoppedGuardTests
{
    [Fact]
    [Req("REQ-CONN-001")]
    public async Task Reconnect_stopped_while_running_sets_exit_code_and_stops_host()
    {
        var lifetime = new StubHostLifetime();
        int? exitCode = null;

        await MonzeBot.HandleReconnectStoppedAsync(
            new InvalidOperationException("reconnect stopped"),
            CancellationToken.None,
            lifetime,
            NullLogger.Instance,
            code => exitCode = code);

        Assert.Equal(1, exitCode);
        Assert.Equal(1, lifetime.StopCalls);
    }

    [Fact]
    public async Task Reconnect_stopped_during_shutdown_is_ignored()
    {
        var lifetime = new StubHostLifetime();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        int? exitCode = null;

        await MonzeBot.HandleReconnectStoppedAsync(
            new InvalidOperationException("reconnect stopped"),
            cts.Token,
            lifetime,
            NullLogger.Instance,
            code => exitCode = code);

        Assert.Null(exitCode);
        Assert.Equal(0, lifetime.StopCalls);
    }

    [Fact]
    public async Task Reconnect_stopped_without_lifetime_still_sets_exit_code()
    {
        int? exitCode = null;

        await MonzeBot.HandleReconnectStoppedAsync(
            new InvalidOperationException("reconnect stopped"),
            CancellationToken.None,
            lifetime: null,
            NullLogger.Instance,
            code => exitCode = code);

        Assert.Equal(1, exitCode);
    }

    private sealed class StubHostLifetime : IHostApplicationLifetime
    {
        public int StopCalls { get; private set; }
        public CancellationToken ApplicationStarted => CancellationToken.None;
        public CancellationToken ApplicationStopping => CancellationToken.None;
        public CancellationToken ApplicationStopped => CancellationToken.None;
        public void StopApplication() => StopCalls++;
    }
}
