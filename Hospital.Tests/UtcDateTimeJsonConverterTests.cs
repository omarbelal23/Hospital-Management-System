using System.Text.Json;
using Hospital.API.Serialization;
using Xunit;

namespace Hospital.Tests;

public sealed class UtcDateTimeJsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new() { Converters = { new UtcDateTimeJsonConverter() } };

    [Fact]
    public void WritesEveryTimestampWithAnExplicitUtcOffset()
    {
        // SQL Server returns Kind=Unspecified; without the offset the browser read it as local time.
        Assert.Equal("\"2026-12-21T07:00:00Z\"", JsonSerializer.Serialize(new DateTime(2026, 12, 21, 7, 0, 0, DateTimeKind.Unspecified), Options));
        Assert.Equal("\"2026-12-21T07:00:00Z\"", JsonSerializer.Serialize(new DateTime(2026, 12, 21, 7, 0, 0, DateTimeKind.Utc), Options));
    }

    [Fact]
    public void KeepsTheParsedKindOnTheWayIn()
    {
        Assert.Equal(DateTimeKind.Utc, JsonSerializer.Deserialize<DateTime>("\"2026-12-21T07:00:00Z\"", Options).Kind);
        Assert.Equal(DateTimeKind.Unspecified, JsonSerializer.Deserialize<DateTime>("\"2026-12-21T09:00:00\"", Options).Kind);
        Assert.Equal(DateTimeKind.Local, JsonSerializer.Deserialize<DateTime>("\"2026-12-21T09:00:00+02:00\"", Options).Kind);
    }
}
