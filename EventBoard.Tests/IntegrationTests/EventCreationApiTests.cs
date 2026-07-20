using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventBoard.Tests.IntegrationTests;

public class EventCreationApiTests
{
    [Fact]
    public async Task NormalUser_CreatesPublicEventOwnedOnlyByAuthenticatedIdentity()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateClient(factory, "User", TestDataFactory.SecondUserId);
        using var request = EventCreationTestData.CreateValidRequest(
            title: "  Neighborhood Cleanup  ",
            description: "  Help clean the park.  ",
            location: "  Riverside Park  ",
            fileName: "../../client-name.png",
            organizerId: TestDataFactory.TestUserId);

        var response = await client.PostAsync("/api/events", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<EventResponseDto>();
        Assert.NotNull(created);
        Assert.Equal("Neighborhood Cleanup", created.Title);
        Assert.Equal(TestDataFactory.SecondUserId, created.OrganizerId);
        Assert.Equal("SecondUser", created.Organizer!.UserName);
        Assert.StartsWith("/uploads/", created.ImagePath);
        Assert.EndsWith(".png", created.ImagePath);
        Assert.DoesNotContain("client-name", created.ImagePath);
        Assert.Equal($"/api/Events/{created.Id}", response.Headers.Location?.AbsolutePath);

        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var persisted = await context.Events.SingleAsync(@event => @event.Id == created.Id);
            Assert.Equal(TestDataFactory.SecondUserId, persisted.OrganizerId);
            Assert.Equal(created.ImagePath, persisted.ImagePath);
        }

        var publicEvents = await client.GetFromJsonAsync<EventResponseDto[]>("/api/events");
        Assert.Contains(publicEvents!, @event => @event.Id == created.Id);
        var detail = await client.GetFromJsonAsync<EventResponseDto>($"/api/events/{created.Id}");
        Assert.Equal(created.Id, detail!.Id);

        var ownEvents = await client.GetFromJsonAsync<MyEventResponseDto[]>("/api/users/me/events");
        Assert.Contains(ownEvents!, @event => @event.EventId == created.Id);

        using var otherClient = CreateClient(factory, "Admin", TestDataFactory.TestUserId);
        var otherEvents = await otherClient.GetFromJsonAsync<MyEventResponseDto[]>("/api/users/me/events");
        Assert.DoesNotContain(otherEvents!, @event => @event.EventId == created.Id);

        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("refreshToken", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("authenticationVersion", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Admin_CanCreateEvent()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateClient(factory, "Admin", TestDataFactory.TestUserId);
        using var request = EventCreationTestData.CreateValidRequest(title: "Admin Event");

        var response = await client.PostAsync("/api/events", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousCaller_Receives401()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = EventCreationTestData.CreateValidRequest();

        var response = await client.PostAsync("/api/events", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DisabledUser_CannotCreateEvent()
    {
        await using var factory = new CustomWebApplicationFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await context.Users.FindAsync(TestDataFactory.SecondUserId);
            user!.IsDisabled = true;
            await context.SaveChangesAsync();
        }
        using var client = CreateClient(factory, "User", TestDataFactory.SecondUserId);
        using var request = EventCreationTestData.CreateValidRequest();

        var response = await client.PostAsync("/api/events", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("missing-title")]
    [InlineData("whitespace-title")]
    [InlineData("missing-description")]
    [InlineData("whitespace-description")]
    [InlineData("missing-date")]
    [InlineData("invalid-date")]
    [InlineData("past-date")]
    [InlineData("missing-location")]
    [InlineData("whitespace-location")]
    [InlineData("invalid-category")]
    [InlineData("missing-image")]
    public async Task InvalidEventData_Returns400(string scenario)
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateClient(factory, "User", TestDataFactory.SecondUserId);
        using var request = scenario switch
        {
            "missing-title" => EventCreationTestData.CreateValidRequest(title: null),
            "whitespace-title" => EventCreationTestData.CreateValidRequest(title: "   "),
            "missing-description" => EventCreationTestData.CreateValidRequest(description: null),
            "whitespace-description" => EventCreationTestData.CreateValidRequest(description: "   "),
            "missing-date" => EventCreationTestData.CreateValidRequest(includeDate: false),
            "invalid-date" => EventCreationTestData.CreateValidRequest(date: "not-a-date"),
            "past-date" => EventCreationTestData.CreateValidRequest(
                date: DateTimeOffset.UtcNow.AddDays(-1).ToString("O")),
            "missing-location" => EventCreationTestData.CreateValidRequest(location: null),
            "whitespace-location" => EventCreationTestData.CreateValidRequest(location: "   "),
            "invalid-category" => EventCreationTestData.CreateValidRequest(categoryId: "999"),
            "missing-image" => EventCreationTestData.CreateValidRequest(includeImage: false),
            _ => throw new InvalidOperationException("Unknown validation scenario.")
        };

        var response = await client.PostAsync("/api/events", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("event.exe", "image/png", true)]
    [InlineData("event.png", "application/octet-stream", true)]
    [InlineData("event.png", "image/png", false)]
    public async Task UnsafeImage_Returns400(
        string fileName,
        string contentType,
        bool validSignature)
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateClient(factory, "User", TestDataFactory.SecondUserId);
        using var request = EventCreationTestData.CreateValidRequest(
            imageBytes: validSignature ? EventCreationTestData.ValidPngBytes : new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 },
            fileName: fileName,
            contentType: contentType);

        var response = await client.PostAsync("/api/events", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task OversizedImage_Returns400()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateClient(factory, "User", TestDataFactory.SecondUserId);
        var bytes = new byte[5 * 1024 * 1024 + 1];
        EventCreationTestData.ValidPngBytes.CopyTo(bytes, 0);
        using var request = EventCreationTestData.CreateValidRequest(imageBytes: bytes);

        var response = await client.PostAsync("/api/events", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static HttpClient CreateClient(
        CustomWebApplicationFactory factory,
        string role,
        Guid userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", role);
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return client;
    }
}
