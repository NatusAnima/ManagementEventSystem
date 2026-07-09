namespace WebApi.Dtos
{
    /// <summary>
    /// Data sent by the client to create a new event.
    /// </summary>
    public class EventCreateDto
    {
        public string Title { get; set; } = null!;
        public string? Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Location { get; set; } = null!;
        public string EventType { get; set; } = null!;
    }
}
