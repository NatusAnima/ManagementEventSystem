using Microsoft.AspNetCore.Mvc;
using WebApi.Dtos;
using WebApi.Services;

namespace WebApi.Controllers
{
    /// <summary>
    /// Manages events: CRUD, the full schedule, adding sessions and event weather.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class EventController : ControllerBase
    {
        private readonly IEventService _eventService;
        private readonly IWeatherService _weatherService;
        private readonly ILogger<EventController> _logger;

        public EventController(
            IEventService eventService,
            IWeatherService weatherService,
            ILogger<EventController> logger)
        {
            _eventService = eventService;
            _weatherService = weatherService;
            _logger = logger;
        }

        /// <summary>Creates a new event and returns it with its generated id (201).</summary>
        [HttpPost]
        public async Task<ActionResult<EventDto>> CreateEvent([FromBody] EventCreateDto newEvent)
        {
            try
            {
                var created = await _eventService.CreateEventAsync(newEvent);
                _logger.LogInformation("Event {EventId} '{Title}' created", created.Id, created.Title);
                return CreatedAtAction(nameof(GetEventById), new { id = created.Id }, created);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating event");
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Returns a single event including all of its sessions.</summary>
        [HttpGet]
        [Route("{id:int}")]
        public async Task<ActionResult<EventDto>> GetEventById(int id)
        {
            try
            {
                var eventDto = await _eventService.GetEventByIdAsync(id);
                if (eventDto == null)
                    return NotFound($"Event with id {id} was not found.");
                return Ok(eventDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching event {EventId}", id);
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Updates an existing event's details.</summary>
        [HttpPut]
        [Route("{id:int}")]
        public async Task<ActionResult<EventDto>> UpdateEvent(int id, [FromBody] EventUpdateDto updatedEvent)
        {
            try
            {
                var eventDto = await _eventService.UpdateEventAsync(id, updatedEvent);
                if (eventDto == null)
                    return NotFound($"Event with id {id} was not found.");
                _logger.LogInformation("Event {EventId} updated", id);
                return Ok(eventDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating event {EventId}", id);
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Deletes an event. Its sessions and their registrations are removed by cascade.</summary>
        [HttpDelete]
        [Route("{id:int}")]
        public async Task<ActionResult<string>> DeleteEvent(int id)
        {
            try
            {
                bool deleted = await _eventService.DeleteEventAsync(id);
                if (!deleted)
                    return NotFound($"Event with id {id} was not found.");
                _logger.LogInformation("Event {EventId} deleted (sessions cascade)", id);
                return Ok($"Event {id} and all of its sessions were deleted.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting event {EventId}", id);
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Returns all events sorted by start date.</summary>
        [HttpGet]
        [Route("schedule")]
        public async Task<ActionResult<List<EventDto>>> GetSchedule()
        {
            try
            {
                var schedule = await _eventService.GetScheduleAsync();
                return Ok(schedule);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching event schedule");
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Adds a session to an event. Session times must fit inside the event dates.</summary>
        [HttpPost]
        [Route("{eventId:int}/session")]
        public async Task<ActionResult<SessionDto>> AddSessionToEvent(int eventId, [FromBody] SessionCreateDto newSession)
        {
            try
            {
                var created = await _eventService.AddSessionToEventAsync(eventId, newSession);
                _logger.LogInformation("Session {SessionId} added to event {EventId}", created.Id, eventId);
                return CreatedAtAction(nameof(GetEventById), new { id = eventId }, created);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning("Add session failed: {Message}", ex.Message);
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding session to event {EventId}", eventId);
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Returns the weather for the event's location on its start date (cached for 5 minutes),
        /// including clothing suggestions.
        /// </summary>
        [HttpGet]
        [Route("{id:int}/weather")]
        public async Task<ActionResult<WeatherDto>> GetEventWeather(int id)
        {
            try
            {
                var weather = await _weatherService.GetEventWeatherAsync(id);
                return Ok(weather);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning("Weather request failed: {Message}", ex.Message);
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching weather for event {EventId}", id);
                return BadRequest(ex.Message);
            }
        }
    }
}
