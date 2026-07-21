using EventBoard.Api.Models;
using EventBoard.Api.Repositories;
using EventBoard.Api.Services;
using Microsoft.Extensions.Logging;
using Moq;

namespace EventBoard.Tests.UnitTests;

public sealed class AuthServiceTests
{
    private const string Email = "person@example.com";
    private const string Password = "SecurePassword123!";
    private const string AccessTokenValue = "access-token";
    private const string RefreshTokenValue = "refresh-token";
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
    private readonly Mock<IJwtTokenService> _jwtTokens = new();
    private readonly Mock<ITokenBlacklist> _tokenBlacklist = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _jwtTokens.Setup(service => service.GenerateAccessToken(It.IsAny<User>()))
            .Returns(AccessTokenValue);
        _jwtTokens.Setup(service => service.GenerateRefreshToken())
            .Returns(RefreshTokenValue);
        _jwtTokens.Setup(service => service.GetAccessTokenExpirationDate())
            .Returns(DateTime.UtcNow.AddMinutes(15));
        _jwtTokens.Setup(service => service.GetRefreshTokenExpirationDate())
            .Returns(DateTime.UtcNow.AddDays(7));

        _service = new AuthService(
            _users.Object,
            _refreshTokens.Object,
            _jwtTokens.Object,
            _tokenBlacklist.Object,
            Mock.Of<ILogger<AuthService>>());
    }

    [Fact]
    public async Task RegisterAsync_ValidRequest_HashesPasswordAndCreatesUserWithSafeDefaults()
    {
        User? savedUser = null;
        _users.Setup(repository => repository.UserExistsAsync(Email)).ReturnsAsync(false);
        _users.Setup(repository => repository.AddUserAsync(It.IsAny<User>()))
            .Callback<User>(user => savedUser = user)
            .Returns(Task.CompletedTask);

        var result = await _service.RegisterAsync(new RegisterRequest
        {
            Email = Email,
            Password = Password
        });

        Assert.True(result.Success);
        Assert.Equal(AccessTokenValue, result.AccessToken);
        Assert.Equal(RefreshTokenValue, result.RefreshToken);
        Assert.NotNull(savedUser);
        Assert.Equal("User", savedUser.Role);
        Assert.NotEqual(Password, savedUser.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify(Password, savedUser.PasswordHash));
        Assert.Equal("User", result.User!.Role);
        Assert.DoesNotContain(
            typeof(UserDto).GetProperties(),
            property => property.Name == nameof(User.PasswordHash));
        _refreshTokens.Verify(
            repository => repository.AddRefreshTokenAsync(It.Is<RefreshToken>(token =>
                token.UserId == savedUser.Id && token.Token == RefreshTokenValue)),
            Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_RejectsWithoutCreatingUserOrTokens()
    {
        _users.Setup(repository => repository.UserExistsAsync(Email)).ReturnsAsync(true);

        var result = await _service.RegisterAsync(new RegisterRequest
        {
            Email = Email,
            Password = Password
        });

        Assert.False(result.Success);
        Assert.Equal("Email already registered.", result.Message);
        _users.Verify(repository => repository.AddUserAsync(It.IsAny<User>()), Times.Never);
        _jwtTokens.Verify(service => service.GenerateAccessToken(It.IsAny<User>()), Times.Never);
        _refreshTokens.Verify(
            repository => repository.AddRefreshTokenAsync(It.IsAny<RefreshToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("", Password)]
    [InlineData(Email, "")]
    public async Task RegisterAsync_MissingCredentials_RejectsWithoutRepositoryWrites(
        string email,
        string password)
    {
        var result = await _service.RegisterAsync(new RegisterRequest
        {
            Email = email,
            Password = password
        });

        Assert.False(result.Success);
        Assert.Equal("Email and password are required.", result.Message);
        _users.Verify(repository => repository.AddUserAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_RepositoryFailure_ReturnsSafeFailure()
    {
        _users.Setup(repository => repository.UserExistsAsync(Email))
            .ThrowsAsync(new InvalidOperationException("database details"));

        var result = await _service.RegisterAsync(new RegisterRequest
        {
            Email = Email,
            Password = Password
        });

        Assert.False(result.Success);
        Assert.Equal("An error occurred during registration.", result.Message);
        Assert.DoesNotContain("database", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokensAndSafeUser()
    {
        var user = CreateUser();
        _users.Setup(repository => repository.GetByEmailAsync(Email)).ReturnsAsync(user);

        var result = await _service.LoginAsync(new LoginRequest
        {
            Email = Email,
            Password = Password
        });

        Assert.True(result.Success);
        Assert.Equal(AccessTokenValue, result.AccessToken);
        Assert.Equal(RefreshTokenValue, result.RefreshToken);
        Assert.Equal(user.Id, result.User!.Id);
        Assert.DoesNotContain(
            typeof(UserDto).GetProperties(),
            property => property.Name == nameof(User.PasswordHash));
        _refreshTokens.Verify(
            repository => repository.AddRefreshTokenAsync(It.IsAny<RefreshToken>()),
            Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_RejectsWithoutGeneratingTokens()
    {
        _users.Setup(repository => repository.GetByEmailAsync(Email))
            .ReturnsAsync(CreateUser());

        var result = await _service.LoginAsync(new LoginRequest
        {
            Email = Email,
            Password = "WrongPassword123!"
        });

        Assert.False(result.Success);
        Assert.Equal("Invalid email or password.", result.Message);
        VerifyNoTokensGenerated();
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_RejectsWithoutGeneratingTokens()
    {
        _users.Setup(repository => repository.GetByEmailAsync(Email))
            .ReturnsAsync((User?)null);

        var result = await _service.LoginAsync(new LoginRequest
        {
            Email = Email,
            Password = Password
        });

        Assert.False(result.Success);
        Assert.Equal("Invalid email or password.", result.Message);
        VerifyNoTokensGenerated();
    }

    [Theory]
    [InlineData("", Password)]
    [InlineData(Email, "")]
    public async Task LoginAsync_MissingCredentials_RejectsBeforeLookup(
        string email,
        string password)
    {
        var result = await _service.LoginAsync(new LoginRequest
        {
            Email = email,
            Password = password
        });

        Assert.False(result.Success);
        _users.Verify(repository => repository.GetByEmailAsync(It.IsAny<string>()), Times.Never);
        VerifyNoTokensGenerated();
    }

    [Fact]
    public async Task LoginAsync_RepositoryFailure_ReturnsSafeFailure()
    {
        _users.Setup(repository => repository.GetByEmailAsync(Email))
            .ThrowsAsync(new InvalidOperationException("database details"));

        var result = await _service.LoginAsync(new LoginRequest
        {
            Email = Email,
            Password = Password
        });

        Assert.False(result.Success);
        Assert.Equal("An error occurred during login.", result.Message);
    }

    [Fact]
    public async Task RefreshTokenAsync_ValidToken_RotatesTokenAndReturnsNewAccessToken()
    {
        var user = CreateUser();
        var storedToken = CreateStoredToken(user.Id);
        _refreshTokens.Setup(repository => repository.GetRefreshTokenByTokenAsync(RefreshTokenValue))
            .ReturnsAsync(storedToken);
        _users.Setup(repository => repository.GetByIdAsync(user.Id)).ReturnsAsync(user);
        _jwtTokens.SetupSequence(service => service.GenerateRefreshToken())
            .Returns("rotated-refresh-token");

        var result = await _service.RefreshTokenAsync(new RefreshTokenRequest
        {
            RefreshToken = RefreshTokenValue
        });

        Assert.True(result.Success);
        Assert.Equal(AccessTokenValue, result.AccessToken);
        Assert.Equal("rotated-refresh-token", result.RefreshToken);
        Assert.True(storedToken.IsRevoked);
        Assert.Equal("Token rotated", storedToken.RevokeReason);
        _refreshTokens.Verify(repository => repository.UpdateRefreshTokenAsync(storedToken), Times.Once);
        _refreshTokens.Verify(
            repository => repository.AddRefreshTokenAsync(It.Is<RefreshToken>(token =>
                token.Token == "rotated-refresh-token" && token.UserId == user.Id)),
            Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RefreshTokenAsync_ExpiredOrRevokedToken_IsRejected(bool expired)
    {
        var storedToken = CreateStoredToken(Guid.NewGuid());
        if (expired)
        {
            storedToken.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        }
        else
        {
            storedToken.RevokedAt = DateTime.UtcNow;
        }

        _refreshTokens.Setup(repository => repository.GetRefreshTokenByTokenAsync(RefreshTokenValue))
            .ReturnsAsync(storedToken);

        var result = await _service.RefreshTokenAsync(new RefreshTokenRequest
        {
            RefreshToken = RefreshTokenValue
        });

        Assert.False(result.Success);
        Assert.Equal("Invalid or expired refresh token.", result.Message);
        _users.Verify(repository => repository.GetByIdAsync(It.IsAny<Guid>()), Times.Never);
        VerifyNoTokensGenerated();
    }

    [Fact]
    public async Task RefreshTokenAsync_UnknownToken_IsRejected()
    {
        _refreshTokens.Setup(repository => repository.GetRefreshTokenByTokenAsync(RefreshTokenValue))
            .ReturnsAsync((RefreshToken?)null);

        var result = await _service.RefreshTokenAsync(new RefreshTokenRequest
        {
            RefreshToken = RefreshTokenValue
        });

        Assert.False(result.Success);
        Assert.Equal("Invalid or expired refresh token.", result.Message);
        VerifyNoTokensGenerated();
    }

    [Fact]
    public async Task RefreshTokenAsync_RotatedTokenReuse_IsRejected()
    {
        var rotatedToken = CreateStoredToken(Guid.NewGuid());
        rotatedToken.RevokedAt = DateTime.UtcNow;
        rotatedToken.RevokeReason = "Token rotated";
        _refreshTokens.Setup(repository => repository.GetRefreshTokenByTokenAsync(RefreshTokenValue))
            .ReturnsAsync(rotatedToken);

        var result = await _service.RefreshTokenAsync(new RefreshTokenRequest
        {
            RefreshToken = RefreshTokenValue
        });

        Assert.False(result.Success);
        _refreshTokens.Verify(
            repository => repository.UpdateRefreshTokenAsync(It.IsAny<RefreshToken>()),
            Times.Never);
        _refreshTokens.Verify(
            repository => repository.AddRefreshTokenAsync(It.IsAny<RefreshToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RefreshTokenAsync_MissingToken_IsRejectedBeforeLookup()
    {
        var result = await _service.RefreshTokenAsync(new RefreshTokenRequest());

        Assert.False(result.Success);
        Assert.Equal("Refresh token is required.", result.Message);
        _refreshTokens.Verify(
            repository => repository.GetRefreshTokenByTokenAsync(It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task RefreshTokenAsync_MissingUser_IsRejectedWithoutRotation()
    {
        var storedToken = CreateStoredToken(Guid.NewGuid());
        _refreshTokens.Setup(repository => repository.GetRefreshTokenByTokenAsync(RefreshTokenValue))
            .ReturnsAsync(storedToken);
        _users.Setup(repository => repository.GetByIdAsync(storedToken.UserId))
            .ReturnsAsync((User?)null);

        var result = await _service.RefreshTokenAsync(new RefreshTokenRequest
        {
            RefreshToken = RefreshTokenValue
        });

        Assert.False(result.Success);
        Assert.Equal("User not found.", result.Message);
        _refreshTokens.Verify(
            repository => repository.UpdateRefreshTokenAsync(It.IsAny<RefreshToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RefreshTokenAsync_RepositoryFailure_ReturnsSafeFailure()
    {
        _refreshTokens.Setup(repository => repository.GetRefreshTokenByTokenAsync(RefreshTokenValue))
            .ThrowsAsync(new InvalidOperationException("database details"));

        var result = await _service.RefreshTokenAsync(new RefreshTokenRequest
        {
            RefreshToken = RefreshTokenValue
        });

        Assert.False(result.Success);
        Assert.Equal("An error occurred while refreshing tokens.", result.Message);
    }

    [Fact]
    public async Task LogoutAsync_ValidToken_BlacklistsAccessToken()
    {
        var result = await _service.LogoutAsync(AccessTokenValue);

        Assert.True(result.Success);
        _tokenBlacklist.Verify(
            blacklist => blacklist.BlacklistTokenAsync(
                AccessTokenValue,
                It.Is<DateTime>(expiration => expiration > DateTime.UtcNow)),
            Times.Once);
    }

    [Fact]
    public async Task LogoutAsync_MissingToken_RejectsWithoutBlacklisting()
    {
        var result = await _service.LogoutAsync(string.Empty);

        Assert.False(result.Success);
        Assert.Equal("Access token is required for logout.", result.Message);
        _tokenBlacklist.Verify(
            blacklist => blacklist.BlacklistTokenAsync(It.IsAny<string>(), It.IsAny<DateTime>()),
            Times.Never);
    }

    [Fact]
    public async Task LogoutAsync_RepeatedToken_RemainsSafe()
    {
        var firstResult = await _service.LogoutAsync(AccessTokenValue);
        var secondResult = await _service.LogoutAsync(AccessTokenValue);

        Assert.True(firstResult.Success);
        Assert.True(secondResult.Success);
        _tokenBlacklist.Verify(
            blacklist => blacklist.BlacklistTokenAsync(
                AccessTokenValue,
                It.IsAny<DateTime>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task LogoutAsync_BlacklistFailure_ReturnsSafeFailure()
    {
        _tokenBlacklist.Setup(blacklist => blacklist.BlacklistTokenAsync(
                AccessTokenValue,
                It.IsAny<DateTime>()))
            .ThrowsAsync(new InvalidOperationException("blacklist details"));

        var result = await _service.LogoutAsync(AccessTokenValue);

        Assert.False(result.Success);
        Assert.Equal("An error occurred during logout.", result.Message);
    }

    private static User CreateUser()
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Email = Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password),
            Role = "User"
        };
    }

    private static RefreshToken CreateStoredToken(Guid userId)
    {
        return new RefreshToken
        {
            UserId = userId,
            Token = RefreshTokenValue,
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        };
    }

    private void VerifyNoTokensGenerated()
    {
        _jwtTokens.Verify(service => service.GenerateAccessToken(It.IsAny<User>()), Times.Never);
        _jwtTokens.Verify(service => service.GenerateRefreshToken(), Times.Never);
        _refreshTokens.Verify(
            repository => repository.AddRefreshTokenAsync(It.IsAny<RefreshToken>()),
            Times.Never);
    }
}
