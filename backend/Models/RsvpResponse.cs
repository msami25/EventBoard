using System.Text.Json.Serialization;

namespace EventBoard.Api.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RsvpResponse
{
    Yes,
    Maybe,
    No
}
