using WebApi.Dtos;

namespace WebApi.Services
{
    public interface IWeatherService
    {
        Task<WeatherDto> GetEventWeatherAsync(int eventId);
    }
}
