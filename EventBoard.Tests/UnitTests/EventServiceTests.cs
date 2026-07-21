using EventBoard.Api.Dtos;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Models;
using EventBoard.Api.Services;
using EventBoard.Tests.TestHelpers;
using Moq;

namespace EventBoard.Tests.UnitTests;

public class EventServiceTests
{
    private readonly Mock<IEventRepository> _eventRepository = new();
    private readonly Mock<ICategoryRepository> _categoryRepository = new();
    private readonly Mock<IFileStorageService> _fileStorageService = new();
    private readonly EventService _service;

    public EventServiceTests()
    {
        _service = new EventService(
            _eventRepository.Object,
            _categoryRepository.Object,
            _fileStorageService.Object);
    }

    [Fact]
    public async Task GetAllAsync_MapsEventsToSafeResponseDtos()
    {
        var @event = TestDataFactory.GetValidEvent();
        @event.Organizer = new User
        {
            Id = TestDataFactory.TestUserId,
            UserName = "Organizer",
            Email = "organizer@test.com",
            PasswordHash = "secret-hash",
            Role = "Admin"
        };
        _eventRepository
            .Setup(repository => repository.GetAllAsync(CancellationToken.None))
            .ReturnsAsync(new List<Event> { @event });

        var result = await _service.GetAllAsync();

        var response = Assert.Single(result);
        Assert.Equal(@event.Id, response.Id);
        Assert.Equal("Organizer", response.Organizer!.UserName);
        Assert.IsType<UserSummaryResponseDto>(response.Organizer);
    }

    [Fact]
    public async Task GetByIdAsync_MissingEvent_ReturnsNull()
    {
        _eventRepository
            .Setup(repository => repository.GetByIdAsync(999, CancellationToken.None))
            .ReturnsAsync((Event?)null);

        Assert.Null(await _service.GetByIdAsync(999));
    }

    [Fact]
    public async Task UpdateAsync_ChangesOnlyPermittedFields()
    {
        var @event = TestDataFactory.GetValidEvent();
        var originalOrganizerId = @event.OrganizerId;
        @event.ImagePath = "/uploads/original.png";
        var request = new UpdateEventRequestDto
        {
            Title = " Updated title ",
            Description = " Updated description ",
            Date = DateTime.UtcNow.AddDays(20),
            Location = " Updated location ",
            CategoryId = 2
        };
        _eventRepository
            .Setup(repository => repository.GetTrackedByIdAsync(@event.Id, CancellationToken.None))
            .ReturnsAsync(@event);
        _categoryRepository
            .Setup(repository => repository.GetByIdAsync(2, CancellationToken.None))
            .ReturnsAsync(new Category { Id = 2, Name = "Updated" });

        var result = await _service.UpdateAsync(@event.Id, request);

        Assert.Equal(EventMutationOutcome.Success, result.Outcome);
        Assert.Equal("Updated title", @event.Title);
        Assert.Equal(originalOrganizerId, @event.OrganizerId);
        Assert.Equal("/uploads/original.png", @event.ImagePath);
        _eventRepository.Verify(
            repository => repository.SaveChangesAsync(CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_UnsupportedCategory_IsRejected()
    {
        var @event = TestDataFactory.GetValidEvent();
        _eventRepository
            .Setup(repository => repository.GetTrackedByIdAsync(@event.Id, CancellationToken.None))
            .ReturnsAsync(@event);
        _categoryRepository
            .Setup(repository => repository.GetByIdAsync(99, CancellationToken.None))
            .ReturnsAsync((Category?)null);

        var result = await _service.UpdateAsync(@event.Id, new UpdateEventRequestDto
        {
            Title = "Title",
            Date = DateTime.UtcNow.AddDays(1),
            CategoryId = 99
        });

        Assert.Equal(EventMutationOutcome.InvalidCategory, result.Outcome);
        _eventRepository.Verify(
            repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ExistingEvent_UsesRepository()
    {
        var @event = TestDataFactory.GetValidEvent();
        @event.ImagePath = "/uploads/event.png";
        _eventRepository
            .Setup(repository => repository.GetTrackedByIdAsync(@event.Id, CancellationToken.None))
            .ReturnsAsync(@event);

        Assert.True(await _service.DeleteAsync(@event.Id));
        _eventRepository.Verify(
            repository => repository.DeleteAsync(@event, CancellationToken.None),
            Times.Once);
        _fileStorageService.Verify(
            service => service.DeleteFileAsync(@event.ImagePath),
            Times.Once);
    }

    [Fact]
    public async Task UpdateImagePathAsync_DeletesPreviousImageAfterDatabaseUpdate()
    {
        var @event = TestDataFactory.GetValidEvent();
        @event.ImagePath = "/uploads/previous.png";
        _eventRepository
            .Setup(repository => repository.GetTrackedByIdAsync(@event.Id, CancellationToken.None))
            .ReturnsAsync(@event);

        Assert.True(await _service.UpdateImagePathAsync(@event.Id, "/uploads/new.png"));

        _eventRepository.Verify(
            repository => repository.SaveChangesAsync(CancellationToken.None),
            Times.Once);
        _fileStorageService.Verify(
            service => service.DeleteFileAsync("/uploads/previous.png"),
            Times.Once);
    }

    [Fact]
    public async Task UpdateImagePathAsync_DatabaseFailure_DoesNotDeletePreviousImage()
    {
        var @event = TestDataFactory.GetValidEvent();
        @event.ImagePath = "/uploads/previous.png";
        _eventRepository
            .Setup(repository => repository.GetTrackedByIdAsync(@event.Id, CancellationToken.None))
            .ReturnsAsync(@event);
        _eventRepository
            .Setup(repository => repository.SaveChangesAsync(CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException("Persistence failed."));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.UpdateImagePathAsync(@event.Id, "/uploads/new.png"));

        _fileStorageService.Verify(
            service => service.DeleteFileAsync(It.IsAny<string?>()),
            Times.Never);
    }
}
