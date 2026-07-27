using EventBoard.Api.Models;

namespace EventBoard.Api.Dtos;

public sealed class AdminUserResponseDto
{
    public Guid Id { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public bool IsDisabled { get; init; }

    public static AdminUserResponseDto FromEntity(User user) => new()
    {
        Id = user.Id,
        UserName = user.UserName,
        Email = user.Email,
        Role = user.Role,
        IsDisabled = user.IsDisabled
    };
}

public sealed class UserSummaryResponseDto
{
    public Guid Id { get; init; }
    public string UserName { get; init; } = string.Empty;

    public static UserSummaryResponseDto? FromEntity(User? user) => user == null
        ? null
        : new UserSummaryResponseDto
        {
            Id = user.Id,
            UserName = user.UserName
        };
}

public sealed class CategoryResponseDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;

    public static CategoryResponseDto? FromEntity(Category? category) => category == null
        ? null
        : new CategoryResponseDto
        {
            Id = category.Id,
            Name = category.Name
        };
}

public sealed class EventResponseDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateTime Date { get; init; }
    public string? Location { get; init; }
    public string? ImagePath { get; init; }
    public int CategoryId { get; init; }
    public Guid OrganizerId { get; init; }
    public CategoryResponseDto? Category { get; init; }
    public UserSummaryResponseDto? Organizer { get; init; }

    public static EventResponseDto FromEntity(Event @event) => new()
    {
        Id = @event.Id,
        Title = @event.Title,
        Description = @event.Description,
        Date = @event.Date,
        Location = @event.Location,
        ImagePath = @event.ImagePath,
        CategoryId = @event.CategoryId,
        OrganizerId = @event.OrganizerId,
        Category = CategoryResponseDto.FromEntity(@event.Category),
        Organizer = UserSummaryResponseDto.FromEntity(@event.Organizer)
    };
}

public sealed class DetailedEventListResponseDto
{
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public IReadOnlyList<DetailedEventResponseDto> Items { get; init; } =
        Array.Empty<DetailedEventResponseDto>();
}

public sealed class DetailedEventResponseDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public DateTime Date { get; init; }
    public string? Location { get; init; }
    public int CategoryId { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public Guid OrganizerId { get; init; }
    public string OrganizerName { get; init; } = string.Empty;
    public int YesCount { get; init; }
    public int MaybeCount { get; init; }
    public int NoCount { get; init; }
}

public sealed class AdminRsvpResponseDto
{
    public int Id { get; init; }
    public int EventId { get; init; }
    public string? EventTitle { get; init; }
    public Guid UserId { get; init; }
    public string? UserName { get; init; }
    public string? UserEmail { get; init; }
    public DateTime RespondedAt { get; init; }
    public RsvpResponse Response { get; init; }
}
