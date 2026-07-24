using System.Net;

namespace EventBoard.Tests.IntegrationTests;

public class MonitoringApiTests
{
    [Fact]
    public async Task HealthCheck_ReturnsHealthyWithRequestIdentifier()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("X-Request-ID", out var values));
        Assert.False(string.IsNullOrWhiteSpace(Assert.Single(values)));
    }

    [Fact]
    public async Task ApiRequest_ReturnsDistinctRequestIdentifier()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var first = await client.GetAsync("/api/events");
        var second = await client.GetAsync("/api/events");

        first.EnsureSuccessStatusCode();
        second.EnsureSuccessStatusCode();
        var firstRequestId = Assert.Single(
            first.Headers.GetValues("X-Request-ID"));
        var secondRequestId = Assert.Single(
            second.Headers.GetValues("X-Request-ID"));
        Assert.NotEqual(firstRequestId, secondRequestId);
    }
}
