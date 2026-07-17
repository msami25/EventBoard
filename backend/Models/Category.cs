namespace EventBoard.Api.Models;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Navigation
    public ICollection<Event> Events { get; set; } = new List<Event>();
}
