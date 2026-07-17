using EventBoard.Api.Data;
using EventBoard.Api.Models;
using EventBoard.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace EventBoard.Tests.UnitTests;

public class RsvpServiceTests
{
    [Fact]
    public async Task UpsertAsync_CreatesOneRsvp()
    {
        await using var context = CreateContext();
        var service = new RsvpService(context);
        var userId = Guid.NewGuid();

        var result = await service.UpsertAsync(1, userId, RsvpResponse.Yes);

        Assert.Equal(RsvpResponse.Yes, result.Rsvp.Response);
        Assert.Equal(1, result.Counts.YesCount);
        Assert.Single(await context.EventRsvps.ToListAsync());
    }

    [Fact]
    public async Task UpsertAsync_UpdatesExistingRsvpWithoutCreatingDuplicate()
    {
        await using var context = CreateContext();
        var service = new RsvpService(context);
        var userId = Guid.NewGuid();

        await service.UpsertAsync(1, userId, RsvpResponse.Yes);
        var result = await service.UpsertAsync(1, userId, RsvpResponse.Maybe);

        var rsvp = Assert.Single(await context.EventRsvps.ToListAsync());
        Assert.Equal(RsvpResponse.Maybe, rsvp.Response);
        Assert.Equal(0, result.Counts.YesCount);
        Assert.Equal(1, result.Counts.MaybeCount);
    }

    [Fact]
    public async Task GetCountsAsync_ReturnsCountsForEveryResponse()
    {
        await using var context = CreateContext();
        context.EventRsvps.AddRange(
            CreateRsvp(RsvpResponse.Yes),
            CreateRsvp(RsvpResponse.Yes),
            CreateRsvp(RsvpResponse.Maybe),
            CreateRsvp(RsvpResponse.No));
        await context.SaveChangesAsync();
        var service = new RsvpService(context);

        var result = await service.GetCountsAsync(1);

        Assert.Equal(2, result.YesCount);
        Assert.Equal(1, result.MaybeCount);
        Assert.Equal(1, result.NoCount);
    }

    [Fact]
    public void Model_HasUniqueIndexForEventAndUser()
    {
        using var context = CreateContext();
        var entityType = context.Model.FindEntityType(typeof(EventRsvp));

        var index = Assert.Single(entityType!.GetIndexes(), candidate =>
            candidate.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { nameof(EventRsvp.EventId), nameof(EventRsvp.UserId) }));

        Assert.True(index.IsUnique);
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"RsvpServiceTests_{Guid.NewGuid():N}")
            .Options;
        var context = new AppDbContext(options);
        context.Events.Add(new Event
        {
            Id = 1,
            Title = "Test Event",
            Date = DateTime.UtcNow.AddDays(1),
            CategoryId = 1,
            OrganizerId = Guid.NewGuid()
        });
        context.SaveChanges();
        return context;
    }

    private static EventRsvp CreateRsvp(RsvpResponse response) => new()
    {
        EventId = 1,
        UserId = Guid.NewGuid(),
        Response = response,
        RespondedAt = DateTime.UtcNow
    };
}
