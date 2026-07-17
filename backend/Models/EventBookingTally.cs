namespace EventBoard.Api.Models;

/// <summary>
/// DTO for the ADO.NET booking tally report query.
/// </summary>
public class EventBookingTally
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int BookingCount { get; set; }
}
