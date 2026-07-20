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

public class AdminStatisticsApiTests
{
    [Fact]
    public async Task Admin_ReceivesAccurateDashboardStatisticsAndSafeActivity()
    {
        await using var factory = new CustomWebApplicationFactory();
        await SeedStatisticsScenarioAsync(factory);
        using var client = CreateClient(factory, "Admin");

        var response = await client.GetAsync("/api/admin/statistics");

        response.EnsureSuccessStatusCode();
        var dashboard = await response.Content.ReadFromJsonAsync<AdminStatisticsDashboardDto>();
        Assert.NotNull(dashboard);
        Assert.Equal(3, dashboard.Users.Total);
        Assert.Equal(2, dashboard.Users.Administrators);
        Assert.Equal(2, dashboard.Users.Active);
        Assert.Equal(1, dashboard.Users.Disabled);
        Assert.Equal(4, dashboard.Events.Total);
        Assert.Equal(2, dashboard.Events.Upcoming);
        Assert.Equal(2, dashboard.Events.Past);
        Assert.Equal(4, dashboard.Rsvps.Total);
        Assert.Equal(2, dashboard.Rsvps.Yes);
        Assert.Equal(1, dashboard.Rsvps.Maybe);
        Assert.Equal(1, dashboard.Rsvps.No);
        Assert.Equal(4, dashboard.RecentActivity.RecentRsvps.Count);
        Assert.Equal(RsvpResponse.Yes, dashboard.RecentActivity.RecentRsvps[0].Response);
        Assert.Equal(2, dashboard.RecentActivity.UpcomingEvents.Count);
        Assert.True(dashboard.RecentActivity.UpcomingEvents[0].Date <=
                    dashboard.RecentActivity.UpcomingEvents[1].Date);

        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"users\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"recentActivity\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("passwordHash", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("refreshToken", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("authenticationVersion", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("userEmail", json, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("User", HttpStatusCode.Forbidden)]
    public async Task Statistics_RejectsNonAdminCallers(
        string? role,
        HttpStatusCode expectedStatus)
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        if (role != null)
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Test", role);
        }

        var response = await client.GetAsync("/api/admin/statistics");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task EmptyDatabase_ReturnsZeroCountsAndEmptyActivity()
    {
        await using var factory = new CustomWebApplicationFactory();
        await ClearDashboardDataAsync(factory);
        using var client = CreateClient(factory, "Admin");

        var response = await client.GetAsync("/api/admin/statistics");

        response.EnsureSuccessStatusCode();
        var dashboard = await response.Content.ReadFromJsonAsync<AdminStatisticsDashboardDto>();
        Assert.NotNull(dashboard);
        Assert.Equal(0, dashboard.Users.Total);
        Assert.Equal(0, dashboard.Events.Total);
        Assert.Equal(0, dashboard.Rsvps.Total);
        Assert.Empty(dashboard.RecentActivity.RecentRsvps);
        Assert.Empty(dashboard.RecentActivity.UpcomingEvents);
    }

    private static HttpClient CreateClient(
        CustomWebApplicationFactory factory,
        string role)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Test", role);
        return client;
    }

    private static async Task SeedStatisticsScenarioAsync(
        CustomWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var events = await context.Events.OrderBy(@event => @event.Id).ToListAsync();

        events.Single(@event => @event.Id == 1).Date = new DateTime(2020, 1, 1);
        events.Single(@event => @event.Id == 2).Date = new DateTime(2035, 1, 1);
        events.Single(@event => @event.Id == 3).Date = new DateTime(2021, 1, 1);
        events.Single(@event => @event.Id == 10).Date = new DateTime(2036, 1, 1);

        context.Users.Add(new User
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            UserName = "DisabledAdmin",
            Email = "disabled-admin@test.com",
            PasswordHash = "hash",
            Role = "Admin",
            IsDisabled = true
        });
        context.EventRsvps.AddRange(
            CreateRsvp(1, TestDataFactory.SecondUserId, RsvpResponse.Yes, 1),
            CreateRsvp(2, TestDataFactory.SecondUserId, RsvpResponse.Maybe, 2),
            CreateRsvp(3, TestDataFactory.TestUserId, RsvpResponse.No, 3),
            CreateRsvp(10, TestDataFactory.TestUserId, RsvpResponse.Yes, 4));
        await context.SaveChangesAsync();
    }

    private static EventRsvp CreateRsvp(
        int eventId,
        Guid userId,
        RsvpResponse response,
        int minute)
    {
        return new EventRsvp
        {
            EventId = eventId,
            UserId = userId,
            Response = response,
            RespondedAt = new DateTime(2026, 7, 20, 12, minute, 0, DateTimeKind.Utc)
        };
    }

    private static async Task ClearDashboardDataAsync(
        CustomWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.EventRsvps.RemoveRange(context.EventRsvps);
        context.Events.RemoveRange(context.Events);
        context.Users.RemoveRange(context.Users);
        await context.SaveChangesAsync();
    }
}
