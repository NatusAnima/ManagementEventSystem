using DATA.Interfaces;
using DATA.Models;
using Microsoft.EntityFrameworkCore;

namespace DATA.Repositories
{
    public class SessionRepository : ISessionRepository
    {
        private readonly EventSystemContext _context;

        public SessionRepository(EventSystemContext context)
        {
            _context = context;
        }

        public async Task<Session?> GetSessionByIdAsync(int id)
        {
            return await _context.Sessions
                .Include(s => s.Event)
                .SingleOrDefaultAsync(s => s.Id == id);
        }

        public async Task<Session> AddSessionAsync(Session newSession)
        {
            _context.Sessions.Add(newSession);
            await _context.SaveChangesAsync();
            return newSession;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task DeleteSessionAsync(Session sessionEntity)
        {
            _context.Sessions.Remove(sessionEntity);
            await _context.SaveChangesAsync();
        }

        public async Task<List<User>> GetRegisteredUsersAsync(int sessionId)
        {
            return await _context.SessionRegistrations
                .Where(r => r.SessionId == sessionId)
                .Select(r => r.User)
                .ToListAsync();
        }

        public async Task<bool> IsUserRegisteredAsync(int sessionId, int userId)
        {
            return await _context.SessionRegistrations
                .AnyAsync(r => r.SessionId == sessionId && r.UserId == userId);
        }

        public async Task<List<Session>> GetUserRegisteredSessionsAsync(int userId)
        {
            return await _context.SessionRegistrations
                .Where(r => r.UserId == userId)
                .Include(r => r.Session)
                .ThenInclude(s => s.Event)
                .Select(r => r.Session)
                .ToListAsync();
        }

        public async Task AddRegistrationAsync(SessionRegistration registration)
        {
            _context.SessionRegistrations.Add(registration);
            await _context.SaveChangesAsync();
        }
    }
}
