using EventBoard.Api.Controllers;
using EventBoard.Api.Models;
using EventBoard.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace EventBoard.Tests.UnitTests;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _authServiceMock;
    private readonly Mock<ILogger<AuthController>> _loggerMock;
    private readonly AuthController _sut;

    public AuthControllerTests()
    {
        _authServiceMock = new Mock<IAuthService>();
        _loggerMock = new Mock<ILogger<AuthController>>();

        _sut = new AuthController(_authServiceMock.Object, _loggerMock.Object);

        // Mock HttpContext for Response.Cookies
        var httpContext = new DefaultHttpContext();
        _sut.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
    }

    [Fact]
    public async Task Login_InvalidModelState_ReturnsBadRequest()
    {
        // Arrange
        _sut.ModelState.AddModelError("Email", "Email is required");
        var request = new LoginRequest { Password = "password" }; // Missing email

        // Act
        var result = await _sut.Login(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var errors = Assert.IsType<SerializableError>(badRequestResult.Value);
        Assert.True(errors.ContainsKey("Email"));
    }

    [Fact]
    public async Task Login_InvalidCredentials_ReturnsUnauthorized()
    {
        // Arrange
        var request = new LoginRequest { Email = "test@example.com", Password = "wrongpassword" };
        var authResponse = new AuthResponse { Success = false, Message = "Invalid credentials" };

        _authServiceMock.Setup(s => s.LoginAsync(request))
            .ReturnsAsync(authResponse);

        // Act
        var result = await _sut.Login(request);

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = Assert.IsType<AuthResponse>(unauthorizedResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Invalid credentials", response.Message);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsOkWithTokens()
    {
        // Arrange
        var request = new LoginRequest { Email = "test@example.com", Password = "password" };
        var authResponse = new AuthResponse
        {
            Success = true,
            AccessToken = "access-token",
            RefreshToken = "refresh-token",
            User = new UserDto { Id = Guid.NewGuid(), Email = "test@example.com", Role = "User" }
        };

        _authServiceMock.Setup(s => s.LoginAsync(request))
            .ReturnsAsync(authResponse);

        // Act
        var result = await _sut.Login(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<AuthResponse>(okResult.Value);

        Assert.True(response.Success);
        Assert.Equal("access-token", response.AccessToken);
        // Refresh token should not be in the response body per controller logic
        Assert.Null(response.RefreshToken);
        
        // Assert cookie was set
        var setCookieHeader = _sut.Response.Headers["Set-Cookie"].ToString().ToLower();
        Assert.Contains("refreshtoken=refresh-token", setCookieHeader);
        Assert.Contains("httponly", setCookieHeader);
    }
}
