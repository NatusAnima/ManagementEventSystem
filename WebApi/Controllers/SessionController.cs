using Microsoft.AspNetCore.Mvc;
using WebApi.Dtos;
using WebApi.Services;

namespace WebApi.Controllers
{
    /// <summary>
    /// Manages sessions: user registration, registered users list, update and delete.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class SessionController : ControllerBase
    {
        private readonly ISessionService _sessionService;
        private readonly ILogger<SessionController> _logger;

        public SessionController(ISessionService sessionService, ILogger<SessionController> logger)
        {
            _sessionService = sessionService;
            _logger = logger;
        }

        /// <summary>
        /// Registers a user to a session. Rejected (400) if the user is already registered
        /// or the session overlaps another session the user is registered to.
        /// </summary>
        [HttpPost]
        [Route("{sessionId:int}/register")]
        public async Task<ActionResult<string>> RegisterUser(int sessionId, [FromBody] RegistrationRequestDto registration)
        {
            try
            {
                await _sessionService.RegisterUserAsync(sessionId, registration.UserId);
                _logger.LogInformation("User {UserId} registered to session {SessionId}",
                    registration.UserId, sessionId);
                return Ok($"User {registration.UserId} registered to session {sessionId} successfully.");
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning("Registration failed: {Message}", ex.Message);
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering user {UserId} to session {SessionId}",
                    registration.UserId, sessionId);
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Returns the users (names and emails) registered to a session.</summary>
        [HttpGet]
        [Route("{sessionId:int}/user")]
        public async Task<ActionResult<List<UserDto>>> GetRegisteredUsers(int sessionId)
        {
            try
            {
                var users = await _sessionService.GetRegisteredUsersAsync(sessionId);
                return Ok(users);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning("Registered users request failed: {Message}", ex.Message);
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching users for session {SessionId}", sessionId);
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Updates a session. Times must stay inside the parent event's date range.</summary>
        [HttpPut]
        [Route("{id:int}")]
        public async Task<ActionResult<SessionDto>> UpdateSession(int id, [FromBody] SessionUpdateDto updatedSession)
        {
            try
            {
                var sessionDto = await _sessionService.UpdateSessionAsync(id, updatedSession);
                if (sessionDto == null)
                    return NotFound($"Session with id {id} was not found.");
                _logger.LogInformation("Session {SessionId} updated", id);
                return Ok(sessionDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating session {SessionId}", id);
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Deletes a session and its registrations.</summary>
        [HttpDelete]
        [Route("{id:int}")]
        public async Task<ActionResult<string>> DeleteSession(int id)
        {
            try
            {
                bool deleted = await _sessionService.DeleteSessionAsync(id);
                if (!deleted)
                    return NotFound($"Session with id {id} was not found.");
                _logger.LogInformation("Session {SessionId} deleted", id);
                return Ok($"Session {id} was deleted.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting session {SessionId}", id);
                return BadRequest(ex.Message);
            }
        }
    }
}
