namespace OT.Assessment.Data.Models;

public sealed class PlayerCasinoWagerSummary
{
    public required Guid WagerId { get; init; }

    public required string Game { get; init; }

    public required string Provider { get; init; }

    public required decimal Amount { get; init; }

    public required DateTime CreatedDate { get; init; }
}