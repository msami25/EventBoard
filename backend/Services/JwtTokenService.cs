using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EventBoard.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace EventBoard.Api.Services;

public interface IJwtTokenService
{
    string GenerateAccessToken(User user);
    string GenerateRefreshToken();
    DateTime GetRefreshTokenExpirationDate();
    DateTime GetAccessTokenExpirationDate();
}

public class JwtTokenService : IJwtTokenService
{
    public const string AuthenticationVersionClaim = "auth_version";
    private readonly IConfiguration _configuration;
    private readonly ILogger<JwtTokenService> _logger;

    // Short-lived access token: 15 minutes
    private const int AccessTokenExpirationMinutes = 15;

    // Long-lived refresh token: 7 days
    private const int RefreshTokenExpirationDays = 7;

    public JwtTokenService(IConfiguration configuration, ILogger<JwtTokenService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Generate short-lived access token (15 minutes)
    /// </summary>
    public string GenerateAccessToken(User user)
    {
        try
        {
            // Get JWT configuration
            var secretKey = _configuration["Jwt:SecretKey"];
            var issuer = _configuration["Jwt:Issuer"];
            var audience = _configuration["Jwt:Audience"];

            if (string.IsNullOrWhiteSpace(secretKey))
            {
                _logger.LogError("JWT secret key is not configured.");
                throw new InvalidOperationException("JWT secret key is not configured in appsettings.");
            }

            // Create signing credentials using HS256
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            // Create claims
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim(AuthenticationVersionClaim, user.AuthenticationVersion.ToString()),
                new Claim("sub", user.Id.ToString()),
                new Claim("type", "access") // Claim to identify access token
            };

            // Create JWT token with SHORT expiration (15 minutes)
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(AccessTokenExpirationMinutes),
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = credentials
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);

            _logger.LogInformation(
                "Access token generated for {Email}; expires in {ExpirationMinutes} minutes.",
                user.Email,
                AccessTokenExpirationMinutes);

            return tokenHandler.WriteToken(token);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating access token.");
            throw;
        }
    }

    /// <summary>
    /// Generate cryptographically secure refresh token (base64 encoded random bytes)
    /// </summary>
    public string GenerateRefreshToken()
    {
        try
        {
            // Generate 64 random bytes = 512 bits of entropy
            var randomBytes = new byte[64];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }

            // Convert to base64 URL-safe string
            var refreshToken = Convert.ToBase64String(randomBytes)
                .Replace("+", "-")
                .Replace("/", "_")
                .TrimEnd('=');

            _logger.LogInformation(
                "Refresh token generated with length {TokenLength}.",
                refreshToken.Length);

            return refreshToken;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating refresh token.");
            throw;
        }
    }

    /// <summary>
    /// Get refresh token expiration date
    /// </summary>
    public DateTime GetRefreshTokenExpirationDate()
    {
        return DateTime.UtcNow.AddDays(RefreshTokenExpirationDays);
    }

    /// <summary>
    /// Get access token expiration date
    /// </summary>
    public DateTime GetAccessTokenExpirationDate()
    {
        return DateTime.UtcNow.AddMinutes(AccessTokenExpirationMinutes);
    }
}

