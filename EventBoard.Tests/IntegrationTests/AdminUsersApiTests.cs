using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Api.Models;
using EventBoard.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventBoard.Tests.IntegrationTests;

public class AdminUsersApiTests
{
    [Fact]
    public async Task Admin_CanListSafeUserData()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateClient(factory, "Admin");

        var response = await client.GetAsync("/api/admin/users");

        response.EnsureSuccessStatusCode();
        var users = await response.Content.ReadFromJsonAsync<AdminUserResponseDto[]>();
        Assert.NotNull(users);
        Assert.Equal(2, users.Length);
        Assert.Equal(users.OrderBy(user => user.UserName).Select(user => user.Id), users.Select(user => user.Id));

        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("isDisabled", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("passwordHash", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("refreshToken", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("authenticationVersion", json, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("User", HttpStatusCode.Forbidden)]
    public async Task UserManagement_RejectsUnauthorizedCallers(
        string? role,
        HttpStatusCode expectedStatus)
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        if (role != null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", role);
        }

        var response = await client.GetAsync("/api/admin/users");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task LegacyPublicUserCreationEndpoint_DoesNotExist()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/users", new
        {
            userName = "attacker",
            email = "attacker@example.com",
            passwordHash = "controlled",
            role = "Admin"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task NormalUser_CannotChangeAnotherUsersRole()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateClient(factory, "User");

        var response = await client.PatchAsJsonAsync(
            $"/api/admin/users/{TestDataFactory.SecondUserId}/role",
            new { role = "Admin" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanPromoteAndDemoteUser_AndChangePersists()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateClient(factory, "Admin");

        var promotedResponse = await client.PatchAsJsonAsync(
            $"/api/admin/users/{TestDataFactory.SecondUserId}/role",
            new { role = "Admin" });
        promotedResponse.EnsureSuccessStatusCode();
        Assert.Equal(
            "Admin",
            (await promotedResponse.Content.ReadFromJsonAsync<AdminUserResponseDto>())!.Role);

        var demotedResponse = await client.PatchAsJsonAsync(
            $"/api/admin/users/{TestDataFactory.SecondUserId}/role",
            new { role = "User" });
        demotedResponse.EnsureSuccessStatusCode();

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await context.Users.FindAsync(TestDataFactory.SecondUserId);
        Assert.Equal("User", user!.Role);
        Assert.Equal(2, user.AuthenticationVersion);
    }

    [Fact]
    public async Task UnsupportedRole_Returns400()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateClient(factory, "Admin");

        var response = await client.PatchAsJsonAsync(
            $"/api/admin/users/{TestDataFactory.SecondUserId}/role",
            new { role = "SuperAdmin" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("role")]
    [InlineData("status")]
    public async Task MissingUser_Returns404(string operation)
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateClient(factory, "Admin");
        var missingId = Guid.NewGuid();

        var response = operation == "role"
            ? await client.PatchAsJsonAsync($"/api/admin/users/{missingId}/role", new { role = "Admin" })
            : await client.PatchAsJsonAsync($"/api/admin/users/{missingId}/status", new { isDisabled = true });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task FinalEnabledAdmin_CannotBeDemotedOrDisabled()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateClient(factory, "Admin");

        var demoteResponse = await client.PatchAsJsonAsync(
            $"/api/admin/users/{TestDataFactory.TestUserId}/role",
            new { role = "User" });
        var disableResponse = await client.PatchAsJsonAsync(
            $"/api/admin/users/{TestDataFactory.TestUserId}/status",
            new { isDisabled = true });

        Assert.Equal(HttpStatusCode.Conflict, demoteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, disableResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_CanDisableAndEnableUser_WithoutDeletingHistory()
    {
        await using var factory = new CustomWebApplicationFactory();
        await AddRsvpAsync(factory);
        using var client = CreateClient(factory, "Admin");

        var disabledResponse = await client.PatchAsJsonAsync(
            $"/api/admin/users/{TestDataFactory.SecondUserId}/status",
            new { isDisabled = true });
        disabledResponse.EnsureSuccessStatusCode();
        Assert.True((await disabledResponse.Content.ReadFromJsonAsync<AdminUserResponseDto>())!.IsDisabled);

        var enabledResponse = await client.PatchAsJsonAsync(
            $"/api/admin/users/{TestDataFactory.SecondUserId}/status",
            new { isDisabled = false });
        enabledResponse.EnsureSuccessStatusCode();

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await context.Users.FindAsync(TestDataFactory.SecondUserId);
        Assert.False(user!.IsDisabled);
        Assert.Equal(2, user.AuthenticationVersion);
        Assert.True(await context.EventRsvps.AnyAsync(rsvp => rsvp.UserId == user.Id));
    }

    [Fact]
    public async Task RoleChange_RevokesActiveRefreshTokens()
    {
        await using var factory = new CustomWebApplicationFactory();
        await AddRefreshTokenAsync(factory);
        using var client = CreateClient(factory, "Admin");

        var response = await client.PatchAsJsonAsync(
            $"/api/admin/users/{TestDataFactory.SecondUserId}/role",
            new { role = "Admin" });

        response.EnsureSuccessStatusCode();
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var token = await context.RefreshTokens.SingleAsync(candidate => candidate.Token == "active-token");
        Assert.True(token.IsRevoked);
    }

    private static HttpClient CreateClient(CustomWebApplicationFactory factory, string role)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", role);
        client.DefaultRequestHeaders.Add("X-Test-User-Id", TestDataFactory.TestUserId.ToString());
        return client;
    }

    private static async Task AddRsvpAsync(CustomWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.EventRsvps.Add(new EventRsvp
        {
            EventId = 1,
            UserId = TestDataFactory.SecondUserId,
            Response = RsvpResponse.Yes,
            RespondedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
    }

    private static async Task AddRefreshTokenAsync(CustomWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.RefreshTokens.Add(new RefreshToken
        {
            UserId = TestDataFactory.SecondUserId,
            Token = "active-token",
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        });
        await context.SaveChangesAsync();
    }
}
