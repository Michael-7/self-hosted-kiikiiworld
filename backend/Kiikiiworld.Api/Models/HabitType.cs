using System.Text.Json.Serialization;

namespace Kiikiiworld.Api.Models;

[JsonConverter(typeof(JsonStringEnumConverter<HabitType>))]
public enum HabitType
{
    Minutes,
    Check,
}
