using System.Globalization;

namespace Hospital.Application;

/// <summary>
/// The hospital's wall clock. Appointment instants are stored in UTC; every time the
/// product shows a time, and every clinic working-hour a doctor enters, means Cairo time.
/// </summary>
public static class ClinicTime
{
    public const string ZoneId = "Africa/Cairo";

    public static TimeZoneInfo Zone { get; } = Resolve();

    private static TimeZoneInfo Resolve()
    {
        // Windows hosts may only know the legacy Windows id for Egypt.
        foreach (var id in new[] { ZoneId, "Egypt Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        // Last resort so the application still starts: Egypt's standard offset, no DST.
        return TimeZoneInfo.CreateCustomTimeZone("Clinic-Egypt", TimeSpan.FromHours(2), "Cairo", "Cairo");
    }

    /// <summary>Treats a database value (which has no kind) as UTC.</summary>
    public static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    public static DateTime ToClinic(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(AsUtc(utc), Zone);

    public static DateTime FromClinic(DateTime clinicLocal)
    {
        var unspecified = DateTime.SpecifyKind(clinicLocal, DateTimeKind.Unspecified);
        try { return TimeZoneInfo.ConvertTimeToUtc(unspecified, Zone); }
        catch (ArgumentException) { return DateTime.SpecifyKind(clinicLocal, DateTimeKind.Utc); }
    }

    public static DateOnly ClinicDate(DateTime utc) => DateOnly.FromDateTime(ToClinic(utc));

    public static DateTime ClinicDayStartUtc(DateOnly date) => FromClinic(date.ToDateTime(TimeOnly.MinValue));

    public static string Format(DateTime utc) =>
        ToClinic(utc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " Cairo";
}
