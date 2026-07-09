using DATA.Models;

namespace DATA.Interfaces
{
    public interface IEventRepository
    {
        Task<List<Event>> GetAllEventsAsync();
        Task<Event?> GetEventByIdAsync(int id);
        Task<Event?> GetEventWithSessionsAsync(int id);
        Task<List<Event>> GetEventsWithRegistrationsAsync();
        Task<Event> AddEventAsync(Event newEvent);
        Task SaveChangesAsync();
        Task DeleteEventAsync(Event eventEntity);
    }
}
