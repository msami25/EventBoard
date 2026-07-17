using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EventBoard.Api.Data;

public static class DbInitializer
{
    public static void Initialize(IServiceProvider serviceProvider)
    {
        using var context = new AppDbContext(serviceProvider.GetRequiredService<DbContextOptions<AppDbContext>>());
        
        // Guard: check if we can connect to the database
        if (!context.Database.CanConnect())
        {
            throw new Exception("Cannot connect to database.");
        }

        // Only seed if no Categories exist to keep it idempotent
        if (context.Categories.Any())
        {
            return;
        }

        using var transaction = context.Database.BeginTransaction();

        try
        {
            // Seed Categories (5)
            var categories = new[]
            {
                new Category { Name = "Technology" },
                new Category { Name = "Music" },
                new Category { Name = "Sports" },
                new Category { Name = "Business" },
                new Category { Name = "Art" }
            };
            context.Categories.AddRange(categories);
            context.SaveChanges();

            // Seed Users (3)
            var users = new[]
            {
                new User
                {
                    Id = Guid.Parse("550e8400-e29b-41d4-a716-446655440000"),
                    UserName = "alice",
                    Email = "alice@example.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
                    Role = "User"
                },
                new User
                {
                    Id = Guid.Parse("6ba7b810-9dad-11d1-80b4-00c04fd430c8"),
                    UserName = "bob",
                    Email = "bob@example.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
                    Role = "Admin"
                },
                new User
                {
                    Id = Guid.Parse("7ba7b810-9dad-11d1-80b4-00c04fd430c8"),
                    UserName = "charlie",
                    Email = "charlie@example.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
                    Role = "User"
                }
            };
            context.Users.AddRange(users);
            context.SaveChanges();

            // Seed Events (10)
            var events = new List<Event>();
            var rnd = new Random(42); // deterministic random
            var eventNames = new[] { "Tech Conf", "Rock Fest", "Soccer Match", "Startup Pitch", "Art Exhibition", "Cloud Summit", "Jazz Night", "Marathon", "CEO Meetup", "Gallery Opening" };
            var cities = new[] { "London", "New York", "Tokyo", "Paris", "Berlin", "Sydney", "Rome", "Toronto", "Dubai", "Singapore" };
            for (int i = 0; i < 10; i++)
            {
                events.Add(new Event
                {
                    Title = eventNames[i],
                    Description = $"Description for {eventNames[i]}",
                    Date = DateTime.UtcNow.AddDays(rnd.Next(5, 60)),
                    Location = cities[i % cities.Length],
                    CategoryId = categories[i % categories.Length].Id,
                    OrganizerId = users[i % users.Length].Id
                });
            }
            context.Events.AddRange(events);
            context.SaveChanges();

            // Seed EventBookings (~15)
            var bookings = new List<EventBooking>();
            for (int i = 0; i < 15; i++)
            {
                var eventId = events[rnd.Next(events.Count)].Id;
                var userId = users[rnd.Next(users.Length)].Id;
                
                // Avoid duplicate bookings for same user & event to be clean, though not strictly constrained
                if (!bookings.Any(b => b.EventId == eventId && b.UserId == userId))
                {
                    bookings.Add(new EventBooking
                    {
                        EventId = eventId,
                        UserId = userId,
                        BookingDate = DateTime.UtcNow.AddDays(-rnd.Next(1, 10)),
                        Status = (BookingStatus)rnd.Next(3) // 0=Pending, 1=Confirmed, 2=Cancelled
                    });
                }
            }
            context.EventBookings.AddRange(bookings);
            context.SaveChanges();

            // Seed EventFavorites (~8)
            var favorites = new List<EventFavorite>();
            for (int i = 0; i < 8; i++)
            {
                var eventId = events[rnd.Next(events.Count)].Id;
                var userId = users[rnd.Next(users.Length)].Id;
                
                if (!favorites.Any(f => f.EventId == eventId && f.UserId == userId))
                {
                    favorites.Add(new EventFavorite
                    {
                        EventId = eventId,
                        UserId = userId,
                        AddedAt = DateTime.UtcNow.AddDays(-rnd.Next(1, 5))
                    });
                }
            }
            context.EventFavorites.AddRange(favorites);
            context.SaveChanges();

            transaction.Commit();
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            throw new Exception("Seeding database failed.", ex);
        }
    }
}
