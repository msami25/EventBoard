using System.Text.Json;
using EventBoard.Api.Dtos;
using EventBoard.Api.Interfaces;

namespace EventBoard.Api.Services;

/// <summary>
/// Typed HttpClient service that fetches weather data from OpenWeatherMap API.
/// Uses Polly resilience policies configured via DI (retry, circuit breaker, timeout).
/// </summary>
public class WeatherService : IWeatherService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<WeatherService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public WeatherService(HttpClient httpClient, IConfiguration configuration, ILogger<WeatherService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<WeatherResponseDto?> GetWeatherAsync(string city)
    {
        try
        {
            var apiKey = _configuration["WeatherApi:ApiKey"];
            var baseUrl = _configuration["WeatherApi:BaseUrl"];

            if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(baseUrl))
            {
                _logger.LogWarning("Weather API configuration is missing. Check WeatherApi:ApiKey and WeatherApi:BaseUrl in appsettings.json");
                return null;
            }

            var requestUrl = $"{baseUrl}/data/2.5/weather?q={Uri.EscapeDataString(city)}&appid={apiKey}&units=metric";

            _logger.LogInformation("Fetching weather data for city: {City}", city);

            var response = await _httpClient.GetAsync(requestUrl);
            
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    _logger.LogWarning("Weather data not found for city: {City}. It might not be a valid city name.", city);
                }
                else
                {
                    _logger.LogWarning("Failed to fetch weather data for city: {City}. Status code: {StatusCode}", city, response.StatusCode);
                }
                return null;
            }

            var jsonContent = await response.Content.ReadAsStringAsync();
            var weatherData = JsonSerializer.Deserialize<OpenWeatherMapResponse>(jsonContent, JsonOptions);

            if (weatherData == null)
            {
                _logger.LogWarning("Failed to deserialize weather response for city: {City}", city);
                return null;
            }

            // Map the OpenWeatherMap response to our public DTO
            var result = new WeatherResponseDto
            {
                City = weatherData.Name,
                Temperature = weatherData.Main?.Temp ?? 0,
                Humidity = weatherData.Main?.Humidity ?? 0,
                WindSpeed = weatherData.Wind?.Speed ?? 0,
                Description = weatherData.Weather?.FirstOrDefault()?.Description ?? "N/A",
                Icon = weatherData.Weather?.FirstOrDefault()?.Icon ?? string.Empty
            };

            _logger.LogInformation("Weather data retrieved successfully for city: {City}, Temp: {Temp}°C", city, result.Temperature);

            return result;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error fetching weather data for city: {City}", city);
            return null;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Request timeout fetching weather data for city: {City}", city);
            return null;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON deserialization error for weather response for city: {City}", city);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error fetching weather data for city: {City}", city);
            return null;
        }
    }
}
