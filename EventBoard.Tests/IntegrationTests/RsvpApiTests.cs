using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventBoard.Tests.IntegrationTests;

public class RsvpApiTests
{
    [Fact]
    public async Task Post_CreatesRsvp_AndGetReturnsCurrentSelection()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.PostAsJsonAsync(
            "/api/events/1/rsvp",
            new { response = "Yes" });

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<RsvpUpdateResponseDto>();
        Assert.Equal(RsvpResponse.Yes, result!.Rsvp.Response);

        var current = await client.GetFromJsonAsync<CurrentRsvpResponseDto>("/api/events/1/rsvp");
        Assert.Equal(RsvpResponse.Yes, current!.Response);
    }

    [Fact]
    public async Task Put_UpdatesExistingRsvp()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());
        await client.PostAsJsonAsync("/api/events/1/rsvp", new { response = "Yes" });

        var response = await client.PutAsJsonAsync(
            "/api/events/1/rsvp",
            new { response = "Maybe" });

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<RsvpUpdateResponseDto>();
        Assert.Equal(RsvpResponse.Maybe, result!.Rsvp.Response);
        Assert.Equal(1, result.Counts.MaybeCount);
        Assert.Equal(0, result.Counts.YesCount);
    }

    [Fact]
    public async Task RepeatedSubmission_DoesNotCreateDuplicate()
    {
        await using var factory = new CustomWebApplicationFactory();
        var userId = Guid.NewGuid();
        using var client = CreateAuthenticatedClient(factory, userId);

        await client.PostAsJsonAsync("/api/events/1/rsvp", new { response = "No" });
        await client.PostAsJsonAsync("/api/events/1/rsvp", new { response = "Yes" });

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var rsvps = await context.EventRsvps
            .Where(rsvp => rsvp.EventId == 1 && rsvp.UserId == userId)
            .ToListAsync();
        var rsvp = Assert.Single(rsvps);
        Assert.Equal(RsvpResponse.Yes, rsvp.Response);
    }

    [Fact]
    public async Task Counts_ReturnCorrectYesMaybeAndNoTotals()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var yesClient = CreateAuthenticatedClient(factory, Guid.NewGuid());
        using var maybeClient = CreateAuthenticatedClient(factory, Guid.NewGuid());
        using var noClient = CreateAuthenticatedClient(factory, Guid.NewGuid());

        await yesClient.PutAsJsonAsync("/api/events/1/rsvp", new { response = "Yes" });
        await maybeClient.PutAsJsonAsync("/api/events/1/rsvp", new { response = "Maybe" });
        await noClient.PutAsJsonAsync("/api/events/1/rsvp", new { response = "No" });

        var counts = await yesClient.GetFromJsonAsync<RsvpCountsResponseDto>(
            "/api/events/1/rsvp/counts");

        Assert.Equal(1, counts!.YesCount);
        Assert.Equal(1, counts.MaybeCount);
        Assert.Equal(1, counts.NoCount);
    }

    [Theory]
    [InlineData("GET", "/api/events/1/rsvp")]
    [InlineData("GET", "/api/events/1/rsvp/counts")]
    [InlineData("POST", "/api/events/1/rsvp")]
    [InlineData("PUT", "/api/events/1/rsvp")]
    public async Task AnonymousRequests_Return401(string method, string url)
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new { response = "Yes" });
        }

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static HttpClient CreateAuthenticatedClient(
        CustomWebApplicationFactory factory,
        Guid userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "User");
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return client;
    }
}
