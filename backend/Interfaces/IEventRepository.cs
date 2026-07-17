using System.Collections.Generic;
using System.Threading.Tasks;
using EventBoard.Api.Models;

namespace EventBoard.Api.Interfaces;

public interface IEventRepository
{
    Task<Event> AddAsync(Event @event);
    Task<List<Event>> GetAllAsync();
    Task<Event?> GetByIdAsync(int id);
    Task DeleteAsync(Event @event);
}
