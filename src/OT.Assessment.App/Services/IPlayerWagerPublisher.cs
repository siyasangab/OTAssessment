
using OT.Assessment.Common.Contracts;

namespace OT.Assessment.App.Services;

public interface IPlayerWagerPublisher
{
    Task PublishAsync(CasinoWager request, CancellationToken cancellationToken = default);
}