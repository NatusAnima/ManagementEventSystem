namespace WebApi.Dtos
{
    /// <summary>
    /// Data sent by the client to add a session to an event.
    /// The target event id comes from the route.
    /// </summary>
    public class SessionCreateDto
    {
        public string Title { get; set; } = null!;
        public string? Description { get; set; }
        public string? SpeakerName { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string? RoomName { get; set; }
    }
}
