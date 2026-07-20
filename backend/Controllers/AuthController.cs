using EventBoard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace EventBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;
    private const string RefreshTokenCookieName = "refreshToken";

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Register a new user
    /// </summary>
    /// <param name="request">Registration request containing email and password</param>
    /// <returns>Auth response with token and user details</returns>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var response = await _authService.RegisterAsync(request);

        if (!response.Success)
        {
            return BadRequest(response);
        }

        // Set refresh token as HttpOnly cookie (secure, httponly, samesite)
        if (!string.IsNullOrEmpty(response.RefreshToken))
        {
            Response.Cookies.Append(
                RefreshTokenCookieName,
                response.RefreshToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = response.RefreshTokenExpiration
                });
        }

        // Return access token and user info (DO NOT include refresh token in response body)
        var clientResponse = new AuthResponse
        {
            Success = response.Success,
            Message = response.Message,
            AccessToken = response.AccessToken,
            User = response.User,
            AccessTokenExpiration = response.AccessTokenExpiration
        };

        return Ok(clientResponse);
    }

    /// <summary>
    /// Login with email and password
    /// </summary>
    /// <param name="request">Login request containing email and password</param>
    /// <returns>Auth response with token and user details</returns>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var response = await _authService.LoginAsync(request);

        if (!response.Success)
        {
            return Unauthorized(response);
        }

        // Set refresh token as HttpOnly cookie (secure, httponly, samesite)
        if (!string.IsNullOrEmpty(response.RefreshToken))
        {
            Response.Cookies.Append(
                RefreshTokenCookieName,
                response.RefreshToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = response.RefreshTokenExpiration
                });
        }

        // Return access token and user info (DO NOT include refresh token in response body)
        var clientResponse = new AuthResponse
        {
            Success = response.Success,
            Message = response.Message,
            AccessToken = response.AccessToken,
            User = response.User,
            AccessTokenExpiration = response.AccessTokenExpiration
        };

        return Ok(clientResponse);
    }

    /// <summary>
    /// Refresh access token using refresh token from httpOnly cookie
    /// </summary>
    /// <returns>New access token</returns>
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh()
    {
        // Get refresh token from httpOnly cookie
        var refreshToken = Request.Cookies[RefreshTokenCookieName];

        if (string.IsNullOrEmpty(refreshToken))
        {
            return Unauthorized(new AuthResponse
            {
                Success = false,
                Message = "Refresh token not found. Please login again."
            });
        }

        var request = new RefreshTokenRequest { RefreshToken = refreshToken };
        var response = await _authService.RefreshTokenAsync(request);

        if (!response.Success)
        {
            return Unauthorized(response);
        }

        // Update refresh token cookie with new token (token rotation)
        if (!string.IsNullOrEmpty(response.RefreshToken))
        {
            Response.Cookies.Delete(RefreshTokenCookieName);
            Response.Cookies.Append(
                RefreshTokenCookieName,
                response.RefreshToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = response.RefreshTokenExpiration
                });
        }

        // Return new access token (DO NOT include refresh token in response body)
        var clientResponse = new AuthResponse
        {
            Success = response.Success,
            Message = response.Message,
            AccessToken = response.AccessToken,
            User = response.User,
            AccessTokenExpiration = response.AccessTokenExpiration
        };

        return Ok(clientResponse);
    }

    /// <summary>
    /// Logout and revoke tokens
    /// </summary>
    /// <returns>Logout response</returns>
    [Authorize]
    [HttpPost("logout")]
    public async Task<ActionResult<LogoutResponse>> Logout()
    {
        var jwtId = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        var expirationClaim = User.FindFirstValue(JwtRegisteredClaimNames.Exp);
        if (string.IsNullOrWhiteSpace(jwtId) ||
            !long.TryParse(expirationClaim, out var expirationSeconds))
        {
            return BadRequest(new LogoutResponse
            {
                Success = false,
                Message = "The access token cannot be revoked."
            });
        }

        var refreshToken = Request.Cookies[RefreshTokenCookieName];
        var response = await _authService.LogoutAsync(
            jwtId,
            DateTimeOffset.FromUnixTimeSeconds(expirationSeconds).UtcDateTime,
            refreshToken,
            HttpContext.RequestAborted);

        if (response.Success)
        {
            // Clear refresh token cookie
            Response.Cookies.Delete(RefreshTokenCookieName);
        }

        return response.Success ? Ok(response) : BadRequest(response);
    }
}

