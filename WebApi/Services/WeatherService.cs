using System.Text.Json;
using DATA.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using WebApi.Dtos;

namespace WebApi.Services
{
    /// <summary>
    /// Fetches weather for an event's location and start date from the free
    /// Open-Meteo API (geocoding + forecast/archive) and caches the result
    /// in memory for 5 minutes. Also builds clothing suggestions.
    /// </summary>
    public class WeatherService : IWeatherService
    {
        private const int ForecastDaysAhead = 15;

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;
        private readonly IEventRepository _eventRepository;
        private readonly ILogger<WeatherService> _logger;

        public WeatherService(
            IHttpClientFactory httpClientFactory,
            IMemoryCache cache,
            IEventRepository eventRepository,
            ILogger<WeatherService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _cache = cache;
            _eventRepository = eventRepository;
            _logger = logger;
        }

        public async Task<WeatherDto> GetEventWeatherAsync(int eventId)
        {
            var eventEntity = await _eventRepository.GetEventByIdAsync(eventId)
                ?? throw new KeyNotFoundException($"Event with id {eventId} was not found.");

            string date = eventEntity.StartDate.ToString("yyyy-MM-dd");
            string cacheKey = $"{eventEntity.Location.ToLower()}|{date}";

            if (_cache.TryGetValue(cacheKey, out WeatherDto? cachedWeather))
            {
                _logger.LogInformation("Weather cache HIT for key {CacheKey}", cacheKey);
                return cachedWeather!;
            }

            _logger.LogInformation("Weather cache MISS for key {CacheKey} - calling Open-Meteo", cacheKey);

            var weather = await FetchWeatherAsync(eventEntity.Location, eventEntity.StartDate.Date);
            weather.EventId = eventEntity.Id;

            _cache.Set(cacheKey, weather, TimeSpan.FromMinutes(5));
            return weather;
        }

        private async Task<WeatherDto> FetchWeatherAsync(string location, DateTime date)
        {
            var weather = new WeatherDto
            {
                Location = location,
                Date = date.ToString("yyyy-MM-dd")
            };

            var coordinates = await GeocodeAsync(location);
            if (coordinates == null)
            {
                weather.Source = "unavailable";
                weather.Summary = $"Could not resolve coordinates for location '{location}'.";
                return weather;
            }

            var (latitude, longitude) = coordinates.Value;
            var today = DateTime.Today;

            if (date > today.AddDays(ForecastDaysAhead))
            {
                // Too far in the future - degrade gracefully.
                weather.Source = "unavailable";
                weather.Summary =
                    $"The event date {weather.Date} is too far in the future for a reliable forecast. " +
                    "Check again closer to the event.";
                return weather;
            }

            string date8601 = date.ToString("yyyy-MM-dd");
            string daily = "temperature_2m_max,temperature_2m_min,precipitation_sum,wind_speed_10m_max";
            string url;
            if (date < today.AddDays(-5))
            {
                // Historical weather (the archive lags a few days behind real time).
                weather.Source = "archive";
                url = $"https://archive-api.open-meteo.com/v1/archive?latitude={latitude}&longitude={longitude}" +
                      $"&start_date={date8601}&end_date={date8601}&daily={daily}&timezone=auto";
            }
            else
            {
                weather.Source = "forecast";
                url = $"https://api.open-meteo.com/v1/forecast?latitude={latitude}&longitude={longitude}" +
                      $"&start_date={date8601}&end_date={date8601}&daily={daily}&timezone=auto";
            }

            var client = _httpClientFactory.CreateClient();
            string json;
            try
            {
                json = await client.GetStringAsync(url);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Open-Meteo request failed for {Location} on {Date}", location, date8601);
                weather.Source = "unavailable";
                weather.Summary = "The weather service is temporarily unavailable. Please try again later.";
                return weather;
            }

            using var document = JsonDocument.Parse(json);
            var dailyElement = document.RootElement.GetProperty("daily");
            weather.TemperatureMaxC = ReadFirstDouble(dailyElement, "temperature_2m_max");
            weather.TemperatureMinC = ReadFirstDouble(dailyElement, "temperature_2m_min");
            weather.PrecipitationMm = ReadFirstDouble(dailyElement, "precipitation_sum");
            weather.WindSpeedMaxKmh = ReadFirstDouble(dailyElement, "wind_speed_10m_max");

            if (weather.TemperatureMaxC == null)
            {
                weather.Source = "unavailable";
                weather.Summary = $"No weather data is available yet for {weather.Date} at {location}.";
                return weather;
            }

            weather.Summary =
                $"Max {weather.TemperatureMaxC}°C, min {weather.TemperatureMinC}°C, " +
                $"precipitation {weather.PrecipitationMm ?? 0} mm, wind up to {weather.WindSpeedMaxKmh} km/h.";
            weather.ClothingTips = BuildClothingTips(
                weather.TemperatureMaxC.Value, weather.TemperatureMinC,
                weather.PrecipitationMm, weather.WindSpeedMaxKmh);
            return weather;
        }

        /// <summary>
        /// Resolves a free-text location to coordinates with the Open-Meteo geocoding API.
        /// If the full text is not found (e.g. "Expo Tel Aviv"), it retries while dropping
        /// leading words ("Tel Aviv") until a match is found.
        /// </summary>
        private async Task<(double Latitude, double Longitude)?> GeocodeAsync(string location)
        {
            var client = _httpClientFactory.CreateClient();
            var words = location.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            for (int skip = 0; skip < words.Length; skip++)
            {
                string query = string.Join(' ', words.Skip(skip));
                string url = "https://geocoding-api.open-meteo.com/v1/search?count=1&name=" +
                             Uri.EscapeDataString(query);

                try
                {
                    string json = await client.GetStringAsync(url);
                    using var document = JsonDocument.Parse(json);
                    if (document.RootElement.TryGetProperty("results", out var results) &&
                        results.GetArrayLength() > 0)
                    {
                        var first = results[0];
                        return (first.GetProperty("latitude").GetDouble(),
                                first.GetProperty("longitude").GetDouble());
                    }
                }
                catch (HttpRequestException ex)
                {
                    _logger.LogWarning(ex, "Geocoding request failed for query {Query}", query);
                }
            }

            _logger.LogWarning("Geocoding failed for location {Location}", location);
            return null;
        }

        private static double? ReadFirstDouble(JsonElement dailyElement, string propertyName)
        {
            if (!dailyElement.TryGetProperty(propertyName, out var array) ||
                array.GetArrayLength() == 0 ||
                array[0].ValueKind == JsonValueKind.Null)
                return null;

            return array[0].GetDouble();
        }

        private static List<ClothingTipDto> BuildClothingTips(
            double tempMax, double? tempMin, double? precipitation, double? windSpeed)
        {
            var tips = new List<ClothingTipDto>();

            if (tempMax >= 28)
            {
                tips.Add(MakeTip("Hot day - wear light, breathable clothing (T-shirt and shorts).", "t-shirt"));
                tips.Add(MakeTip("Strong sun expected - bring a hat and sunscreen.", "sun hat"));
            }
            else if (tempMax >= 20)
            {
                tips.Add(MakeTip("Pleasant weather - a T-shirt with light trousers works well.", "casual shirt"));
            }
            else if (tempMax >= 12)
            {
                tips.Add(MakeTip("Cool weather - bring a light jacket or hoodie.", "light jacket"));
            }
            else
            {
                tips.Add(MakeTip("Cold weather - wear a warm coat and dress in layers.", "winter coat"));
            }

            if (tempMin != null && tempMin < 12 && tempMax >= 12)
                tips.Add(MakeTip("Chilly mornings and evenings - take an extra warm layer.", "sweater"));

            if (precipitation != null && precipitation > 0.5)
                tips.Add(MakeTip("Rain expected - bring an umbrella or a raincoat.", "umbrella"));

            if (windSpeed != null && windSpeed >= 30)
                tips.Add(MakeTip("Strong winds expected - a windbreaker is recommended.", "windbreaker"));

            return tips;
        }

        private static ClothingTipDto MakeTip(string tip, string shopSearchTerm)
        {
            return new ClothingTipDto
            {
                Tip = tip,
                ShopUrl = "https://www.google.com/search?tbm=shop&q=" + Uri.EscapeDataString(shopSearchTerm)
            };
        }
    }
}
