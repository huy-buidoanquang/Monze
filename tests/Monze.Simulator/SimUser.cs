namespace Monze.Simulator;

/// <summary>A platform account (human or bot) as Mezon reports it in profiles and member lists.</summary>
public sealed record SimUser(
    long Id,
    string Username,
    string DisplayName,
    bool IsBot,
    string Avatar)
{
    public static readonly DateTimeOffset DefaultCreatedAt = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>When the account was created; Mezon sends it as the profile's create_time_second.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DefaultCreatedAt;
}
