using Monze.Infrastructure.Persistence;
using Npgsql;
using Monze.Testing;
using Xunit;

namespace Monze.Tests;

public sealed class PostgresUserProfileRepositoryTests
{
    [DbFact]
    public async Task Profile_upsert_is_clan_scoped_and_preserves_display_priority()
    {
        var connectionString = PostgresTestConfiguration.ReadConnectionString();
        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        const long clanId = 2104288434238525440L;
        var userId = Random.Shared.NextInt64(1, long.MaxValue);
        await using var dataSource = NpgsqlDataSource.Create(connectionString!);
        var repository = new PostgresUserProfileRepository(dataSource);
        try
        {
            await repository.UpsertAsync(
                clanId,
                userId,
                "Clan Nick",
                "Display Name",
                "username",
                "https://cdn.example/avatar.png",
                null,
                CancellationToken.None);

            var stored = await repository.GetByIdAsync(clanId, userId, CancellationToken.None);
            Assert.NotNull(stored);
            Assert.Equal("Clan Nick", stored!.Label);
            Assert.Equal("https://cdn.example/avatar.png", stored.AvatarUrl);

            await repository.UpsertAsync(
                clanId,
                userId,
                null,
                null,
                null,
                null,
                null,
                CancellationToken.None);

            var afterUnknownAvatar = await repository.GetByIdAsync(
                clanId,
                userId,
                CancellationToken.None);
            Assert.NotNull(afterUnknownAvatar);
            Assert.Equal("https://cdn.example/avatar.png", afterUnknownAvatar!.AvatarUrl);
            Assert.Equal("Clan Nick", afterUnknownAvatar.Label);

            await repository.UpsertAsync(
                clanId,
                userId,
                null,
                null,
                null,
                string.Empty,
                null,
                CancellationToken.None);

            var afterAvatarRemoval = await repository.GetByIdAsync(
                clanId,
                userId,
                CancellationToken.None);
            Assert.NotNull(afterAvatarRemoval);
            Assert.Null(afterAvatarRemoval!.AvatarUrl);
            Assert.Equal("Clan Nick", afterAvatarRemoval.Label);

            var otherClan = await repository.GetByIdAsync(
                clanId + 1,
                userId,
                CancellationToken.None);
            Assert.Null(otherClan);
        }
        finally
        {
            await using var connection = await dataSource.OpenConnectionAsync();
            await using var command = new NpgsqlCommand(
                "DELETE FROM clan_user_profile WHERE clan_id = @clan AND user_id = @user;",
                connection);
            command.Parameters.AddWithValue("clan", clanId);
            command.Parameters.AddWithValue("user", userId);
            await command.ExecuteNonQueryAsync();
        }
    }

    [DbFact]
    [Req("REQ-ROLE-001", "REQ-SETUP-001", "REQ-WEL-003", "REQ-AVA-001")]
    [Covers("port:IUserProfileRepository.RecordMemberJoinedAsync", "port:IUserProfileRepository.RecordMembersLeftAsync", "port:IUserProfileRepository.IsActiveMemberAsync", "port:IUserProfileRepository.FindByHandleAsync", "port:IUserProfileRepository.ListByHandlesAsync", "port:IUserProfileRepository.ListActiveMembersWithJoinTimeAsync")]
    public async Task Local_roster_tracks_joins_leaves_bot_flag_and_handle_lookups()
    {
        var connectionString = PostgresTestConfiguration.ReadConnectionString();
        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        var clanId = Random.Shared.NextInt64(1, long.MaxValue);
        var humanId = Random.Shared.NextInt64(1, long.MaxValue);
        var botId = Random.Shared.NextInt64(1, long.MaxValue);
        var joinedAt = new DateTimeOffset(2026, 9, 1, 10, 0, 0, TimeSpan.Zero);

        await using var dataSource = NpgsqlDataSource.Create(connectionString!);
        var repository = new PostgresUserProfileRepository(dataSource);
        try
        {
            await repository.RecordMemberJoinedAsync(
                clanId, humanId, isBot: false, "Human Nick", "Human Display", "human_user",
                "https://cdn.example/human.png", joinedAt, CancellationToken.None);
            await repository.RecordMemberJoinedAsync(
                clanId, botId, isBot: true, null, "Helper Bot", "helper_bot",
                null, joinedAt.AddMinutes(1), CancellationToken.None);

            Assert.True(await repository.IsActiveMemberAsync(clanId, humanId, CancellationToken.None));
            Assert.True(await repository.IsActiveMemberAsync(clanId, botId, CancellationToken.None));

            var byHandle = await repository.FindByHandleAsync(clanId, "HUMAN_USER", CancellationToken.None);
            Assert.NotNull(byHandle);
            Assert.Equal(humanId, byHandle!.UserId);

            var byHandles = await repository.ListByHandlesAsync(clanId, ["human_user", "Helper Bot", "missing"], CancellationToken.None);
            Assert.Equal(2, byHandles.Count);

            var active = await repository.ListActiveMembersWithJoinTimeAsync(clanId, CancellationToken.None);
            Assert.Equal(2, active.Count);
            Assert.Contains(active, entry => entry.UserId == humanId && !entry.IsBot && entry.JoinedAt == joinedAt);
            Assert.Contains(active, entry => entry.UserId == botId && entry.IsBot);

            await using var sql = await dataSource.OpenConnectionAsync();
            await using (var grants = new NpgsqlCommand(
                "INSERT INTO role_grant(clan_id, role_id, user_id) VALUES (@clan, 7, @human), (@clan, 7, @bot);",
                sql))
            {
                grants.Parameters.AddWithValue("clan", clanId);
                grants.Parameters.AddWithValue("human", humanId);
                grants.Parameters.AddWithValue("bot", botId);
                await grants.ExecuteNonQueryAsync();
            }

            await repository.RecordMembersLeftAsync(clanId, [humanId], joinedAt.AddDays(1), CancellationToken.None);
            Assert.False(await repository.IsActiveMemberAsync(clanId, humanId, CancellationToken.None));
            await using (var granted = new NpgsqlCommand(
                "SELECT array_agg(user_id ORDER BY user_id) FROM role_grant WHERE clan_id = @clan;",
                sql))
            {
                granted.Parameters.AddWithValue("clan", clanId);
                Assert.Equal(new[] { botId }, (long[])(await granted.ExecuteScalarAsync())!);
            }

            Assert.Null(await repository.FindByHandleAsync(clanId, "human_user", CancellationToken.None));
            Assert.DoesNotContain(await repository.ListActiveMembersWithJoinTimeAsync(clanId, CancellationToken.None), entry => entry.UserId == humanId);

            await repository.UpsertAsync(clanId, humanId, "Human Nick", "Human Display", "human_user", "https://cdn.example/human.png", joinedAt.AddHours(12), CancellationToken.None);
            await repository.UpsertAsync(clanId, humanId, "Human Nick 2", null, null, null, null, CancellationToken.None);
            Assert.False(await repository.IsActiveMemberAsync(clanId, humanId, CancellationToken.None));
            Assert.Equal("Human Nick 2", (await repository.GetByIdAsync(clanId, humanId, CancellationToken.None))!.ClanNick);

            await repository.UpsertAsync(clanId, humanId, "Human Nick", "Human Display", "human_user", "https://cdn.example/human.png", joinedAt.AddDays(2), CancellationToken.None);
            Assert.True(await repository.IsActiveMemberAsync(clanId, humanId, CancellationToken.None));

            await repository.UpsertAsync(0, humanId, null, null, null, null, null, CancellationToken.None);
            await repository.UpsertAsync(clanId, 0, null, null, null, null, null, CancellationToken.None);
            Assert.Null(await repository.GetByIdAsync(0, humanId, CancellationToken.None));
            Assert.Null(await repository.GetByIdAsync(clanId, 0, CancellationToken.None));
            await repository.RecordMemberJoinedAsync(0, humanId, false, null, null, null, null, joinedAt, CancellationToken.None);
            await repository.RecordMemberJoinedAsync(clanId, 0, false, null, null, null, null, joinedAt, CancellationToken.None);
            await repository.RecordMembersLeftAsync(0, [humanId], joinedAt, CancellationToken.None);
            await repository.RecordMembersLeftAsync(clanId, [], joinedAt, CancellationToken.None);
            Assert.False(await repository.IsActiveMemberAsync(0, humanId, CancellationToken.None));
            Assert.False(await repository.IsActiveMemberAsync(clanId, 0, CancellationToken.None));
            Assert.Null(await repository.FindByHandleAsync(0, "human_user", CancellationToken.None));
            Assert.Null(await repository.FindByHandleAsync(clanId, "   @", CancellationToken.None));
            Assert.Null(await repository.FindByHandleAsync(clanId, null!, CancellationToken.None));
            Assert.Empty(await repository.ListByHandlesAsync(0, ["human_user"], CancellationToken.None));
            Assert.Empty(await repository.ListByHandlesAsync(clanId, [], CancellationToken.None));
            Assert.Empty(await repository.ListByHandlesAsync(clanId, [" ", "@", null!], CancellationToken.None));
            Assert.Empty(await repository.ListActiveMembersWithJoinTimeAsync(0, CancellationToken.None));
        }
        finally
        {
            await using var connection = await dataSource.OpenConnectionAsync();
            await using var command = new NpgsqlCommand("DELETE FROM clan_user_profile WHERE clan_id = @clan; DELETE FROM role_grant WHERE clan_id = @clan;", connection);
            command.Parameters.AddWithValue("clan", clanId);
            await command.ExecuteNonQueryAsync();
        }
    }
}
