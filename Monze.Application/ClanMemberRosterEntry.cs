namespace Monze.Application;

public sealed record ClanMemberRosterEntry(
    long UserId,
    bool IsBot,
    DateTimeOffset JoinedAt);
