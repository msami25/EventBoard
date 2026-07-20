using BCrypt.Net;
using EventBoard.Api.Models;
using EventBoard.Api.Repositories;

namespace EventBoard.Api.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRevokedAccessTokenRepository _revokedAccessTokenRepository;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IJwtTokenService jwtTokenService,
        IRevokedAccessTokenRepository revokedAccessTokenRepository,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _jwtTokenService = jwtTokenService;
        _revokedAccessTokenRepository = revokedAccessTokenRepository;
        _logger = logger;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        try
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(request.UserName) ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Username, email, and password are required."
                };
            }

            // Check if email already exists
            if (await _userRepository.UserExistsAsync(request.Email))
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Email already registered."
                };
            }

            // Hash password with BCrypt
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

            // Create new user
            var user = new User
            {
                Id = Guid.NewGuid(),
                UserName = request.UserName.Trim(),
                Email = request.Email,
                PasswordHash = passwordHash,
                Role = "User"
            };

            // Save user to database
            await _userRepository.AddUserAsync(user);

            // Generate access token (short-lived, 15 minutes)
            string accessToken = _jwtTokenService.GenerateAccessToken(user);

            // Generate refresh token (long-lived, 7 days)
            string refreshTokenString = _jwtTokenService.GenerateRefreshToken();
            var refreshToken = new RefreshToken
            {
                UserId = user.Id,
                Token = refreshTokenString,
                ExpiresAt = _jwtTokenService.GetRefreshTokenExpirationDate()
            };

            await _refreshTokenRepository.AddRefreshTokenAsync(refreshToken);

            _logger.LogInformation("User registered successfully for {Email}.", user.Email);

            return new AuthResponse
            {
                Success = true,
                Message = "User registered successfully.",
                AccessToken = accessToken,
                RefreshToken = refreshTokenString,
                User = new UserDto
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    Email = user.Email,
                    Role = user.Role
                },
                AccessTokenExpiration = _jwtTokenService.GetAccessTokenExpirationDate(),
                RefreshTokenExpiration = refreshToken.ExpiresAt
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during registration.");
            return new AuthResponse
            {
                Success = false,
                Message = "An error occurred during registration."
            };
        }
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        try
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Email and password are required."
                };
            }

            // Find user by email
            var user = await _userRepository.GetByEmailAsync(request.Email);

            if (user == null)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Invalid email or password."
                };
            }

            if (user.IsDisabled)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "This account is disabled."
                };
            }

            // Verify password
            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Invalid email or password."
                };
            }

            // Generate access token (short-lived, 15 minutes)
            string accessToken = _jwtTokenService.GenerateAccessToken(user);

            // Generate refresh token (long-lived, 7 days)
            string refreshTokenString = _jwtTokenService.GenerateRefreshToken();
            var refreshToken = new RefreshToken
            {
                UserId = user.Id,
                Token = refreshTokenString,
                ExpiresAt = _jwtTokenService.GetRefreshTokenExpirationDate()
            };

            await _refreshTokenRepository.AddRefreshTokenAsync(refreshToken);

            _logger.LogInformation("User logged in successfully for {Email}.", user.Email);

            return new AuthResponse
            {
                Success = true,
                Message = "Login successful.",
                AccessToken = accessToken,
                RefreshToken = refreshTokenString,
                User = new UserDto
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    Email = user.Email,
                    Role = user.Role
                },
                AccessTokenExpiration = _jwtTokenService.GetAccessTokenExpirationDate(),
                RefreshTokenExpiration = refreshToken.ExpiresAt
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login.");
            return new AuthResponse
            {
                Success = false,
                Message = "An error occurred during login."
            };
        }
    }

    public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Refresh token is required."
                };
            }

            // Retrieve refresh token from repository
            var storedToken = await _refreshTokenRepository.GetRefreshTokenByTokenAsync(request.RefreshToken);

            if (storedToken == null || !storedToken.IsValid)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Invalid or expired refresh token."
                };
            }

            // Get user
            var user = await _userRepository.GetByIdAsync(storedToken.UserId);
            if (user == null)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "User not found."
                };
            }

            if (user.IsDisabled)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Invalid or expired refresh token."
                };
            }

            // Generate new access token
            string newAccessToken = _jwtTokenService.GenerateAccessToken(user);

            // Optionally rotate refresh token: revoke old one and issue new one
            storedToken.RevokedAt = DateTime.UtcNow;
            storedToken.RevokeReason = "Token rotated";
            await _refreshTokenRepository.UpdateRefreshTokenAsync(storedToken);

            string newRefreshTokenString = _jwtTokenService.GenerateRefreshToken();
            var newRefreshToken = new RefreshToken
            {
                UserId = user.Id,
                Token = newRefreshTokenString,
                ExpiresAt = _jwtTokenService.GetRefreshTokenExpirationDate()
            };
            await _refreshTokenRepository.AddRefreshTokenAsync(newRefreshToken);

            _logger.LogInformation("Tokens refreshed for {Email}.", user.Email);

            return new AuthResponse
            {
                Success = true,
                Message = "Tokens refreshed successfully.",
                AccessToken = newAccessToken,
                RefreshToken = newRefreshTokenString,
                User = new UserDto
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    Email = user.Email,
                    Role = user.Role
                },
                AccessTokenExpiration = _jwtTokenService.GetAccessTokenExpirationDate(),
                RefreshTokenExpiration = newRefreshToken.ExpiresAt
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing tokens.");
            return new AuthResponse
            {
                Success = false,
                Message = "An error occurred while refreshing tokens."
            };
        }
    }

    public async Task<LogoutResponse> LogoutAsync(
        string jwtId,
        DateTime accessTokenExpiresAt,
        string? refreshToken,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(jwtId))
            {
                return new LogoutResponse
                {
                    Success = false,
                    Message = "The access token identity is invalid."
                };
            }

            await _revokedAccessTokenRepository.RevokeAsync(
                jwtId,
                accessTokenExpiresAt,
                cancellationToken);
            await _refreshTokenRepository.RevokeByTokenAsync(
                refreshToken ?? string.Empty,
                "User logout",
                cancellationToken);

            _logger.LogInformation("User logged out and active credentials were revoked.");

            return new LogoutResponse
            {
                Success = true,
                Message = "Logged out successfully."
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during logout.");
            return new LogoutResponse
            {
                Success = false,
                Message = "An error occurred during logout."
            };
        }
    }
}

