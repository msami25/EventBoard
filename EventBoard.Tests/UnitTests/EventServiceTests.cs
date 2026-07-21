using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Moq;
using Xunit;
using EventBoard.Api.Models;
using EventBoard.Api.Interfaces; // Assuming IEventRepository lives here
using EventBoard.Api.Services;   // Assuming EventService lives here
using EventBoard.Tests.TestHelpers;

namespace EventBoard.Tests.UnitTests;

public class EventServiceTests
{
    private readonly Mock<IEventRepository> _eventRepoMock;
    private readonly EventService _sut; // System Under Test

    public EventServiceTests()
    {
        // Arrange: Setup mock repository and inject into service
        _eventRepoMock = new Mock<IEventRepository>();
        _sut = new EventService(_eventRepoMock.Object);
    }

    [Fact]
    public async Task CreateEventAsync_WithValidData_ReturnsCreatedEvent()
    {
        // Arrange
        var newEvent = TestDataFactory.GetValidEvent();
        _eventRepoMock.Setup(repo => repo.AddAsync(It.IsAny<Event>()))
                      .ReturnsAsync(newEvent);

        // Act
        var result = await _sut.CreateEventAsync(newEvent);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(newEvent.Title, result.Title);
        _eventRepoMock.Verify(repo => repo.AddAsync(It.IsAny<Event>()), Times.Once); // Verify method was called
    }

    [Fact]
    public async Task CreateEventAsync_WithNullEvent_ThrowsArgumentNullException()
    {
        // Arrange
        Event nullEvent = null!;

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() => _sut.CreateEventAsync(nullEvent));
        _eventRepoMock.Verify(repo => repo.AddAsync(It.IsAny<Event>()), Times.Never);
    }

    [Fact]
    public async Task GetAllEventsAsync_ReturnsListOfEvents()
    {
        // Arrange
        var eventsList = new List<Event> { TestDataFactory.GetValidEvent(), TestDataFactory.GetValidEvent() };
        _eventRepoMock.Setup(repo => repo.GetAllAsync()).ReturnsAsync(eventsList);

        // Act
        var result = await _sut.GetAllEventsAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetEventByIdAsync_WithExistingId_ReturnsEvent()
    {
        // Arrange
        var expectedEvent = TestDataFactory.GetValidEvent();
        _eventRepoMock.Setup(repo => repo.GetByIdAsync(expectedEvent.Id)).ReturnsAsync(expectedEvent);

        // Act
        var result = await _sut.GetEventByIdAsync(expectedEvent.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedEvent.Id, result.Id);
    }

    [Fact]
    public async Task GetEventByIdAsync_WithNonExistingId_ReturnsNull()
    {
        // Arrange
        _eventRepoMock.Setup(repo => repo.GetByIdAsync(It.IsAny<int>())).ReturnsAsync((Event?)null);

        // Act
        var result = await _sut.GetEventByIdAsync(999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteEventAsync_WithExistingId_CallsDeleteOnRepository()
    {
        // Arrange
        var existingEvent = TestDataFactory.GetValidEvent();
        _eventRepoMock.Setup(repo => repo.GetByIdAsync(existingEvent.Id)).ReturnsAsync(existingEvent);
        _eventRepoMock.Setup(repo => repo.DeleteAsync(existingEvent)).Returns(Task.CompletedTask);

        // Act
        await _sut.DeleteEventAsync(existingEvent.Id);

        // Assert
        _eventRepoMock.Verify(repo => repo.DeleteAsync(existingEvent), Times.Once);
    }

    [Fact]
    public async Task DeleteEventAsync_WithNonExistingId_DoesNotCallDelete()
    {
        _eventRepoMock.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Event?)null);

        await _sut.DeleteEventAsync(999);

        _eventRepoMock.Verify(repo => repo.DeleteAsync(It.IsAny<Event>()), Times.Never);
    }

    [Fact]
    public async Task DeleteEventAsync_RepositoryThrowsException_ThrowsException()
    {
        // Arrange
        var existingEvent = TestDataFactory.GetValidEvent();
        _eventRepoMock.Setup(repo => repo.GetByIdAsync(existingEvent.Id)).ReturnsAsync(existingEvent);
        _eventRepoMock.Setup(repo => repo.DeleteAsync(existingEvent)).ThrowsAsync(new Exception("Database error"));

        // Act & Assert
        var exception = await Assert.ThrowsAsync<Exception>(() => _sut.DeleteEventAsync(existingEvent.Id));
        Assert.Equal("Database error", exception.Message);
    }
}
