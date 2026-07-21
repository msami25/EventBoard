using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Models;
using EventBoard.Api.Services;
using EventBoard.Api.Repositories;
using EventBoard.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventBoard.Tests.UnitTests;

public class EventCreationServiceTests
{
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
            new EventRepository(context),
            new UserRepository(context),
            new CategoryRepository(context),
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

        public Task DeleteFileAsync(string? relativePath)
        {
            DeletedPath = relativePath;
            return Task.CompletedTask;
        }
    }
}
