using LoginTest.Database;
using LoginTest.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LoginTest.Repos
{
    public interface IAuthService
    {
        Task<LoginResult> LoginAsync(string username, string password, bool rememberMe);
        Task LogoutAsync();
        Task<bool> RegisterAsync(RegisterModel model);
        Task<User?> GetCurrentUserAsync();
        Task<bool> IsUserInRoleAsync(string role);
        Task<List<string>> GetUserRolesAsync();
        Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword);
    }
    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<AuthService> _logger;
        public AuthService(
           ApplicationDbContext context,
           IHttpContextAccessor httpContextAccessor,
           ILogger<AuthService> logger)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }
        public async Task<LoginResult> LoginAsync(string username, string password, bool rememberMe)
        {
            try
            {
                // Find user by username or email
                var user = await _context.Users
                    .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                    .FirstOrDefaultAsync(u => u.Username == username || u.Email == username );

                if (user == null)
                {
                    return new LoginResult { Success = false, Message = "Invalid username or password" };
                }

                if (!user.IsActive)
                {
                    return new LoginResult { Success = false, Message = "Your account is deactivated" };
                }

                // Verify password using BCrypt
                //if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
                //{
                //    return new LoginResult { Success = false, Message = "Invalid username or password" };
                //}

                // Update last login time
                user.LastLoginAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                // Create claims
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.Username),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim("FirstName", user.FirstName ?? ""),
                    new Claim("LastName", user.LastName ?? "")
                };

                // Add roles as claims
                foreach (var userRole in user.UserRoles)
                {
                    claims.Add(new Claim(ClaimTypes.Role, userRole.Role.RoleName));
                }

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = rememberMe,
                    ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(7) : DateTimeOffset.UtcNow.AddHours(8)
                };

                var httpContext = _httpContextAccessor.HttpContext;
                if (httpContext != null)
                {
                    await httpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(claimsIdentity),
                        authProperties);
                }

                _logger.LogInformation($"User {user.Username} logged in successfully");

                return new LoginResult
                {
                    Success = true,
                    Message = "Login successful",
                    User = user
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login");
                return new LoginResult { Success = false, Message = "An error occurred during login" };
            }
        }


        public async Task LogoutAsync()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext != null)
            {
                await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        }

        public async Task<bool> RegisterAsync(RegisterModel model)
        {
            try
            {
                // Check if username exists
                if (await _context.Users.AnyAsync(u => u.Username == model.Username))
                {
                    return false;
                }

                // Check if email exists
                if (await _context.Users.AnyAsync(u => u.Email == model.Email))
                {
                    return false;
                }

                // Create new user
                var user = new User
                {
                    Username = model.Username,
                    Email = model.Email,
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                   // PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                   PasswordHash=model.Password,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // Assign default "User" role
                var defaultRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == "User");
                if (defaultRole != null)
                {
                    _context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = defaultRole.Id });
                    await _context.SaveChangesAsync();
                }

                _logger.LogInformation($"New user registered: {user.Username}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during registration");
                return false;
            }
        }

        public async Task<User?> GetCurrentUserAsync()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null) return null;

            var userIdClaim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null) return null;

            if (!int.TryParse(userIdClaim.Value, out int userId)) return null;

            return await _context.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == userId);
        }

        public async Task<bool> IsUserInRoleAsync(string role)
        {
            var user = await GetCurrentUserAsync();
            if (user == null) return false;

            return user.UserRoles.Any(ur => ur.Role.RoleName == role);
        }

        public async Task<List<string>> GetUserRolesAsync()
        {
            var user = await GetCurrentUserAsync();
            if (user == null) return new List<string>();

            return user.UserRoles.Select(ur => ur.Role.RoleName).ToList();
        }

        public async Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return false;

            if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
                return false;

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            await _context.SaveChangesAsync();

            return true;
        }
    }
}
