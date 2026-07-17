namespace EventBoard.Api.Models;

public class EventRsvpTally
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int RsvpCount { get; set; }
}
