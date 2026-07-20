using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Api.Models;
using EventBoard.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace EventBoard.Tests.IntegrationTests;

public class UserDashboardApiTests
{
    [Fact]
    public async Task MyEvents_ReturnsOnlyAuthenticatedUsersEvents_WithoutSensitiveFields()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateAuthenticatedClient(factory, TestDataFactory.TestUserId);

        var response = await client.GetAsync("/api/users/me/events");

        response.EnsureSuccessStatusCode();
        var events = await response.Content.ReadFromJsonAsync<MyEventResponseDto[]>();
        Assert.NotNull(events);
        Assert.Equal(3, events.Length);
        Assert.All(events, @event => Assert.NotEqual(10, @event.EventId));

        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("refreshToken", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("organizerId", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MyRsvps_ReturnsOnlyAuthenticatedUsersResponses_WithExactStatuses()
    {
        await using var factory = new CustomWebApplicationFactory();
        await SeedRsvpsAsync(factory);
        using var client = CreateAuthenticatedClient(factory, TestDataFactory.TestUserId);

        var response = await client.GetAsync("/api/users/me/rsvps");

        response.EnsureSuccessStatusCode();
        var rsvps = await response.Content.ReadFromJsonAsync<MyRsvpResponseDto[]>();
        Assert.NotNull(rsvps);
        Assert.Equal(3, rsvps.Length);
        Assert.Equal(RsvpResponse.Yes, rsvps.Single(rsvp => rsvp.EventId == 1).Response);
        Assert.Equal(RsvpResponse.Maybe, rsvps.Single(rsvp => rsvp.EventId == 2).Response);
        Assert.Equal(RsvpResponse.No, rsvps.Single(rsvp => rsvp.EventId == 3).Response);
        Assert.DoesNotContain(rsvps, rsvp => rsvp.EventId == 10);

        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("refreshToken", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("userId", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EmptyDashboard_Returns200WithEmptyCollections()
    {
        await using var factory = new CustomWebApplicationFactory();
        var userId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        await AddUserAsync(factory, userId);
        using var client = CreateAuthenticatedClient(factory, userId);

        var eventsResponse = await client.GetAsync("/api/users/me/events");
        var rsvpsResponse = await client.GetAsync("/api/users/me/rsvps");

        Assert.Equal(HttpStatusCode.OK, eventsResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, rsvpsResponse.StatusCode);
        Assert.Empty((await eventsResponse.Content.ReadFromJsonAsync<MyEventResponseDto[]>())!);
        Assert.Empty((await rsvpsResponse.Content.ReadFromJsonAsync<MyRsvpResponseDto[]>())!);
    }

    [Theory]
    [InlineData("/api/users/me/events")]
    [InlineData("/api/users/me/rsvps")]
    public async Task AnonymousDashboardRequests_Return401(string url)
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AuthenticatedIdentityWithoutMatchingUser_Returns401()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync("/api/users/me/events");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateEvent_AssignsOrganizerFromAuthenticatedIdentity()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateAuthenticatedClient(factory, TestDataFactory.TestUserId, "Admin");
        using var request = EventCreationTestData.CreateValidRequest(
            organizerId: TestDataFactory.SecondUserId);

        var response = await client.PostAsync("/api/events", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<EventResponseDto>();
        Assert.Equal(TestDataFactory.TestUserId, created!.OrganizerId);

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(
            TestDataFactory.TestUserId,
            (await context.Events.FindAsync(created.Id))!.OrganizerId);
    }

    private static HttpClient CreateAuthenticatedClient(
        CustomWebApplicationFactory factory,
        Guid userId,
        string role = "User")
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", role);
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return client;
    }

    private static async Task AddUserAsync(CustomWebApplicationFactory factory, Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.Users.Add(new User
        {
            Id = userId,
            Email = "empty@test.com",
            UserName = "EmptyUser",
            PasswordHash = "hash"
        });
        await context.SaveChangesAsync();
    }

    private static async Task SeedRsvpsAsync(CustomWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTime.UtcNow;
        context.EventRsvps.AddRange(
            new EventRsvp { EventId = 1, UserId = TestDataFactory.TestUserId, Response = RsvpResponse.Yes, RespondedAt = now },
            new EventRsvp { EventId = 2, UserId = TestDataFactory.TestUserId, Response = RsvpResponse.Maybe, RespondedAt = now },
            new EventRsvp { EventId = 3, UserId = TestDataFactory.TestUserId, Response = RsvpResponse.No, RespondedAt = now },
            new EventRsvp { EventId = 10, UserId = TestDataFactory.SecondUserId, Response = RsvpResponse.Yes, RespondedAt = now });
        await context.SaveChangesAsync();
    }
}
