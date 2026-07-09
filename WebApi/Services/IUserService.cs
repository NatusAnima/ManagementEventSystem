using WebApi.Dtos;

namespace WebApi.Services
{
    public interface IUserService
    {
        Task<List<UserDto>> GetAllUsersAsync();
        Task<List<UserScheduleDto>> GetUserScheduleAsync(int userId);
    }
}
