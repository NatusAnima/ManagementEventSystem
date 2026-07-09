using WebApi.Dtos;

namespace WebApi.Services
{
    public interface ISessionService
    {
        Task RegisterUserAsync(int sessionId, int userId);
        Task<List<UserDto>> GetRegisteredUsersAsync(int sessionId);
        Task<SessionDto?> UpdateSessionAsync(int id, SessionUpdateDto dto);
        Task<bool> DeleteSessionAsync(int id);
    }
}
