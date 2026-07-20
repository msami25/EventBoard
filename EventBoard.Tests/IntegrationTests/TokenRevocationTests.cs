using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventBoard.Api.Data;
using EventBoard.Api.Models;
using EventBoard.Api.Services;
using EventBoard.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventBoard.Tests.IntegrationTests;

public class TokenRevocationTests
{
    private const string Password = "SecurePassword123!";

    [Fact]
    public async Task Logout_RevokesAccessAndRefreshTokens_WhileDifferentAccessTokenRemainsValid()
    {
        await using var factory = new RealAuthenticationWebApplicationFactory();
        await ConfigureUserAsync(factory);
        using var client = factory.CreateClient();

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "user2@test.com",
            password = Password
        });
        loginResponse.EnsureSuccessStatusCode();
        var login = (await loginResponse.Content.ReadFromJsonAsync<AuthResponse>())!;
        var refreshToken = ReadRefreshTokenCookie(loginResponse);
        var accessToken = login.AccessToken!;
        var parsedAccessToken = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
        var jwtId = parsedAccessToken.Id;

        var otherAccessToken = GenerateAccessToken(factory);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.GetAsync("/api/users/me/events")).StatusCode);

        using var logoutRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        logoutRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        logoutRequest.Headers.Add("Cookie", $"refreshToken={refreshToken}");
        var logoutResponse = await client.SendAsync(logoutRequest);

        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);
        Assert.Contains(
            "refreshToken=;",
            logoutResponse.Headers.GetValues("Set-Cookie").Single(),
            StringComparison.OrdinalIgnoreCase);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/users/me/events")).StatusCode);

        using var activeTokenClient = factory.CreateClient();
        activeTokenClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", otherAccessToken);
        Assert.Equal(
            HttpStatusCode.OK,
            (await activeTokenClient.GetAsync("/api/users/me/events")).StatusCode);

        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        refreshRequest.Headers.Add("Cookie", $"refreshToken={refreshToken}");
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await activeTokenClient.SendAsync(refreshRequest)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True((await context.RefreshTokens.SingleAsync(
            token => token.Token == refreshToken)).IsRevoked);
        Assert.True(await context.RevokedAccessTokens.AnyAsync(
            token => token.JwtId == jwtId));
    }

    [Fact]
    public async Task LogoutService_IsIdempotentForAlreadyRevokedCredentials()
    {
        await using var factory = new RealAuthenticationWebApplicationFactory();
        await ConfigureUserAsync(factory);
        var refreshToken = "idempotent-refresh-token";
        await AddRefreshTokenAsync(factory, refreshToken, DateTime.UtcNow.AddDays(1));
        var accessToken = GenerateAccessToken(factory);
        var parsedToken = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);

        using var scope = factory.Services.CreateScope();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var first = await authService.LogoutAsync(
            parsedToken.Id,
            parsedToken.ValidTo,
            refreshToken);
        var second = await authService.LogoutAsync(
            parsedToken.Id,
            parsedToken.ValidTo,
            refreshToken);

        Assert.True(first.Success);
        Assert.True(second.Success);
    }

    [Theory]
    [InlineData("unknown-refresh-token", false)]
    [InlineData("expired-refresh-token", true)]
    public async Task Refresh_RejectsUnknownOrExpiredTokens(
        string refreshToken,
        bool addExpiredToken)
    {
        await using var factory = new RealAuthenticationWebApplicationFactory();
        await ConfigureUserAsync(factory);
        if (addExpiredToken)
        {
            await AddRefreshTokenAsync(factory, refreshToken, DateTime.UtcNow.AddMinutes(-1));
        }

        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add("Cookie", $"refreshToken={refreshToken}");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Logout_RejectsMalformedOrMissingAccessTokenSafely()
    {
        await using var factory = new RealAuthenticationWebApplicationFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "not-a-jwt");

        var response = await client.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task ConfigureUserAsync(RealAuthenticationWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = (await context.Users.FindAsync(TestDataFactory.SecondUserId))!;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password);
        user.IsDisabled = false;
        user.AuthenticationVersion = 0;
        await context.SaveChangesAsync();
    }

    private static string GenerateAccessToken(RealAuthenticationWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var tokenService = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        return tokenService.GenerateAccessToken(new User
        {
            Id = TestDataFactory.SecondUserId,
            UserName = "SecondUser",
            Email = "user2@test.com",
            Role = "User",
            AuthenticationVersion = 0
        });
    }

    private static string ReadRefreshTokenCookie(HttpResponseMessage response)
    {
        var cookie = response.Headers.GetValues("Set-Cookie")
            .Single(value => value.StartsWith("refreshToken=", StringComparison.OrdinalIgnoreCase));
        return cookie.Split(';', 2)[0].Split('=', 2)[1];
    }

    private static async Task AddRefreshTokenAsync(
        RealAuthenticationWebApplicationFactory factory,
        string token,
        DateTime expiresAt)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.RefreshTokens.Add(new RefreshToken
        {
            UserId = TestDataFactory.SecondUserId,
            Token = token,
            ExpiresAt = expiresAt
        });
        await context.SaveChangesAsync();
    }
}
