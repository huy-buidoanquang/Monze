namespace Monze.Application;

public sealed record SetupDelegateEntry(
    long UserId,
    string Label);

public sealed record SetupDashboardSummary(
    IReadOnlyList<SetupDelegateEntry> Delegates);
