using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace JWTTest.Repo
{
    public class JWTServiceRepo
    {
        private readonly string secretKey = "your-super-secret-key-with-at-least-32-characters-long!";

        public string GenerateToken(string username, int age)
        {
            var claims = new[]
            {
            new Claim(ClaimTypes.Name, username),
            new Claim("UserAge", age.ToString()),
            new Claim(ClaimTypes.Role, "User")
        };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: "vijay kumar",
                audience: "Web User Authen",
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),  // Use UtcNow instead of Now
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public (string username, int age)? ReadToken(string token)
        {
            try
            {
                var handler = new JwtSecurityTokenHandler();

                // First, just read the token without validation to see the claims
                if (handler.CanReadToken(token))
                {
                    var jsonToken = handler.ReadJwtToken(token);

                    var username = jsonToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;
                    var ageStr = jsonToken.Claims.FirstOrDefault(c => c.Type == "UserAge")?.Value;

                    if (username != null && ageStr != null && int.TryParse(ageStr, out int age))
                    {
                        return (username, age);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading token: {ex.Message}");
            }
            return null;
        }

        public bool ValidateToken(string token)
        {
            if (string.IsNullOrEmpty(token))
                return false;

            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.UTF8.GetBytes(secretKey);

                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,  // Set to false for simplicity
                    ValidateAudience = false, // Set to false for simplicity
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(5) // Allow 5 minutes clock skew
                }, out SecurityToken validatedToken);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Token validation failed: {ex.Message}");
                return false;
            }
        }
    }
}
