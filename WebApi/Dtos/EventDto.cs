namespace WebApi.Dtos
{
    /// <summary>
    /// Event returned to the client, including its sessions.
    /// </summary>
    public class EventDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public string? Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Location { get; set; } = null!;
        public string EventType { get; set; } = null!;
        public List<SessionDto> Sessions { get; set; } = new();
    }
}
