using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hospital.API.Serialization;

/// <summary>
/// SQL Server hands back DateTime values with Kind=Unspecified, so the API used to emit
/// "2026-12-16T07:00:00" with no offset. Browsers read that as local time and shifted
/// every appointment by the Cairo offset. Every timestamp this API emits is UTC, so it is
/// written with an explicit "Z"; inbound values keep their parsed kind.
/// </summary>
public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString();
        if (string.IsNullOrWhiteSpace(text)) throw new JsonException("A date/time value is required.");
        return DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
        writer.WriteStringValue(utc.ToString("yyyy-MM-ddTHH:mm:ss.FFFFFFF'Z'", CultureInfo.InvariantCulture));
    }
}
