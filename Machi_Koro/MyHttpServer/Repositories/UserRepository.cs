using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MiniHttpServer.ORM;
using MyHttpServer.Models;

namespace MyHttpServer.Repositories
{
    public class UserRepository : BaseRepository<User>
    {
        protected override string TableName => "users";

        public UserRepository(IOrmContext db) : base(db) { }

        public async Task<User?> GetByUsernameAsync(string username)
        {
            var users = await GetAllAsync();
            return users.FirstOrDefault(u => u.username.Equals(username, StringComparison.OrdinalIgnoreCase));
        }
        public async Task<User?> GetByEmailAsync(string email)
        {
            var users = await GetAllAsync();
            return users.FirstOrDefault(u => u.email.Equals(email, StringComparison.OrdinalIgnoreCase));
        }
    }
}
