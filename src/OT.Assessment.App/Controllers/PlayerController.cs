using Microsoft.AspNetCore.Mvc;
using OT.Assessment.App.Services;
using OT.Assessment.Common.Contracts;
using OT.Assessment.Data.Repositories;

namespace OT.Assessment.App.Controllers
{
    [ApiController]
    [Route("api/player")]
    public class PlayerController : ControllerBase
    {
        private readonly IPlayerWagerPublisher _playerWagerPublisher;
        private readonly ICasinoWagerReadRepository _casinoWagerReadRepository;

        public PlayerController(
            IPlayerWagerPublisher playerWagerPublisher,
            ICasinoWagerReadRepository casinoWagerReadRepository)
        {
            _playerWagerPublisher = playerWagerPublisher;
            _casinoWagerReadRepository = casinoWagerReadRepository;
        }

        [HttpPost("casinowager")]
        public async Task<IActionResult> SavePlayerWager([FromBody] CasinoWager request, CancellationToken cancellationToken)
        {
            await _playerWagerPublisher.PublishAsync(request, cancellationToken);

            return Ok();
        }

        [HttpGet("{playerId:guid}/casino")]
        public async Task<IActionResult> GetPlayerCasinoWagers(
            Guid playerId,
            [FromQuery] int pageSize = 10,
            [FromQuery] int page = 1,
            CancellationToken cancellationToken = default)
        {
            var result = await _casinoWagerReadRepository.GetLatestAsync(playerId, page, pageSize, cancellationToken);
            return Ok(result);
        }

        [HttpGet("topSpenders")]
        public async Task<IActionResult> GetTopSpenders(
            [FromQuery] int count = 10,
            CancellationToken cancellationToken = default)
        {
            var result = await _casinoWagerReadRepository.GetTopSpendersAsync(count, cancellationToken);
            return Ok(result);
        }
    }
}
