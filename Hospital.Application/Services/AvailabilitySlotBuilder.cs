using Hospital.Application.Dtos;
using Hospital.Domain.Entities;

namespace Hospital.Application.Services;

public static class AvailabilitySlotBuilder
{
    public static List<AvailableSlotDTO> Build(DateTime fromUtc, DateTime toUtc, IEnumerable<DateTime> bookedStartsUtc,
        IEnumerable<DoctorTimeOff> timeOff, DateTime nowUtc)
    {
        var booked = bookedStartsUtc.ToArray();
        var unavailable = timeOff.ToArray();
        var slots = new List<AvailableSlotDTO>();
        for (var slot = fromUtc; slot.AddMinutes(30) <= toUtc; slot = slot.AddMinutes(30))
            if (slot > nowUtc && !booked.Any(x => x < slot.AddMinutes(30) && x.AddMinutes(30) > slot)
                && !unavailable.Any(x => x.StartsAtUtc < slot.AddMinutes(30) && x.EndsAtUtc > slot)) slots.Add(new(slot));
        return slots;
    }
}
