namespace OT.Assessment.Data.Models;

public sealed class TopSpenderSummary
{
    public required Guid AccountId { get; init; }

    public required string Username { get; init; }

    public required decimal TotalAmountSpend { get; init; }
}