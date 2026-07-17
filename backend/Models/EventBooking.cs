namespace EventBoard.Api.Models;

public class EventBooking
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Guid UserId { get; set; }
    public DateTime BookingDate { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    // Navigation
    public Event? Event { get; set; }
    public User? User { get; set; }
}
