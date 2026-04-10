namespace OT.Assessment.Data;

public interface IDatabaseInitializer
{
    Task EnsureInitializedAsync(CancellationToken cancellationToken = default);
}