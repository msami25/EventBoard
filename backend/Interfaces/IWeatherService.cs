using EventBoard.Api.Dtos;

namespace EventBoard.Api.Interfaces;

/// <summary>
/// Fetches current weather data for a given city via an external API
/// </summary>
public interface IWeatherService
{
    /// <summary>
    /// Gets current weather for the specified city.
    /// Returns null if the weather data cannot be retrieved (never throws).
    /// </summary>
    Task<WeatherResponseDto?> GetWeatherAsync(string city);
}
