using System;
using EventBoard.Api.Models;

namespace EventBoard.Tests.TestHelpers;

public static class TestDataFactory
{
    public static readonly Guid TestUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid SecondUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly int TestCategoryId = 1;

    public static Event GetValidEvent(int id = 1)
    {
        return new Event
        {
            Id = id,
            Title = "Tech Conference 2026",
            Description = "A major technology conference.",
            Date = DateTime.UtcNow.AddDays(10),
            Location = "Convention Center",
            CategoryId = TestCategoryId,
            OrganizerId = TestUserId
        };
    }

    // Example of a DTO (If you create an EventDto later)
    public static object GetValidEventDto()
    {
        return new
        {
            Title = "Tech Conference 2026",
            Description = "A major technology conference.",
            Date = DateTime.UtcNow.AddDays(10),
            Location = "Convention Center",
            CategoryId = 1,
            OrganizerId = Guid.NewGuid()
        };
    }

    public static object GetInvalidEventDto()
    {
        return new
        {
            Title = "", // Invalid: empty title
            Date = DateTime.UtcNow.AddDays(-1) // Invalid: past date
        };
    }
}
