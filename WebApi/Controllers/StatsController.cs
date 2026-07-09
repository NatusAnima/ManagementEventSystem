using Microsoft.AspNetCore.Mvc;
using WebApi.Dtos;
using WebApi.Services;

namespace WebApi.Controllers
{
    /// <summary>
    /// System statistics: totals, average participants and events per month.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class StatsController : ControllerBase
    {
        private readonly IStatsService _statsService;
        private readonly ILogger<StatsController> _logger;

        public StatsController(IStatsService statsService, ILogger<StatsController> logger)
        {
            _statsService = statsService;
            _logger = logger;
        }

        /// <summary>Returns event/session/user/registration totals, the average participants per session and events per month.</summary>
        [HttpGet]
        public async Task<ActionResult<StatsDto>> GetStats()
        {
            try
            {
                var stats = await _statsService.GetStatsAsync();
                return Ok(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error computing statistics");
                return BadRequest(ex.Message);
            }
        }
    }
}
