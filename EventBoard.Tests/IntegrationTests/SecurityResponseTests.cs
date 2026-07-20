using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventBoard.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventBoard.Tests.IntegrationTests;

public class SecurityResponseTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public SecurityResponseTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PublicEvents_DoNotExposeUserSecretsRolesOrNavigationProperties()
    {
        var response = await _client.GetAsync("/api/events");

        response.EnsureSuccessStatusCode();
        var json = (await response.Content.ReadAsStringAsync()).ToLowerInvariant();

        Assert.DoesNotContain("passwordhash", json);
        Assert.DoesNotContain("refreshtoken", json);
        Assert.DoesNotContain("\"role\"", json);
        Assert.DoesNotContain("organizedevents", json);
        Assert.DoesNotContain("eventbookings", json);
        Assert.DoesNotContain("eventrsvps", json);
        Assert.DoesNotContain("eventfavorites", json);
    }

    [Fact]
    public async Task AdminUsers_ExposeRoleButNotSecretsOrNavigationProperties()
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "Admin");

        var response = await _client.GetAsync("/api/admin/users");

        response.EnsureSuccessStatusCode();
        var json = (await response.Content.ReadAsStringAsync()).ToLowerInvariant();

        Assert.Contains("\"role\"", json);
        Assert.DoesNotContain("passwordhash", json);
        Assert.DoesNotContain("refreshtoken", json);
        Assert.DoesNotContain("organizedevents", json);
        Assert.DoesNotContain("eventbookings", json);
        Assert.DoesNotContain("eventrsvps", json);
        Assert.DoesNotContain("eventfavorites", json);
    }

    [Fact]
    public async Task Register_PersistsSubmittedUserName_WithoutReturningRefreshToken()
    {
        var email = $"new-user-{Guid.NewGuid():N}@example.com";
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            userName = "new-user",
            email,
            password = "SecurePassword123!"
        });

        response.EnsureSuccessStatusCode();
        var json = (await response.Content.ReadAsStringAsync()).ToLowerInvariant();
        Assert.DoesNotContain("refreshtoken", json);

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await context.Users.SingleAsync(candidate => candidate.Email == email);
        Assert.Equal("new-user", user.UserName);
    }

    [Fact]
    public async Task Reports_RequireAuthentication()
    {
        var response = await _client.GetAsync(
            "/api/reports/booking-tallies?startDate=2026-01-01&endDate=2026-12-31");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Reports_RejectNormalUsers()
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Test", "User");

        var response = await _client.GetAsync(
            "/api/reports/rsvp-tallies?startDate=2026-01-01&endDate=2026-12-31");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Reports_ReturnSafeTalliesToAdmins()
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Test", "Admin");

        var response = await _client.GetAsync(
            "/api/reports/rsvp-tallies?startDate=2026-01-01&endDate=2026-12-31");

        response.EnsureSuccessStatusCode();
        var json = (await response.Content.ReadAsStringAsync()).ToLowerInvariant();
        Assert.Contains("rsvpcount", json);
        Assert.DoesNotContain("passwordhash", json);
        Assert.DoesNotContain("refreshtoken", json);
        Assert.DoesNotContain("authenticationversion", json);
    }
}
