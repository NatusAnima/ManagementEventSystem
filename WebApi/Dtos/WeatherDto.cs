namespace WebApi.Dtos
{
    /// <summary>
    /// Weather for an event's location and start date, plus clothing tips.
    /// Source is "forecast" (upcoming dates), "archive" (past dates)
    /// or "unavailable" (too far in the future).
    /// </summary>
    public class WeatherDto
    {
        public int EventId { get; set; }
        public string Location { get; set; } = null!;
        public string Date { get; set; } = null!;
        public string Source { get; set; } = null!;
        public double? TemperatureMaxC { get; set; }
        public double? TemperatureMinC { get; set; }
        public double? PrecipitationMm { get; set; }
        public double? WindSpeedMaxKmh { get; set; }
        public string Summary { get; set; } = null!;
        public List<ClothingTipDto> ClothingTips { get; set; } = new();
    }
}
