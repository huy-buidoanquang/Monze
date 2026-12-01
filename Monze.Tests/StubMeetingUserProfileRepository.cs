using Monze.Application;

namespace Monze.Tests;

internal sealed class StubMeetingUserProfileRepository : IUserProfileRepository
{
    private readonly Func<long, long, UserProfileSnapshot?> _resolve;

    public StubMeetingUserProfileRepository()
        : this(static (clanId, userId) => new UserProfileSnapshot(
            clanId,
            userId,
            "Clan Nick",
            "Display",
            "username",
            null,
            DateTimeOffset.UtcNow))
    {
    }

    public StubMeetingUserProfileRepository(Func<long, long, UserProfileSnapshot?> resolve)
        => _resolve = resolve;

    public Task<UserProfileSnapshot?> GetByIdAsync(
        long clanId,
        long userId,
        CancellationToken cancellationToken)
        => Task.FromResult(_resolve(clanId, userId));

    public Task UpsertAsync(
        long clanId,
        long userId,
        string? clanNick,
        string? displayName,
        string? username,
        string? avatarUrl,
        DateTimeOffset? seenAt,
        CancellationToken cancellationToken)
        => Task.CompletedTask;

    public Task RecordMemberJoinedAsync(
        long clanId,
        long userId,
        bool isBot,
        string? clanNick,
        string? displayName,
        string? username,
        string? avatarUrl,
        DateTimeOffset joinedAt,
        CancellationToken cancellationToken)
        => Task.CompletedTask;

    public Task RecordMembersLeftAsync(
        long clanId,
        IReadOnlyList<long> userIds,
        DateTimeOffset leftAt,
        CancellationToken cancellationToken)
        => Task.CompletedTask;

    public Task<bool> IsActiveMemberAsync(long clanId, long userId, CancellationToken cancellationToken)
        => Task.FromResult(_resolve(clanId, userId) is not null);

    public Task<UserProfileSnapshot?> FindByHandleAsync(long clanId, string handle, CancellationToken cancellationToken)
        => Task.FromResult<UserProfileSnapshot?>(null);

    public Task<IReadOnlyList<UserProfileSnapshot>> ListByHandlesAsync(
        long clanId,
        IReadOnlyList<string> handles,
        CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<UserProfileSnapshot>>(Array.Empty<UserProfileSnapshot>());

    public Task<IReadOnlyList<ClanMemberRosterEntry>> ListActiveMembersWithJoinTimeAsync(
        long clanId,
        CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<ClanMemberRosterEntry>>(Array.Empty<ClanMemberRosterEntry>());
}
