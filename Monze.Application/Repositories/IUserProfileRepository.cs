namespace Monze.Application;

public interface IUserProfileRepository
{
    Task UpsertAsync(
        long clanId,
        long userId,
        string? clanNick,
        string? displayName,
        string? username,
        string? avatarUrl,
        DateTimeOffset? seenAt,
        CancellationToken cancellationToken);

    Task<UserProfileSnapshot?> GetByIdAsync(
        long clanId,
        long userId,
        CancellationToken cancellationToken);

    Task RecordMemberJoinedAsync(
        long clanId,
        long userId,
        bool isBot,
        string? clanNick,
        string? displayName,
        string? username,
        string? avatarUrl,
        DateTimeOffset joinedAt,
        CancellationToken cancellationToken);

    Task RecordMembersLeftAsync(
        long clanId,
        IReadOnlyList<long> userIds,
        DateTimeOffset leftAt,
        CancellationToken cancellationToken);

    Task<bool> IsActiveMemberAsync(
        long clanId,
        long userId,
        CancellationToken cancellationToken);

    Task<UserProfileSnapshot?> FindByHandleAsync(
        long clanId,
        string handle,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<UserProfileSnapshot>> ListByHandlesAsync(
        long clanId,
        IReadOnlyList<string> handles,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ClanMemberRosterEntry>> ListActiveMembersWithJoinTimeAsync(
        long clanId,
        CancellationToken cancellationToken);
}
