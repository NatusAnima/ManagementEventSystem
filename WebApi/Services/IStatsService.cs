using WebApi.Dtos;

namespace WebApi.Services
{
    public interface IStatsService
    {
        Task<StatsDto> GetStatsAsync();
    }
}
