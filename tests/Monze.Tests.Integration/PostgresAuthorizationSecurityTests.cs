using Monze.Application;
using Monze.Infrastructure.Persistence;
using Npgsql;
using Monze.Testing;
using Xunit;

namespace Monze.Tests;

public sealed class PostgresAuthorizationSecurityTests
{
    [DbFact]
    public async Task Unauthorized_write_paths_are_denied_by_database_predicates()
    {
        var connectionString = PostgresTestConfiguration.ReadConnectionString();
        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        const long clanId = 2104288434238525440L;
        const long unauthorizedUserId = long.MaxValue;
        var targetUserId = Random.Shared.NextInt64(1, long.MaxValue - 1);
        var roleId = Random.Shared.NextInt64(1, long.MaxValue - 1);

        await using var dataSource = NpgsqlDataSource.Create(connectionString!);
        var authorization = new PostgresAuthorizationRepository(dataSource);
        var welcome = new PostgresWelcomeRepository(dataSource);
        var roles = new PostgresRoleRepository(dataSource);
        var before = await welcome.GetWelcomeAsync(clanId, CancellationToken.None);

        try
        {
            Assert.False(await authorization.SetDelegateAsync(
                clanId,
                unauthorizedUserId,
                targetUserId,
                true,
                CancellationToken.None));

            Assert.Equal(0, await welcome.SetWelcomeConfigurationAsync(
                clanId,
                unauthorizedUserId,
                before?.Enabled ?? false,
                "must-not-be-written",
                new WelcomeEmbedSettings(Title: "must-not-be-written"),
                CancellationToken.None));

            Assert.False(await roles.SetRoleAutomationEnabledAsync(
                clanId,
                unauthorizedUserId,
                false,
                CancellationToken.None));

            Assert.False(await roles.SetRoleRuleAsync(
                clanId,
                unauthorizedUserId,
                roleId,
                Monze.Domain.RoleRuleKind.OnJoin,
                null,
                CancellationToken.None));

            Assert.False(await roles.RemoveRoleRuleAsync(
                clanId,
                unauthorizedUserId,
                roleId,
                Monze.Domain.RoleRuleKind.OnJoin,
                CancellationToken.None));

            var after = await welcome.GetWelcomeAsync(clanId, CancellationToken.None);
            Assert.Equal(before, after);
        }
        finally
        {
            await using var connection = await dataSource.OpenConnectionAsync();
            await using var command = new NpgsqlCommand("""
                DELETE FROM role_rule
                WHERE clan_id = @clan AND role_id = @role;
                DELETE FROM clan_admin
                WHERE clan_id = @clan AND user_id = @target;
                """, connection);
            command.Parameters.AddWithValue("clan", clanId);
            command.Parameters.AddWithValue("role", roleId);
            command.Parameters.AddWithValue("target", targetUserId);
            await command.ExecuteNonQueryAsync();
        }
    }

    [DbFact]
    [Req("REQ-SETUP-001")]
    [Covers("port:IAuthorizationRepository.ListDelegatesAsync")]
    public async Task List_delegates_returns_active_clan_delegates_in_user_id_order()
    {
        var connectionString = PostgresTestConfiguration.ReadConnectionString();
        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        var clanId = -Random.Shared.NextInt64(1, long.MaxValue);
        var ownerId = Random.Shared.NextInt64(1, long.MaxValue);
        const long firstDelegate = 100L;
        const long secondDelegate = 200L;

        await using var dataSource = NpgsqlDataSource.Create(connectionString!);
        var authorization = new PostgresAuthorizationRepository(dataSource);
        await using (var setupConn = await dataSource.OpenConnectionAsync())
        await using (var setupCmd = new NpgsqlCommand("INSERT INTO clan_registry(clan_id, owner_id) VALUES (@clan, @owner);", setupConn))
        {
            setupCmd.Parameters.AddWithValue("clan", clanId);
            setupCmd.Parameters.AddWithValue("owner", ownerId);
            await setupCmd.ExecuteNonQueryAsync();
        }

        try
        {
            Assert.Empty(await authorization.ListDelegatesAsync(clanId, CancellationToken.None));
            Assert.True(await authorization.SetDelegateAsync(clanId, ownerId, secondDelegate, true, CancellationToken.None));
            Assert.True(await authorization.SetDelegateAsync(clanId, ownerId, firstDelegate, true, CancellationToken.None));
            Assert.Equal(new[] { firstDelegate, secondDelegate }, await authorization.ListDelegatesAsync(clanId, CancellationToken.None));

            Assert.True(await authorization.SetDelegateAsync(clanId, ownerId, firstDelegate, false, CancellationToken.None));
            Assert.Equal(new[] { secondDelegate }, await authorization.ListDelegatesAsync(clanId, CancellationToken.None));
        }
        finally
        {
            await using var cleanupConn = await dataSource.OpenConnectionAsync();
            await using var cleanupCmd = new NpgsqlCommand("""
                DELETE FROM clan_admin WHERE clan_id = @clan;
                DELETE FROM clan_registry WHERE clan_id = @clan;
                """, cleanupConn);
            cleanupCmd.Parameters.AddWithValue("clan", clanId);
            await cleanupCmd.ExecuteNonQueryAsync();
        }
    }
}
