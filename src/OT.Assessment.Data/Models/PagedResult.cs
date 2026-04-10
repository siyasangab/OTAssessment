namespace OT.Assessment.Data.Models;

public sealed class PagedResult<T>
{
    public required IReadOnlyCollection<T> Data { get; init; }

    public required int Page { get; init; }

    public required int PageSize { get; init; }

    public required int Total { get; init; }

    public int TotalPages => Total == 0 ? 0 : (int)Math.Ceiling((double)Total / PageSize);
}