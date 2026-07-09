using DATA.Interfaces;
using WebApi.Dtos;

namespace WebApi.Services
{
    public class StatsService : IStatsService
    {
        private readonly IEventRepository _eventRepository;
        private readonly IUserRepository _userRepository;

        public StatsService(IEventRepository eventRepository, IUserRepository userRepository)
        {
            _eventRepository = eventRepository;
            _userRepository = userRepository;
        }

        public async Task<StatsDto> GetStatsAsync()
        {
            var events = await _eventRepository.GetEventsWithRegistrationsAsync();
            var users = await _userRepository.GetAllUsersAsync();

            var sessions = events.SelectMany(e => e.Sessions).ToList();
            int totalRegistrations = sessions.Sum(s => s.SessionRegistrations.Count);

            var eventsPerMonth = events
                .GroupBy(e => new { e.StartDate.Year, e.StartDate.Month })
                .OrderBy(g => g.Key.Year)
                .ThenBy(g => g.Key.Month)
                .Select(g => new MonthlyEventsDto
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    EventCount = g.Count()
                }).ToList();

            return new StatsDto
            {
                TotalEvents = events.Count,
                TotalSessions = sessions.Count,
                TotalUsers = users.Count,
                TotalRegistrations = totalRegistrations,
                AvgParticipantsPerSession = sessions.Count == 0
                    ? 0
                    : Math.Round((double)totalRegistrations / sessions.Count, 2),
                EventsPerMonth = eventsPerMonth
            };
        }
    }
}
