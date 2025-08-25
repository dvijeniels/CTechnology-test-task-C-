using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using PaymentApi.Data;
using Microsoft.EntityFrameworkCore;

namespace PaymentApi.Services
{
    public class JwtTokenService
    {
        private readonly IConfiguration _config;
        private readonly AppDbContext _context;
        private readonly IBruteForceProtectionService _bruteForceProtection;

        public JwtTokenService(IConfiguration config, AppDbContext context, IBruteForceProtectionService bruteForceProtection)
        {
            _config = config;
            _context = context;
            _bruteForceProtection = bruteForceProtection;
        }

        public async Task<string?> GenerateToken(string username, string password, string ipAddress)
        {
            if (_bruteForceProtection.IsBlocked(ipAddress))
                return null;

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null || !VerifyPassword(password, user.PasswordHash))
            {
                _bruteForceProtection.RecordFailedAttempt(ipAddress);
                return null;
            }

            _bruteForceProtection.ResetAttempts(ipAddress);

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim("ip", ipAddress)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:SecretKey"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddMinutes(Convert.ToDouble(_config["Jwt:ExpiryMinutes"])),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public static string HashPassword(string password)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var hashedBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(hashedBytes);
        }

        private bool VerifyPassword(string password, string storedHash)
        {
            return HashPassword(password) == storedHash;
        }

        public async Task<bool> LogoutAsync(string token)
        {
            var authToken = await _context.AuthTokens
                .FirstOrDefaultAsync(t => t.Token == token && t.ExpiresAt > DateTime.UtcNow);

            if (authToken == null) return false;

            authToken.ExpiresAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return true;
        }
    }
}