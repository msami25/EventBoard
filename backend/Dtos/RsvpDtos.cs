using System.ComponentModel.DataAnnotations;
using EventBoard.Api.Models;

namespace EventBoard.Api.Dtos;

public sealed class UpsertRsvpRequestDto
{
    [Required]
    public RsvpResponse? Response { get; init; }
}

public sealed class RsvpResponseDto
{
    public int EventId { get; init; }
    public RsvpResponse Response { get; init; }
    public DateTime RespondedAt { get; init; }
}

public sealed class CurrentRsvpResponseDto
{
    public int EventId { get; init; }
    public RsvpResponse? Response { get; init; }
    public DateTime? RespondedAt { get; init; }
}

public sealed class RsvpCountsResponseDto
{
    public int YesCount { get; init; }
    public int MaybeCount { get; init; }
    public int NoCount { get; init; }
}

public sealed class RsvpUpdateResponseDto
{
    public required RsvpResponseDto Rsvp { get; init; }
    public required RsvpCountsResponseDto Counts { get; init; }
}
