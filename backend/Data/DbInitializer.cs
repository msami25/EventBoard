using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace EventBoard.Api.Data;

public static class DbInitializer
{
    private const string AdminEmail = "admin@eventboard.com";

    public static async Task InitializeAsync(
        AppDbContext context,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var categories = await SeedCategoriesAsync(context, cancellationToken);
        var users = await SeedUsersAsync(context, configuration, cancellationToken);
        var events = await SeedEventsAsync(context, categories, users, cancellationToken);

        await SeedRsvpsAsync(context, events, users, cancellationToken);
        await SeedFavoritesAsync(context, events, users, cancellationToken);
    }

    private static async Task<List<Category>> SeedCategoriesAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        var categoryNames = new[] { "Technology", "Music", "Sports", "Business", "Art" };
        var categories = await context.Categories.ToListAsync(cancellationToken);

        foreach (var name in categoryNames)
        {
            if (categories.Any(category =>
                    string.Equals(category.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var category = new Category { Name = name };
            categories.Add(category);
            context.Categories.Add(category);
        }

        await context.SaveChangesAsync(cancellationToken);
        return categories;
    }

    private static async Task<List<User>> SeedUsersAsync(
        AppDbContext context,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var users = await context.Users.ToListAsync(cancellationToken);

        var admin = users.FirstOrDefault(user =>
            string.Equals(user.Email, AdminEmail, StringComparison.OrdinalIgnoreCase));

        if (admin == null)
        {
            var adminPassword = configuration["SeedData:AdminPassword"];
            if (string.IsNullOrWhiteSpace(adminPassword))
            {
                throw new InvalidOperationException(
                    "SeedData:AdminPassword must be supplied when creating the initial administrator.");
            }

            admin = new User
            {
                UserName = "admin",
                Email = AdminEmail,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
                Role = "Admin"
            };
            users.Add(admin);
            context.Users.Add(admin);
        }
        else
        {
            admin.UserName = "admin";
            admin.Role = "Admin";
        }

        var sampleUsers = new[]
        {
            new
            {
                Id = Guid.Parse("550e8400-e29b-41d4-a716-446655440000"),
                UserName = "alice",
                Email = "alice@example.com",
                Role = "User"
            },
            new
            {
                Id = Guid.Parse("6ba7b810-9dad-11d1-80b4-00c04fd430c8"),
                UserName = "bob",
                Email = "bob@example.com",
                Role = "Admin"
            },
            new
            {
                Id = Guid.Parse("7ba7b810-9dad-11d1-80b4-00c04fd430c8"),
                UserName = "charlie",
                Email = "charlie@example.com",
                Role = "User"
            }
        };

        foreach (var sampleUser in sampleUsers)
        {
            if (users.Any(user =>
                    string.Equals(user.Email, sampleUser.Email, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var configuredSamplePassword = configuration["SeedData:SampleUserPassword"];
            var samplePassword = string.IsNullOrWhiteSpace(configuredSamplePassword)
                ? Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                : configuredSamplePassword;
            var user = new User
            {
                Id = sampleUser.Id,
                UserName = sampleUser.UserName,
                Email = sampleUser.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(samplePassword),
                Role = sampleUser.Role
            };
            users.Add(user);
            context.Users.Add(user);
        }

        await context.SaveChangesAsync(cancellationToken);
        return users;
    }

    private static async Task<List<Event>> SeedEventsAsync(
        AppDbContext context,
        IReadOnlyCollection<Category> categories,
        IReadOnlyCollection<User> users,
        CancellationToken cancellationToken)
    {
        var events = await context.Events.ToListAsync(cancellationToken);
        if (events.Count > 0)
        {
            return events;
        }

        var sampleOrganizers = users
            .Where(user => user.Email is "alice@example.com" or "bob@example.com" or "charlie@example.com")
            .ToArray();

        if (categories.Count == 0 || sampleOrganizers.Length == 0)
        {
            return events;
        }

        var random = new Random(42);
        var eventNames = new[]
        {
            "Tech Conf", "Rock Fest", "Soccer Match", "Startup Pitch", "Art Exhibition",
            "Cloud Summit", "Jazz Night", "Marathon", "CEO Meetup", "Gallery Opening"
        };
        var cities = new[]
        {
            "London", "New York", "Tokyo", "Paris", "Berlin",
            "Sydney", "Rome", "Toronto", "Dubai", "Singapore"
        };
        var categoryList = categories.ToArray();

        for (var index = 0; index < eventNames.Length; index++)
        {
            events.Add(new Event
            {
                Title = eventNames[index],
                Description = $"Description for {eventNames[index]}",
                Date = DateTime.UtcNow.AddDays(random.Next(5, 60)),
                Location = cities[index],
                CategoryId = categoryList[index % categoryList.Length].Id,
                OrganizerId = sampleOrganizers[index % sampleOrganizers.Length].Id
            });
        }

        context.Events.AddRange(events);
        await context.SaveChangesAsync(cancellationToken);
        return events;
    }

    private static async Task SeedRsvpsAsync(
        AppDbContext context,
        IReadOnlyList<Event> events,
        IReadOnlyCollection<User> users,
        CancellationToken cancellationToken)
    {
        if (events.Count == 0 ||
            users.Count == 0 ||
            await context.EventRsvps.AnyAsync(cancellationToken))
        {
            return;
        }

        var random = new Random(42);
        var userList = users.ToArray();
        var rsvps = new List<EventRsvp>();

        for (var index = 0; index < 15; index++)
        {
            var eventId = events[random.Next(events.Count)].Id;
            var userId = userList[random.Next(userList.Length)].Id;

            if (rsvps.Any(rsvp => rsvp.EventId == eventId && rsvp.UserId == userId))
            {
                continue;
            }

            rsvps.Add(new EventRsvp
            {
                EventId = eventId,
                UserId = userId,
                RespondedAt = DateTime.UtcNow.AddDays(-random.Next(1, 10)),
                Response = (RsvpResponse)random.Next(3)
            });
        }

        context.EventRsvps.AddRange(rsvps);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedFavoritesAsync(
        AppDbContext context,
        IReadOnlyList<Event> events,
        IReadOnlyCollection<User> users,
        CancellationToken cancellationToken)
    {
        if (events.Count == 0 ||
            users.Count == 0 ||
            await context.EventFavorites.AnyAsync(cancellationToken))
        {
            return;
        }

        var random = new Random(84);
        var userList = users.ToArray();
        var favorites = new List<EventFavorite>();

        for (var index = 0; index < 8; index++)
        {
            var eventId = events[random.Next(events.Count)].Id;
            var userId = userList[random.Next(userList.Length)].Id;

            if (favorites.Any(favorite => favorite.EventId == eventId && favorite.UserId == userId))
            {
                continue;
            }

            favorites.Add(new EventFavorite
            {
                EventId = eventId,
                UserId = userId,
                AddedAt = DateTime.UtcNow.AddDays(-random.Next(1, 5))
            });
        }

        context.EventFavorites.AddRange(favorites);
        await context.SaveChangesAsync(cancellationToken);
    }
}
