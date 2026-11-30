using Monze.Domain;

namespace Monze.Application;

public sealed record RoleDashboardRule(
    long RoleId,
    RoleRuleKind Kind,
    string RoleLabel,
    string? ConditionValue);

public sealed record RoleDashboardSummary(
    bool Enabled,
    IReadOnlyList<RoleDashboardRule> Rules);
