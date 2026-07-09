using WebApi.Dtos;

namespace WebApi.Services
{
    public interface IEventService
    {
        Task<EventDto> CreateEventAsync(EventCreateDto dto);
        Task<EventDto?> GetEventByIdAsync(int id);
        Task<EventDto?> UpdateEventAsync(int id, EventUpdateDto dto);
        Task<bool> DeleteEventAsync(int id);
        Task<List<EventDto>> GetScheduleAsync();
        Task<SessionDto> AddSessionToEventAsync(int eventId, SessionCreateDto dto);
    }
}
