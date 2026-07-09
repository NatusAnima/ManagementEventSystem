namespace WebApi.Dtos
{
    /// <summary>
    /// One registered session in a user's personal schedule,
    /// including details of the parent event.
    /// </summary>
    public class UserScheduleDto
    {
        public int SessionId { get; set; }
        public string SessionTitle { get; set; } = null!;
        public string? SpeakerName { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string? RoomName { get; set; }
        public int EventId { get; set; }
        public string EventTitle { get; set; } = null!;
        public string EventLocation { get; set; } = null!;
    }
}
