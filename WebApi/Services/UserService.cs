using DATA.Interfaces;
using WebApi.Dtos;

namespace WebApi.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly ISessionRepository _sessionRepository;

        public UserService(IUserRepository userRepository, ISessionRepository sessionRepository)
        {
            _userRepository = userRepository;
            _sessionRepository = sessionRepository;
        }

        public async Task<List<UserDto>> GetAllUsersAsync()
        {
            var users = await _userRepository.GetAllUsersAsync();
            return users.Select(u => new UserDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email
            }).ToList();
        }

        public async Task<List<UserScheduleDto>> GetUserScheduleAsync(int userId)
        {
            var user = await _userRepository.GetUserByIdAsync(userId)
                ?? throw new KeyNotFoundException($"User with id {userId} was not found.");

            var sessions = await _sessionRepository.GetUserRegisteredSessionsAsync(user.Id);
            return sessions
                .OrderBy(s => s.StartTime)
                .Select(s => new UserScheduleDto
                {
                    SessionId = s.Id,
                    SessionTitle = s.Title,
                    SpeakerName = s.SpeakerName,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    RoomName = s.RoomName,
                    EventId = s.EventId,
                    EventTitle = s.Event.Title,
                    EventLocation = s.Event.Location
                }).ToList();
        }
    }
}
