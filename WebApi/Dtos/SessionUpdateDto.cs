namespace WebApi.Dtos
{
    /// <summary>
    /// Data sent by the client to update an existing session.
    /// </summary>
    public class SessionUpdateDto
    {
        public string Title { get; set; } = null!;
        public string? Description { get; set; }
        public string? SpeakerName { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string? RoomName { get; set; }
    }
}
