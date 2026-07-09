namespace WebApi.Dtos
{
    /// <summary>
    /// Data sent by the client to update an existing event.
    /// </summary>
    public class EventUpdateDto
    {
        public string Title { get; set; } = null!;
        public string? Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Location { get; set; } = null!;
        public string EventType { get; set; } = null!;
    }
}
