using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Api.Models;
using EventBoard.Api.Services;
using EventBoard.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EventBoard.Tests.IntegrationTests;

public class ProductionSecurityHardeningTests
{
    public static IEnumerable<object[]> AdminEndpoints()
    {
        yield return new object[] { HttpMethod.Get, "/api/admin/statistics" };
        yield return new object[] { HttpMethod.Get, "/api/admin/users" };
        yield return new object[] { HttpMethod.Get, "/api/rsvps" };
        yield return new object[]
        {
            HttpMethod.Get,
            "/api/reports/rsvp-tallies?startDate=2026-01-01&endDate=2026-12-31"
        };
        yield return new object[] { HttpMethod.Delete, "/api/events/1" };
        yield return new object[] { HttpMethod.Delete, "/api/categories/1" };
        yield return new object[] { HttpMethod.Post, "/api/categories" };
        yield return new object[] { HttpMethod.Put, "/api/events/1" };
        yield return new object[] { HttpMethod.Post, "/api/events/1/upload-image" };
        yield return new object[]
        {
            HttpMethod.Patch,
            $"/api/admin/users/{TestDataFactory.SecondUserId}/role"
        };
        yield return new object[]
        {
            HttpMethod.Patch,
            $"/api/admin/users/{TestDataFactory.SecondUserId}/status"
        };
    }

    [Theory]
    [MemberData(nameof(AdminEndpoints))]
    public async Task AdminEndpoints_RejectAnonymousAndNonAdminCallers(
        HttpMethod method,
        string url)
    {
        await using var factory = new CustomWebApplicationFactory();

        using var anonymousClient = factory.CreateClient();
        using var anonymousRequest = new HttpRequestMessage(method, url);
        AddRequestContent(anonymousRequest, url);
        var anonymousResponse = await anonymousClient.SendAsync(anonymousRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        using var userClient = factory.CreateClient();
        userClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Test", "User");
        using var userRequest = new HttpRequestMessage(method, url);
        AddRequestContent(userRequest, url);
        var userResponse = await userClient.SendAsync(userRequest);
        Assert.Equal(HttpStatusCode.Forbidden, userResponse.StatusCode);
    }

    [Fact]
    public async Task RsvpReport_HandlesSqlInjectionLikeStoredTextWithoutExecutingIt()
    {
        const string injectionLikeTitle = "Quarterly report'; DROP TABLE Events;--";
        await using var factory = new CustomWebApplicationFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var @event = await context.Events.SingleAsync(candidate => candidate.Id == 1);
            @event.Title = injectionLikeTitle;
            context.EventRsvps.Add(new EventRsvp
            {
                EventId = @event.Id,
                UserId = TestDataFactory.SecondUserId,
                Response = RsvpResponse.Yes,
                RespondedAt = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc)
            });
            await context.SaveChangesAsync();
        }

        using var client = CreateAdminClient(factory);
        var response = await client.GetAsync(
            "/api/reports/rsvp-tallies?startDate=2026-01-01&endDate=2026-12-31");

        response.EnsureSuccessStatusCode();
        var tallies = await response.Content.ReadFromJsonAsync<EventRsvpTally[]>();
        var tally = Assert.Single(tallies!, candidate => candidate.EventId == 1);
        Assert.Equal(injectionLikeTitle, tally.Title);
        Assert.Equal(1, tally.RsvpCount);

        using var verificationScope = factory.Services.CreateScope();
        var verificationContext =
            verificationScope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await verificationContext.Events.AnyAsync());
    }

    [Fact]
    public async Task PublicEventContent_RoundTripsAsInertTextWithoutRawHtmlInJson()
    {
        const string xssPayload = "<img src=x onerror=alert('xss')><script>alert(1)</script>";
        await using var factory = new CustomWebApplicationFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var storedEvent = await context.Events.SingleAsync(candidate => candidate.Id == 1);
            storedEvent.Title = xssPayload;
            storedEvent.Description = xssPayload;
            storedEvent.Location = xssPayload;
            await context.SaveChangesAsync();
        }
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/events/1");

        response.EnsureSuccessStatusCode();
        var returnedEvent = await response.Content.ReadFromJsonAsync<EventResponseDto>();
        Assert.Equal(xssPayload, returnedEvent!.Title);
        Assert.Equal(xssPayload, returnedEvent.Description);
        Assert.Equal(xssPayload, returnedEvent.Location);
        Assert.Equal(
            "application/json",
            response.Content.Headers.ContentType?.MediaType);
        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("&lt;", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RsvpLookup_CannotReadAnotherUsersResponseByChangingClientInput()
    {
        await using var factory = new CustomWebApplicationFactory();
        using (var scope = factory.Services.CreateScope())
        {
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
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Test", "User");
        client.DefaultRequestHeaders.Add(
            "X-Test-User-Id",
            TestDataFactory.TestUserId.ToString());

        var response = await client.GetAsync(
            $"/api/events/1/rsvp?userId={TestDataFactory.SecondUserId}");

        response.EnsureSuccessStatusCode();
        var current = await response.Content.ReadFromJsonAsync<CurrentRsvpResponseDto>();
        Assert.Null(current!.Response);
    }

    [Fact]
    public async Task ProductionUnhandledException_ReturnsGenericProblemDetails()
    {
        await using var factory = new ProductionFailureWebApplicationFactory();
        using var client = CreateAdminClient(factory);

        var response = await client.GetAsync("/api/admin/statistics");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("An unexpected error occurred.", problem!.Title);
        Assert.Null(problem.Detail);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Sensitive failure detail", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("stack", body, StringComparison.OrdinalIgnoreCase);
    }

    private static HttpClient CreateAdminClient(CustomWebApplicationFactory factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Test", "Admin");
        return client;
    }

    private static void AddRequestContent(HttpRequestMessage request, string url)
    {
        if (request.Method == HttpMethod.Post && url == "/api/categories")
        {
            request.Content = JsonContent.Create(new { name = "Security" });
        }
        else if (request.Method == HttpMethod.Put)
        {
            request.Content = JsonContent.Create(TestDataFactory.GetValidEvent());
        }
        else if (request.Method == HttpMethod.Patch && url.EndsWith("/role"))
        {
            request.Content = JsonContent.Create(new { role = "Admin" });
        }
        else if (request.Method == HttpMethod.Patch && url.EndsWith("/status"))
        {
            request.Content = JsonContent.Create(new { isDisabled = true });
        }
        else if (request.Method == HttpMethod.Post)
        {
            request.Content = new MultipartFormDataContent();
        }
    }
}

public sealed class ProductionFailureWebApplicationFactory
    : CustomWebApplicationFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseEnvironment("Production");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DatabaseInitialization:Enabled"] = "false"
            });
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IAdminStatisticsService>();
            services.AddScoped<IAdminStatisticsService, ThrowingStatisticsService>();
        });
    }

    private sealed class ThrowingStatisticsService : IAdminStatisticsService
    {
        public Task<AdminStatisticsDashboardDto> GetDashboardAsync(
            CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("Sensitive failure detail");
        }
    }
}
