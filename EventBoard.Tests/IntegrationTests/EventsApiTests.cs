using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;
using EventBoard.Api.Dtos;
using EventBoard.Api.Models;
using EventBoard.Tests.TestHelpers;

namespace EventBoard.Tests.IntegrationTests;

public class EventsApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public EventsApiTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetEvents_Returns200OK_WithEvents()
    {
        // Act
        var response = await _client.GetAsync("/api/events");
        
        // Assert
        response.EnsureSuccessStatusCode();
        var events = await response.Content.ReadFromJsonAsync<Event[]>();
        Assert.NotNull(events);
        Assert.True(events.Length >= 3); // Matches seeded data
    }

    [Fact]
    public async Task GetEventById_ValidId_Returns200OK()
    {
        // Act
        var response = await _client.GetAsync("/api/events/1");
        
        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Event>();
        Assert.Equal(1, result.Id);
    }

    [Fact]
    public async Task GetEventById_InvalidId_Returns404NotFound()
    {
        // Act
        var response = await _client.GetAsync("/api/events/999");
        
        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetDetailedEvents_AppliesFiltersAndReturnsBoundedDto()
    {
        var response = await _client.GetAsync(
            "/api/events/detailed?search=Other&page=1&pageSize=2");

        response.EnsureSuccessStatusCode();
        var result =
            await response.Content.ReadFromJsonAsync<DetailedEventListResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(1, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(1, result.TotalCount);
        var item = Assert.Single(result.Items);
        Assert.Equal("Other User Event", item.Title);
        Assert.Equal("Tech", item.CategoryName);
        Assert.Equal("SecondUser", item.OrganizerName);
    }

    [Fact]
    public async Task GetDetailedEvents_PageSizeAboveLimit_Returns400BadRequest()
    {
        var response = await _client.GetAsync(
            "/api/events/detailed?page=1&pageSize=201");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostEvent_AsAdmin_Returns201Created()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "Admin");
        using var request = EventCreationTestData.CreateValidRequest();

        // Act
        var response = await _client.PostAsync("/api/events", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PostEvent_UnauthorizedUser_Returns401Unauthorized()
    {
        // Arrange - No authorization header provided

        // Act
        using var request = EventCreationTestData.CreateValidRequest();
        var response = await _client.PostAsync("/api/events", request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostEvent_NormalUser_Returns201Created()
    {
        // Arrange - Setup a user without the "Admin" role
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "User");
        
        // Act
        using var request = EventCreationTestData.CreateValidRequest();
        var response = await _client.PostAsync("/api/events", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PutEvent_ValidIdAsAdmin_Returns204NoContent()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "Admin");
        var updatedEvent = TestDataFactory.GetValidEvent(1);
        updatedEvent.Title = "Updated Title";

        // Act
        var response = await _client.PutAsJsonAsync("/api/events/1", updatedEvent);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
