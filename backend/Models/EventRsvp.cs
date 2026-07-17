namespace EventBoard.Api.Models;

public class EventRsvp
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Guid UserId { get; set; }
    public DateTime RespondedAt { get; set; }
    public RsvpResponse Response { get; set; }

    public Event? Event { get; set; }
    public User? User { get; set; }
}
