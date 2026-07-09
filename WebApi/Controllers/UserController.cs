using Microsoft.AspNetCore.Mvc;
using WebApi.Dtos;
using WebApi.Services;

namespace WebApi.Controllers
{
    /// <summary>
    /// Read-only user endpoints: the user list and a user's personal schedule.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ILogger<UserController> _logger;

        public UserController(IUserService userService, ILogger<UserController> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        /// <summary>Returns all users (used by the client to pick who registers).</summary>
        [HttpGet]
        public async Task<ActionResult<List<UserDto>>> GetAllUsers()
        {
            try
            {
                var users = await _userService.GetAllUsersAsync();
                return Ok(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching users");
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Returns all sessions the user is successfully registered to.</summary>
        [HttpGet]
        [Route("{userId:int}/schedule")]
        public async Task<ActionResult<List<UserScheduleDto>>> GetUserSchedule(int userId)
        {
            try
            {
                var schedule = await _userService.GetUserScheduleAsync(userId);
                return Ok(schedule);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning("User schedule request failed: {Message}", ex.Message);
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching schedule for user {UserId}", userId);
                return BadRequest(ex.Message);
            }
        }
    }
}
