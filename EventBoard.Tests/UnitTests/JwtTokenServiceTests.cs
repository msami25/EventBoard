using System.IdentityModel.Tokens.Jwt;
using EventBoard.Api.Models;
using EventBoard.Api.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace EventBoard.Tests.UnitTests;

public class JwtTokenServiceTests
{
    private readonly Mock<IConfiguration> _configMock;
    private readonly Mock<ILogger<JwtTokenService>> _loggerMock;

    public JwtTokenServiceTests()
    {
        _configMock = new Mock<IConfiguration>();
        _loggerMock = new Mock<ILogger<JwtTokenService>>();
    }

    [Fact]
    public void GenerateAccessToken_ValidUser_ReturnsTokenString()
    {
        // Arrange
        _configMock.Setup(c => c["Jwt:SecretKey"]).Returns("ThisIsAVeryLongSecretKeyForTestingPurposes12345");
        _configMock.Setup(c => c["Jwt:Issuer"]).Returns("TestIssuer");
        _configMock.Setup(c => c["Jwt:Audience"]).Returns("TestAudience");

        var sut = new JwtTokenService(_configMock.Object, _loggerMock.Object);
        var user = new User { Id = Guid.NewGuid(), Email = "test@example.com", Role = "User" };

        // Act
        var token = sut.GenerateAccessToken(user);

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Contains(".", token); // JWT has 3 parts separated by dots
        var parsedToken = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal("0", parsedToken.Claims.Single(claim =>
            claim.Type == JwtTokenService.AuthenticationVersionClaim).Value);
        Assert.False(string.IsNullOrWhiteSpace(parsedToken.Id));
    }

    [Fact]
    public void GenerateAccessToken_UsesUniqueJwtIds()
    {
        _configMock.Setup(c => c["Jwt:SecretKey"]).Returns("ThisIsAVeryLongSecretKeyForTestingPurposes12345");
        _configMock.Setup(c => c["Jwt:Issuer"]).Returns("TestIssuer");
        _configMock.Setup(c => c["Jwt:Audience"]).Returns("TestAudience");
        var service = new JwtTokenService(_configMock.Object, _loggerMock.Object);
        var user = new User { Id = Guid.NewGuid(), Email = "test@example.com", Role = "User" };

        var first = new JwtSecurityTokenHandler().ReadJwtToken(service.GenerateAccessToken(user));
        var second = new JwtSecurityTokenHandler().ReadJwtToken(service.GenerateAccessToken(user));

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void GenerateAccessToken_MissingSecretKey_ThrowsInvalidOperationException()
    {
        // Arrange
        _configMock.Setup(c => c["Jwt:SecretKey"]).Returns(string.Empty);
        var sut = new JwtTokenService(_configMock.Object, _loggerMock.Object);
        var user = new User { Id = Guid.NewGuid(), Email = "test@example.com", Role = "User" };

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() => sut.GenerateAccessToken(user));
        Assert.Equal("JWT secret key is not configured in appsettings.", exception.Message);
    }

    [Fact]
    public void GenerateRefreshToken_ReturnsSecureString()
    {
        // Arrange
        var sut = new JwtTokenService(_configMock.Object, _loggerMock.Object);

        // Act
        var token = sut.GenerateRefreshToken();

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.DoesNotContain("+", token);
        Assert.DoesNotContain("/", token);
        Assert.DoesNotContain("=", token);
        Assert.True(token.Length > 50); // Base64 of 64 bytes is ~86 chars
    }

    [Fact]
    public void GetRefreshTokenExpirationDate_ReturnsDateInFuture()
    {
        // Arrange
        var sut = new JwtTokenService(_configMock.Object, _loggerMock.Object);

        // Act
        var date = sut.GetRefreshTokenExpirationDate();

        // Assert
        Assert.True(date > DateTime.UtcNow);
        Assert.True(date <= DateTime.UtcNow.AddDays(7));
    }

    [Fact]
    public void GetAccessTokenExpirationDate_ReturnsDateInFuture()
    {
        // Arrange
        var sut = new JwtTokenService(_configMock.Object, _loggerMock.Object);

        // Act
        var date = sut.GetAccessTokenExpirationDate();

        // Assert
        Assert.True(date > DateTime.UtcNow);
        Assert.True(date <= DateTime.UtcNow.AddMinutes(15));
    }
}
