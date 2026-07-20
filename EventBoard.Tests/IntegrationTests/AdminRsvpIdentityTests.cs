using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Api.Models;
using EventBoard.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventBoard.Tests.IntegrationTests;

public class AdminRsvpIdentityTests
{
    [Fact]
    public async Task AdminRsvps_ReturnSafeRegisteredUserIdentity()
    {
        await using var factory = new CustomWebApplicationFactory();
        await AddRsvpAsync(factory, TestDataFactory.SecondUserId);
        using var client = CreateAdminClient(factory);

        var response = await client.GetAsync("/api/rsvps");

        response.EnsureSuccessStatusCode();
        var rsvp = Assert.Single((await response.Content.ReadFromJsonAsync<AdminRsvpResponseDto[]>())!);
        Assert.Equal("SecondUser", rsvp.UserName);
        Assert.Equal("user2@test.com", rsvp.UserEmail);
        Assert.Equal("Event 1", rsvp.EventTitle);

        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("refreshToken", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AdminRsvps_ReturnEmailAndSafeNullsForFallbackDisplay()
    {
        await using var factory = new CustomWebApplicationFactory();
        await SetBlankUserNameAndAddOrphanAsync(factory);
        using var client = CreateAdminClient(factory);

        var rsvps = await client.GetFromJsonAsync<AdminRsvpResponseDto[]>("/api/rsvps");

        Assert.NotNull(rsvps);
        var registered = rsvps.Single(rsvp => rsvp.UserId == TestDataFactory.SecondUserId);
        Assert.True(string.IsNullOrWhiteSpace(registered.UserName));
        Assert.Equal("user2@test.com", registered.UserEmail);
        var orphaned = rsvps.Single(rsvp => rsvp.UserId != TestDataFactory.SecondUserId);
        Assert.Null(orphaned.UserName);
        Assert.Null(orphaned.UserEmail);
    }

    [Fact]
    public async Task RsvpCreation_IgnoresClientUserIdAndUsesAuthenticatedClaim()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "User");
        client.DefaultRequestHeaders.Add("X-Test-User-Id", TestDataFactory.TestUserId.ToString());

        var response = await client.PutAsJsonAsync("/api/events/1/rsvp", new
        {
            response = "Yes",
            userId = TestDataFactory.SecondUserId
        });

        response.EnsureSuccessStatusCode();
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var rsvp = await context.EventRsvps.SingleAsync();
        Assert.Equal(TestDataFactory.TestUserId, rsvp.UserId);
    }

    private static HttpClient CreateAdminClient(CustomWebApplicationFactory factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "Admin");
        return client;
    }

    private static async Task AddRsvpAsync(CustomWebApplicationFactory factory, Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.EventRsvps.Add(new EventRsvp
        {
            EventId = 1,
            UserId = userId,
            Response = RsvpResponse.Maybe,
            RespondedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
    }

    private static async Task SetBlankUserNameAndAddOrphanAsync(CustomWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = (await context.Users.FindAsync(TestDataFactory.SecondUserId))!;
        user.UserName = " ";
        context.EventRsvps.AddRange(
            new EventRsvp
            {
                EventId = 1,
                UserId = user.Id,
                Response = RsvpResponse.Yes,
                RespondedAt = DateTime.UtcNow
            },
            new EventRsvp
            {
                EventId = 2,
                UserId = Guid.NewGuid(),
                Response = RsvpResponse.No,
                RespondedAt = DateTime.UtcNow
            });
        await context.SaveChangesAsync();
    }
}
