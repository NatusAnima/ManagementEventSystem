namespace WebApi.Dtos
{
    /// <summary>
    /// System-wide statistics for the dashboard.
    /// </summary>
    public class StatsDto
    {
        public int TotalEvents { get; set; }
        public int TotalSessions { get; set; }
        public int TotalUsers { get; set; }
        public int TotalRegistrations { get; set; }
        public double AvgParticipantsPerSession { get; set; }
        public List<MonthlyEventsDto> EventsPerMonth { get; set; } = new();
    }
}
