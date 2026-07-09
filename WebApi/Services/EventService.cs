using DATA.Interfaces;
using DATA.Models;
using WebApi.Dtos;

namespace WebApi.Services
{
    public class EventService : IEventService
    {
        private readonly IEventRepository _eventRepository;
        private readonly ISessionRepository _sessionRepository;

        public EventService(IEventRepository eventRepository, ISessionRepository sessionRepository)
        {
            _eventRepository = eventRepository;
            _sessionRepository = sessionRepository;
        }

        public async Task<EventDto> CreateEventAsync(EventCreateDto dto)
        {
            ValidateEventDates(dto.StartDate, dto.EndDate);

            var newEvent = new Event
            {
                Title = dto.Title,
                Description = dto.Description,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Location = dto.Location,
                EventType = dto.EventType
            };

            var created = await _eventRepository.AddEventAsync(newEvent);
            return MapToEventDto(created);
        }

        public async Task<EventDto?> GetEventByIdAsync(int id)
        {
            var eventEntity = await _eventRepository.GetEventWithSessionsAsync(id);
            if (eventEntity == null)
                return null;

            return MapToEventDto(eventEntity);
        }

        public async Task<EventDto?> UpdateEventAsync(int id, EventUpdateDto dto)
        {
            ValidateEventDates(dto.StartDate, dto.EndDate);

            var eventEntity = await _eventRepository.GetEventWithSessionsAsync(id);
            if (eventEntity == null)
                return null;

            var sessionOutsideRange = eventEntity.Sessions
                .FirstOrDefault(s => s.StartTime < dto.StartDate || s.EndTime > dto.EndDate);
            if (sessionOutsideRange != null)
                throw new Exception(
                    $"Cannot update event dates: session '{sessionOutsideRange.Title}' " +
                    $"({sessionOutsideRange.StartTime:g} - {sessionOutsideRange.EndTime:g}) " +
                    "would fall outside the new event date range.");

            eventEntity.Title = dto.Title;
            eventEntity.Description = dto.Description;
            eventEntity.StartDate = dto.StartDate;
            eventEntity.EndDate = dto.EndDate;
            eventEntity.Location = dto.Location;
            eventEntity.EventType = dto.EventType;

            await _eventRepository.SaveChangesAsync();
            return MapToEventDto(eventEntity);
        }

        public async Task<bool> DeleteEventAsync(int id)
        {
            var eventEntity = await _eventRepository.GetEventByIdAsync(id);
            if (eventEntity == null)
                return false;

            // Deleting an event cascades to its sessions and their registrations (FK ON DELETE CASCADE).
            await _eventRepository.DeleteEventAsync(eventEntity);
            return true;
        }

        public async Task<List<EventDto>> GetScheduleAsync()
        {
            var events = await _eventRepository.GetAllEventsAsync();
            return events.Select(MapToEventDto).ToList();
        }

        public async Task<SessionDto> AddSessionToEventAsync(int eventId, SessionCreateDto dto)
        {
            var eventEntity = await _eventRepository.GetEventByIdAsync(eventId)
                ?? throw new KeyNotFoundException($"Event with id {eventId} was not found.");

            ValidateSessionTimes(dto.StartTime, dto.EndTime, eventEntity);

            var newSession = new Session
            {
                EventId = eventId,
                Title = dto.Title,
                Description = dto.Description,
                SpeakerName = dto.SpeakerName,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                RoomName = dto.RoomName
            };

            var created = await _sessionRepository.AddSessionAsync(newSession);
            return MapToSessionDto(created);
        }

        private static void ValidateEventDates(DateTime startDate, DateTime endDate)
        {
            if (startDate >= endDate)
                throw new Exception("Event start date must be earlier than its end date.");
        }

        internal static void ValidateSessionTimes(DateTime startTime, DateTime endTime, Event eventEntity)
        {
            if (startTime >= endTime)
                throw new Exception("Session start time must be earlier than its end time.");

            if (startTime < eventEntity.StartDate || endTime > eventEntity.EndDate)
                throw new Exception(
                    $"Session times must be within the event date range " +
                    $"({eventEntity.StartDate:g} - {eventEntity.EndDate:g}).");
        }

        internal static EventDto MapToEventDto(Event eventEntity)
        {
            return new EventDto
            {
                Id = eventEntity.Id,
                Title = eventEntity.Title,
                Description = eventEntity.Description,
                StartDate = eventEntity.StartDate,
                EndDate = eventEntity.EndDate,
                Location = eventEntity.Location,
                EventType = eventEntity.EventType,
                Sessions = eventEntity.Sessions
                    .OrderBy(s => s.StartTime)
                    .Select(MapToSessionDto)
                    .ToList()
            };
        }

        internal static SessionDto MapToSessionDto(Session sessionEntity)
        {
            return new SessionDto
            {
                Id = sessionEntity.Id,
                EventId = sessionEntity.EventId,
                Title = sessionEntity.Title,
                Description = sessionEntity.Description,
                SpeakerName = sessionEntity.SpeakerName,
                StartTime = sessionEntity.StartTime,
                EndTime = sessionEntity.EndTime,
                RoomName = sessionEntity.RoomName
            };
        }
    }
}
