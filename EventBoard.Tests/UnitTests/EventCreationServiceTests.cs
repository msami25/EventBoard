using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Models;
using EventBoard.Api.Services;
using EventBoard.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventBoard.Tests.UnitTests;

public class EventCreationServiceTests
{
    [Fact]
    public async Task SuccessfulCreation_RecordsStructuredApplicationEvent()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"SuccessfulEventCreation_{Guid.NewGuid()}")
            .Options;
        await using var context = new AppDbContext(options);
        var userId = Guid.NewGuid();
        context.Users.Add(new User
        {
            Id = userId,
            UserName = "Creator",
            Email = "creator@test.com",
            PasswordHash = "hash"
        });
        context.Categories.Add(new Category { Id = 1, Name = "Community" });
        await context.SaveChangesAsync();
        var logger = new RecordingLogger<EventCreationService>();
        var service = new EventCreationService(
            context,
            new RecordingStorageService(),
            logger);

        var result = await service.CreateAsync(userId, CreateRequest());

        Assert.Equal(EventCreationOutcome.Success, result.Outcome);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(result.Event!.Id, entry["EventId"]);
        Assert.Equal(1, entry["CategoryId"]);
        Assert.DoesNotContain("Password", entry.Keys);
        Assert.DoesNotContain("Token", entry.Keys);
    }

    [Fact]
    public async Task DatabaseFailure_RemovesNewlyUploadedImage()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"FailingEventCreation_{Guid.NewGuid()}")
            .Options;
        await using var context = new FailingSaveDbContext(options);
        var userId = Guid.NewGuid();
        context.Users.Add(new User
        {
            Id = userId,
            UserName = "Creator",
            Email = "creator@test.com",
            PasswordHash = "hash"
        });
        context.Categories.Add(new Category { Id = 1, Name = "Community" });
        await context.SaveChangesAsync();
        context.FailSaves = true;

        var storage = new RecordingStorageService();
        var service = new EventCreationService(
            context,
            storage,
            NullLogger<EventCreationService>.Instance);

        var result = await service.CreateAsync(userId, CreateRequest());

        Assert.Equal(EventCreationOutcome.PersistenceFailure, result.Outcome);
        Assert.Equal("/uploads/generated.png", storage.DeletedPath);
    }

    private static CreateEventRequestDto CreateRequest()
    {
        var bytes = EventCreationTestData.ValidPngBytes;
        return new CreateEventRequestDto
        {
            Title = "Test Event",
            Description = "Test description",
            Date = DateTimeOffset.UtcNow.AddDays(1),
            Location = "Test location",
            CategoryId = 1,
            Image = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "image", "event.png")
            {
                Headers = new HeaderDictionary(),
                ContentType = "image/png"
            }
        };
    }

    private sealed class FailingSaveDbContext : AppDbContext
    {
        public FailingSaveDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public bool FailSaves { get; set; }

        public override Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return FailSaves
                ? Task.FromException<int>(new DbUpdateException("Expected test failure."))
                : base.SaveChangesAsync(cancellationToken);
        }
    }

    private sealed class RecordingStorageService : IFileStorageService
    {
        public string? DeletedPath { get; private set; }

        public Task<FileUploadResultDto> UploadFileAsync(IFormFile file)
        {
            return Task.FromResult(FileUploadResultDto.Ok("/uploads/generated.png"));
        }

        public Task DeleteFileAsync(string relativePath)
        {
            DeletedPath = relativePath;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<IReadOnlyDictionary<string, object?>> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (state is not IEnumerable<KeyValuePair<string, object?>> properties)
            {
                return;
            }

            Entries.Add(properties.ToDictionary(
                property => property.Key,
                property => property.Value));
        }
    }
}
