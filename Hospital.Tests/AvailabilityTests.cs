using Hospital.Application.Services;
using Hospital.Domain.Entities;
using Xunit;

namespace Hospital.Tests;

public sealed class AvailabilityTests
{
    [Fact]
    public void SlotBuilder_ExcludesPastBookedAndTimeOffIntervals()
    {
        var from = new DateTime(2030, 4, 1, 9, 0, 0, DateTimeKind.Utc);
        var slots = AvailabilitySlotBuilder.Build(from, from.AddHours(2),
            [from.AddMinutes(30)],
            [new DoctorTimeOff { StartsAtUtc = from.AddHours(1), EndsAtUtc = from.AddHours(1).AddMinutes(30) }],
            from.AddMinutes(-1));
        Assert.Equal([from, from.AddHours(1).AddMinutes(30)], slots.Select(x => x.StartsAtUtc));
    }

    [Fact]
    public void SlotBuilder_RequiresAFullThirtyMinuteSlotWithinWorkingHours()
    {
        var from = new DateTime(2030, 4, 1, 9, 0, 0, DateTimeKind.Utc);
        var slots = AvailabilitySlotBuilder.Build(from, from.AddMinutes(45), [], [], from.AddMinutes(-1));
        Assert.Single(slots);
        Assert.Equal(from, slots[0].StartsAtUtc);
    }
}
