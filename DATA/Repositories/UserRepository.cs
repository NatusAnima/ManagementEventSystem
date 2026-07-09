using DATA.Interfaces;
using DATA.Models;
using Microsoft.EntityFrameworkCore;

namespace DATA.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly EventSystemContext _context;

        public UserRepository(EventSystemContext context)
        {
            _context = context;
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            return await _context.Users
                .OrderBy(u => u.FullName)
                .ToListAsync();
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            return await _context.Users.SingleOrDefaultAsync(u => u.Id == id);
        }
    }
}
