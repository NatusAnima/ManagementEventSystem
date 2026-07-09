using DATA.Models;

namespace DATA.Interfaces
{
    public interface ISessionRepository
    {
        Task<Session?> GetSessionByIdAsync(int id);
        Task<Session> AddSessionAsync(Session newSession);
        Task SaveChangesAsync();
        Task DeleteSessionAsync(Session sessionEntity);
        Task<List<User>> GetRegisteredUsersAsync(int sessionId);
        Task<bool> IsUserRegisteredAsync(int sessionId, int userId);
        Task<List<Session>> GetUserRegisteredSessionsAsync(int userId);
        Task AddRegistrationAsync(SessionRegistration registration);
    }
}
