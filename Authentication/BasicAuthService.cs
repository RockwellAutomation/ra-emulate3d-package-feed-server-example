//==============================================================================  
/// MIT License  
///  
/// Copyright (c) 2023 Rockwell Automation, Inc.  
///  
/// Permission is hereby granted, free of charge, to any person obtaining a copy  
/// of this software and associated documentation files (the "Software"), to deal  
/// in the Software without restriction, including without limitation the rights  
/// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell  
/// copies of the Software, and to permit persons to whom the Software is  
/// furnished to do so, subject to the following conditions:  
///  
/// The above copyright notice and this permission notice shall be included in all  
/// copies or substantial portions of the Software.  
///  
/// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR  
/// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,  
/// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE  
/// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER  
/// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,  
/// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE  
/// SOFTWARE.  
///  
//==============================================================================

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
