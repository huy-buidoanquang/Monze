using Monze.Application;
using Npgsql;
using NpgsqlTypes;

namespace Monze.Infrastructure.Persistence;

public sealed class PostgresUserProfileRepository : IUserProfileRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public PostgresUserProfileRepository(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    public async Task UpsertAsync(
        long clanId,
        long userId,
        string? clanNick,
        string? displayName,
        string? username,
        string? avatarUrl,
        DateTimeOffset? seenAt,
        CancellationToken cancellationToken)
    {
        if (clanId <= 0 || userId <= 0)
        {
            return;
        }

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO clan_user_profile(
                clan_id, user_id, clan_nick, display_name, username, avatar_url, left_at, first_seen_at, version, updated_at)
            VALUES (@clan, @user, @clan_nick, @display_name, @username, @avatar, NULL, now(), 1, now())
            ON CONFLICT (clan_id, user_id) DO UPDATE
            SET clan_nick = COALESCE(NULLIF(EXCLUDED.clan_nick, ''), clan_user_profile.clan_nick),
                display_name = COALESCE(NULLIF(EXCLUDED.display_name, ''), clan_user_profile.display_name),
                username = COALESCE(NULLIF(EXCLUDED.username, ''), clan_user_profile.username),
                avatar_url = CASE WHEN @avatar IS NULL THEN clan_user_profile.avatar_url ELSE NULLIF(EXCLUDED.avatar_url, '') END,
                left_at = CASE WHEN clan_user_profile.left_at <= @seen_at THEN NULL ELSE clan_user_profile.left_at END,
                version = clan_user_profile.version + 1,
                updated_at = now()
            WHERE clan_user_profile.clan_nick IS DISTINCT FROM COALESCE(NULLIF(EXCLUDED.clan_nick, ''), clan_user_profile.clan_nick)
               OR clan_user_profile.display_name IS DISTINCT FROM COALESCE(NULLIF(EXCLUDED.display_name, ''), clan_user_profile.display_name)
               OR clan_user_profile.username IS DISTINCT FROM COALESCE(NULLIF(EXCLUDED.username, ''), clan_user_profile.username)
               OR clan_user_profile.avatar_url IS DISTINCT FROM CASE WHEN @avatar IS NULL THEN clan_user_profile.avatar_url ELSE NULLIF(EXCLUDED.avatar_url, '') END
               OR clan_user_profile.left_at <= @seen_at;
            """,
            connection);
        AddParameters(command, clanId, userId, clanNick, displayName, username, avatarUrl);
        command.Parameters.AddWithValue("seen_at", NpgsqlDbType.TimestampTz, (object?)seenAt ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<UserProfileSnapshot?> GetByIdAsync(
        long clanId,
        long userId,
        CancellationToken cancellationToken)
    {
        if (clanId <= 0 || userId <= 0)
        {
            return null;
        }

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT clan_id, user_id, clan_nick, display_name, username, avatar_url, updated_at
            FROM clan_user_profile
            WHERE clan_id = @clan AND user_id = @user;
            """,
            connection);
        command.Parameters.AddWithValue("clan", NpgsqlDbType.Bigint, clanId);
        command.Parameters.AddWithValue("user", NpgsqlDbType.Bigint, userId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? ReadSnapshot(reader)
            : null;
    }

    public async Task RecordMemberJoinedAsync(
        long clanId,
        long userId,
        bool isBot,
        string? clanNick,
        string? displayName,
        string? username,
        string? avatarUrl,
        DateTimeOffset joinedAt,
        CancellationToken cancellationToken)
    {
        if (clanId <= 0 || userId <= 0)
        {
            return;
        }

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO clan_user_profile(
                clan_id, user_id, clan_nick, display_name, username, avatar_url,
                is_bot, joined_at, left_at, first_seen_at, version, updated_at)
            VALUES (
                @clan, @user, NULLIF(@clan_nick, ''), NULLIF(@display_name, ''), NULLIF(@username, ''), NULLIF(@avatar, ''),
                @is_bot, @joined_at, NULL, now(), 1, now())
            ON CONFLICT (clan_id, user_id) DO UPDATE
            SET clan_nick = COALESCE(NULLIF(EXCLUDED.clan_nick, ''), clan_user_profile.clan_nick),
                display_name = COALESCE(NULLIF(EXCLUDED.display_name, ''), clan_user_profile.display_name),
                username = COALESCE(NULLIF(EXCLUDED.username, ''), clan_user_profile.username),
                avatar_url = COALESCE(NULLIF(EXCLUDED.avatar_url, ''), clan_user_profile.avatar_url),
                is_bot = EXCLUDED.is_bot,
                joined_at = CASE
                    WHEN clan_user_profile.left_at IS NOT NULL OR clan_user_profile.joined_at IS NULL
                    THEN EXCLUDED.joined_at
                    ELSE clan_user_profile.joined_at
                END,
                left_at = NULL,
                version = clan_user_profile.version + 1,
                updated_at = now();
            """,
            connection);
        AddParameters(command, clanId, userId, clanNick, displayName, username, avatarUrl);
        command.Parameters.AddWithValue("is_bot", NpgsqlDbType.Boolean, isBot);
        command.Parameters.AddWithValue("joined_at", NpgsqlDbType.TimestampTz, joinedAt);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RecordMembersLeftAsync(
        long clanId,
        IReadOnlyList<long> userIds,
        DateTimeOffset leftAt,
        CancellationToken cancellationToken)
    {
        if (clanId <= 0 || userIds.Count == 0)
        {
            return;
        }

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            UPDATE clan_user_profile
            SET left_at = @left_at,
                version = version + 1,
                updated_at = now()
            WHERE clan_id = @clan
              AND user_id = ANY(@users)
              AND left_at IS NULL;
            DELETE FROM role_grant
            WHERE clan_id = @clan
              AND user_id = ANY(@users);
            """,
            connection);
        command.Parameters.AddWithValue("clan", NpgsqlDbType.Bigint, clanId);
        command.Parameters.AddWithValue("users", userIds.ToArray());
        command.Parameters.AddWithValue("left_at", NpgsqlDbType.TimestampTz, leftAt);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> IsActiveMemberAsync(
        long clanId,
        long userId,
        CancellationToken cancellationToken)
    {
        if (clanId <= 0 || userId <= 0)
        {
            return false;
        }

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT EXISTS(
                SELECT 1
                FROM clan_user_profile
                WHERE clan_id = @clan
                  AND user_id = @user
                  AND left_at IS NULL
            );
            """,
            connection);
        command.Parameters.AddWithValue("clan", NpgsqlDbType.Bigint, clanId);
        command.Parameters.AddWithValue("user", NpgsqlDbType.Bigint, userId);
        return (bool)(await command.ExecuteScalarAsync(cancellationToken) ?? false);
    }

    public async Task<UserProfileSnapshot?> FindByHandleAsync(
        long clanId,
        string handle,
        CancellationToken cancellationToken)
    {
        var normalized = handle?.Trim().TrimStart('@').ToLowerInvariant();
        if (clanId <= 0 || string.IsNullOrEmpty(normalized))
        {
            return null;
        }

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT clan_id, user_id, clan_nick, display_name, username, avatar_url, updated_at
            FROM clan_user_profile
            WHERE clan_id = @clan
              AND left_at IS NULL
              AND (lower(username) = @handle OR lower(clan_nick) = @handle OR lower(display_name) = @handle)
            ORDER BY CASE
                WHEN lower(username) = @handle THEN 0
                WHEN lower(clan_nick) = @handle THEN 1
                ELSE 2
            END,
            updated_at DESC
            LIMIT 1;
            """,
            connection);
        command.Parameters.AddWithValue("clan", NpgsqlDbType.Bigint, clanId);
        command.Parameters.AddWithValue("handle", NpgsqlDbType.Text, normalized);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? ReadSnapshot(reader)
            : null;
    }

    public async Task<IReadOnlyList<UserProfileSnapshot>> ListByHandlesAsync(
        long clanId,
        IReadOnlyList<string> handles,
        CancellationToken cancellationToken)
    {
        if (clanId <= 0 || handles.Count == 0)
        {
            return Array.Empty<UserProfileSnapshot>();
        }

        var normalized = handles
            .Select(static h => h?.Trim().TrimStart('@').ToLowerInvariant())
            .Where(static h => !string.IsNullOrEmpty(h))
            .Distinct(StringComparer.Ordinal)
            .Cast<string>()
            .ToArray();
        if (normalized.Length == 0)
        {
            return Array.Empty<UserProfileSnapshot>();
        }

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT clan_id, user_id, clan_nick, display_name, username, avatar_url, updated_at
            FROM clan_user_profile
            WHERE clan_id = @clan
              AND left_at IS NULL
              AND (
                  lower(username) = ANY(@handles)
                  OR lower(clan_nick) = ANY(@handles)
                  OR lower(display_name) = ANY(@handles)
              )
            ORDER BY user_id;
            """,
            connection);
        command.Parameters.AddWithValue("clan", NpgsqlDbType.Bigint, clanId);
        command.Parameters.AddWithValue("handles", normalized);
        var results = new List<UserProfileSnapshot>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(ReadSnapshot(reader));
        }

        return results;
    }

    public async Task<IReadOnlyList<ClanMemberRosterEntry>> ListActiveMembersWithJoinTimeAsync(
        long clanId,
        CancellationToken cancellationToken)
    {
        if (clanId <= 0)
        {
            return Array.Empty<ClanMemberRosterEntry>();
        }

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT user_id, is_bot, joined_at
            FROM clan_user_profile
            WHERE clan_id = @clan
              AND left_at IS NULL
              AND joined_at IS NOT NULL
            ORDER BY user_id;
            """,
            connection);
        command.Parameters.AddWithValue("clan", NpgsqlDbType.Bigint, clanId);
        var results = new List<ClanMemberRosterEntry>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new ClanMemberRosterEntry(
                reader.GetInt64(0),
                reader.GetBoolean(1),
                reader.GetFieldValue<DateTimeOffset>(2)));
        }

        return results;
    }

    private static UserProfileSnapshot ReadSnapshot(NpgsqlDataReader reader)
        => new(
            reader.GetInt64(0),
            reader.GetInt64(1),
            ReadString(reader, 2),
            ReadString(reader, 3),
            ReadString(reader, 4),
            ReadString(reader, 5),
            reader.GetFieldValue<DateTimeOffset>(6));

    private static string? ReadString(NpgsqlDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static void AddParameters(
        NpgsqlCommand command,
        long clanId,
        long userId,
        string? clanNick,
        string? displayName,
        string? username,
        string? avatarUrl)
    {
        command.Parameters.AddWithValue("clan", NpgsqlDbType.Bigint, clanId);
        command.Parameters.AddWithValue("user", NpgsqlDbType.Bigint, userId);
        command.Parameters.AddWithValue("clan_nick", NpgsqlDbType.Text, clanNick?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("display_name", NpgsqlDbType.Text, displayName?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("username", NpgsqlDbType.Text, username?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("avatar", NpgsqlDbType.Text, (object?)avatarUrl?.Trim() ?? DBNull.Value);
    }
}
