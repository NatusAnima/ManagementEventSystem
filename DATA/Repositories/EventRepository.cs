using DATA.Interfaces;
using DATA.Models;
using Microsoft.EntityFrameworkCore;

namespace DATA.Repositories
{
    public class EventRepository : IEventRepository
    {
        private readonly EventSystemContext _context;

        public EventRepository(EventSystemContext context)
        {
            _context = context;
        }

        public async Task<List<Event>> GetAllEventsAsync()
        {
            return await _context.Events
                .Include(e => e.Sessions)
                .OrderBy(e => e.StartDate)
                .ToListAsync();
        }

        public async Task<Event?> GetEventByIdAsync(int id)
        {
            return await _context.Events.SingleOrDefaultAsync(e => e.Id == id);
        }

        public async Task<Event?> GetEventWithSessionsAsync(int id)
        {
            return await _context.Events
                .Include(e => e.Sessions)
                .SingleOrDefaultAsync(e => e.Id == id);
        }

        public async Task<List<Event>> GetEventsWithRegistrationsAsync()
        {
            return await _context.Events
                .Include(e => e.Sessions)
                .ThenInclude(s => s.SessionRegistrations)
                .ToListAsync();
        }

        public async Task<Event> AddEventAsync(Event newEvent)
        {
            _context.Events.Add(newEvent);
            await _context.SaveChangesAsync();
            return newEvent;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task DeleteEventAsync(Event eventEntity)
        {
            _context.Events.Remove(eventEntity);
            await _context.SaveChangesAsync();
        }
    }
}
