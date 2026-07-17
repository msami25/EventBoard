using EventBoard.Api.Models;

namespace EventBoard.Api.Dtos;

public sealed class AdminUserResponseDto
{
    public Guid Id { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;

    public static AdminUserResponseDto FromEntity(User user) => new()
    {
        Id = user.Id,
        UserName = user.UserName,
        Email = user.Email,
        Role = user.Role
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

public sealed class BookingResponseDto
{
    public int Id { get; init; }
    public int EventId { get; init; }
    public Guid UserId { get; init; }
    public DateTime BookingDate { get; init; }
    public BookingStatus Status { get; init; }
    public EventResponseDto? Event { get; init; }
    public UserSummaryResponseDto? User { get; init; }

    public static BookingResponseDto FromEntity(EventBooking booking) => new()
    {
        Id = booking.Id,
        EventId = booking.EventId,
        UserId = booking.UserId,
        BookingDate = booking.BookingDate,
        Status = booking.Status,
        Event = booking.Event == null ? null : EventResponseDto.FromEntity(booking.Event),
        User = UserSummaryResponseDto.FromEntity(booking.User)
    };
}
