using DATA.Interfaces;
using DATA.Models;
using WebApi.Dtos;

namespace WebApi.Services
{
    public class SessionService : ISessionService
    {
        private readonly ISessionRepository _sessionRepository;
        private readonly IUserRepository _userRepository;

        public SessionService(ISessionRepository sessionRepository, IUserRepository userRepository)
        {
            _sessionRepository = sessionRepository;
            _userRepository = userRepository;
        }

        public async Task RegisterUserAsync(int sessionId, int userId)
        {
            var session = await _sessionRepository.GetSessionByIdAsync(sessionId)
                ?? throw new KeyNotFoundException($"Session with id {sessionId} was not found.");

            var user = await _userRepository.GetUserByIdAsync(userId)
                ?? throw new KeyNotFoundException($"User with id {userId} was not found.");

            // Rule 1: no duplicate registration to the same session.
            if (await _sessionRepository.IsUserRegisteredAsync(sessionId, userId))
                throw new Exception(
                    $"User '{user.FullName}' is already registered to session '{session.Title}'.");

            // Rule 2: no overlap with any session the user is already registered to.
            var registeredSessions = await _sessionRepository.GetUserRegisteredSessionsAsync(userId);
            var overlapping = registeredSessions
                .FirstOrDefault(s => session.StartTime < s.EndTime && session.EndTime > s.StartTime);
            if (overlapping != null)
                throw new Exception(
                    $"Registration rejected: session '{session.Title}' " +
                    $"({session.StartTime:g} - {session.EndTime:g}) overlaps with " +
                    $"'{overlapping.Title}' ({overlapping.StartTime:g} - {overlapping.EndTime:g}) " +
                    "that the user is already registered to.");

            var registration = new SessionRegistration
            {
                SessionId = sessionId,
                UserId = userId,
                RegistrationDate = DateTime.Now
            };
            await _sessionRepository.AddRegistrationAsync(registration);
        }

        public async Task<List<UserDto>> GetRegisteredUsersAsync(int sessionId)
        {
            var session = await _sessionRepository.GetSessionByIdAsync(sessionId)
                ?? throw new KeyNotFoundException($"Session with id {sessionId} was not found.");

            var users = await _sessionRepository.GetRegisteredUsersAsync(session.Id);
            return users.Select(u => new UserDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email
            }).ToList();
        }

        public async Task<SessionDto?> UpdateSessionAsync(int id, SessionUpdateDto dto)
        {
            var session = await _sessionRepository.GetSessionByIdAsync(id);
            if (session == null)
                return null;

            EventService.ValidateSessionTimes(dto.StartTime, dto.EndTime, session.Event);

            session.Title = dto.Title;
            session.Description = dto.Description;
            session.SpeakerName = dto.SpeakerName;
            session.StartTime = dto.StartTime;
            session.EndTime = dto.EndTime;
            session.RoomName = dto.RoomName;

            await _sessionRepository.SaveChangesAsync();
            return EventService.MapToSessionDto(session);
        }

        public async Task<bool> DeleteSessionAsync(int id)
        {
            var session = await _sessionRepository.GetSessionByIdAsync(id);
            if (session == null)
                return false;

            await _sessionRepository.DeleteSessionAsync(session);
            return true;
        }
    }
}
