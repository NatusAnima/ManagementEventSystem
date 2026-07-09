namespace WebApi.Dtos
{
    /// <summary>
    /// Number of events starting in a given year and month.
    /// </summary>
    public class MonthlyEventsDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int EventCount { get; set; }
    }
}
