namespace EventBoard.Api.Models;

public class EventFavorite
{
    public Guid UserId { get; set; }
    public int EventId { get; set; }
    public DateTime AddedAt { get; set; }

    // Navigation
    public User? User { get; set; }
    public Event? Event { get; set; }
}
