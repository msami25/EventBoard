using EventBoard.Api.Models;

namespace EventBoard.Api.Dtos;

public sealed class MyEventResponseDto
{
    public int EventId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateTime Date { get; init; }
    public string? Location { get; init; }
    public string? Category { get; init; }
    public string? ImagePath { get; init; }
}

public sealed class MyRsvpResponseDto
{
    public int EventId { get; init; }
    public string Title { get; init; } = string.Empty;
    public DateTime Date { get; init; }
    public string? Location { get; init; }
    public string? Category { get; init; }
    public string? ImagePath { get; init; }
    public RsvpResponse Response { get; init; }
}
