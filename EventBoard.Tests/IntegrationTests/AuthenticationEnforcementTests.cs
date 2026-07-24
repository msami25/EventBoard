using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventBoard.Api.Data;
using EventBoard.Api.Models;
using EventBoard.Api.Services;
using EventBoard.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace EventBoard.Tests.IntegrationTests;

public class AuthenticationEnforcementTests
{
    private static readonly string Password = $"Test-{Guid.NewGuid():N}!";

    [Fact]
    public async Task DisabledUser_CannotLogin_AndCanLoginAfterReEnabled()
    {
        await using var factory = new RealAuthenticationWebApplicationFactory();
        await ConfigureUserAsync(factory, isDisabled: true);
        using var client = factory.CreateClient();

        var disabledResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "user2@test.com",
            password = Password
        });
        Assert.Equal(HttpStatusCode.Unauthorized, disabledResponse.StatusCode);

        await SetDisabledAsync(factory, false);
        var enabledResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "user2@test.com",
            password = Password
        });
        Assert.Equal(HttpStatusCode.OK, enabledResponse.StatusCode);
    }

    [Fact]
    public async Task DisabledUser_CannotRefreshToken()
    {
        await using var factory = new RealAuthenticationWebApplicationFactory();
        await ConfigureUserAsync(factory, isDisabled: true, addRefreshToken: true);
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add("Cookie", "refreshToken=disabled-refresh-token");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(true, "User", 1)]
    [InlineData(false, "Admin", 1)]
    public async Task StaleAccessToken_IsRejectedAfterStatusOrRoleChange(
        bool isDisabled,
        string currentRole,
        int currentVersion)
    {
        await using var factory = new RealAuthenticationWebApplicationFactory();
        await ConfigureUserAsync(factory, isDisabled: false);
        var token = GenerateToken(factory);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var initialResponse = await client.GetAsync("/api/users/me/events");
        Assert.Equal(HttpStatusCode.OK, initialResponse.StatusCode);

        await UpdateAuthorizationStateAsync(factory, isDisabled, currentRole, currentVersion);
        var staleResponse = await client.GetAsync("/api/users/me/events");

        Assert.Equal(HttpStatusCode.Unauthorized, staleResponse.StatusCode);
    }

    private static string GenerateToken(RealAuthenticationWebApplicationFactory factory)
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

    private static async Task ConfigureUserAsync(
        RealAuthenticationWebApplicationFactory factory,
        bool isDisabled,
        bool addRefreshToken = false)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = (await context.Users.FindAsync(TestDataFactory.SecondUserId))!;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password);
        user.IsDisabled = isDisabled;
        user.AuthenticationVersion = 0;

        if (addRefreshToken)
        {
            context.RefreshTokens.Add(new RefreshToken
            {
                UserId = user.Id,
                Token = "disabled-refresh-token",
                ExpiresAt = DateTime.UtcNow.AddDays(1)
            });
        }
        await context.SaveChangesAsync();
    }

    private static async Task SetDisabledAsync(
        RealAuthenticationWebApplicationFactory factory,
        bool isDisabled)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = (await context.Users.FindAsync(TestDataFactory.SecondUserId))!;
        user.IsDisabled = isDisabled;
        await context.SaveChangesAsync();
    }

    private static async Task UpdateAuthorizationStateAsync(
        RealAuthenticationWebApplicationFactory factory,
        bool isDisabled,
        string role,
        int authenticationVersion)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = (await context.Users.FindAsync(TestDataFactory.SecondUserId))!;
        user.IsDisabled = isDisabled;
        user.Role = role;
        user.AuthenticationVersion = authenticationVersion;
        await context.SaveChangesAsync();
    }
}
