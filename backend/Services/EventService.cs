using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Models;

namespace EventBoard.Api.Services;

public class EventService
{
    private readonly IEventRepository _eventRepository;

    public EventService(IEventRepository eventRepository)
    {
        _eventRepository = eventRepository;
    }

    public async Task<Event> CreateEventAsync(Event @event)
    {
        if (@event == null)
            throw new ArgumentNullException(nameof(@event));

        return await _eventRepository.AddAsync(@event);
    }

    public async Task<List<Event>> GetAllEventsAsync()
    {
        return await _eventRepository.GetAllAsync();
    }

    public async Task<Event?> GetEventByIdAsync(int id)
    {
        return await _eventRepository.GetByIdAsync(id);
    }

    public async Task DeleteEventAsync(int id)
    {
        var @event = await _eventRepository.GetByIdAsync(id);
        if (@event != null)
        {
            await _eventRepository.DeleteAsync(@event);
        }
    }
}
