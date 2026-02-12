using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace PackageFeedServer.Authentication {
    public class BasicAuthService : IAuthService {
        private readonly AuthDbContext _context;
        
        public BasicAuthService(AuthDbContext context) {
            _context = context;
        }
        
        public async Task<bool> ValidateCredentialsAsync(string username, string password) {
            var user = await GetUserByUsernameAsync(username);
            
            if (user == null) {
                return false;
            }
            
            var passwordHash = HashPassword(password);
            
            if (user.PasswordHash == passwordHash) {
                user.LastLoginAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                return true;
            }
            
            return false;
        }
        
        public async Task<bool> CreateUserAsync(string username, string password) {
            var existingUser = await GetUserByUsernameAsync(username);
            
            if (existingUser != null) {
                return false; // User already exists
            }
            
            var user = new User {
                Username = username,
                PasswordHash = HashPassword(password),
                CreatedAt = DateTime.UtcNow
            };
            
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            
            return true;
        }
        
        public async Task<User?> GetUserByUsernameAsync(string username) {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Username == username);
        }
        
        private static string HashPassword(string password) {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }
    }
}
