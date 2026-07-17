using System.Text.Json.Serialization;

namespace EventBoard.Api.Dtos;

/// <summary>
/// Public-facing weather response DTO
/// </summary>
public class WeatherResponseDto
{
    public string City { get; set; } = string.Empty;
    public double Temperature { get; set; }
    public string Description { get; set; } = string.Empty;
    public int Humidity { get; set; }
    public double WindSpeed { get; set; }
    public string Icon { get; set; } = string.Empty;
}

// ───────────────────── OpenWeatherMap deserialization models ─────────────────────

/// <summary>
/// Root response from OpenWeatherMap /data/2.5/weather endpoint
/// </summary>
public class OpenWeatherMapResponse
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("main")]
    public OpenWeatherMain? Main { get; set; }

    [JsonPropertyName("weather")]
    public List<OpenWeatherCondition>? Weather { get; set; }

    [JsonPropertyName("wind")]
    public OpenWeatherWind? Wind { get; set; }
}

public class OpenWeatherMain
{
    [JsonPropertyName("temp")]
    public double Temp { get; set; }

    [JsonPropertyName("humidity")]
    public int Humidity { get; set; }
}

public class OpenWeatherCondition
{
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("icon")]
    public string Icon { get; set; } = string.Empty;
}

public class OpenWeatherWind
{
    [JsonPropertyName("speed")]
    public double Speed { get; set; }
}
