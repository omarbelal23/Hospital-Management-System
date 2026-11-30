using System.Security.Claims;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.API.Controllers;

[ApiController, Authorize(Roles = "Patient"), Route("api/patient-portal")]
public sealed class PatientPortalController(IPatientPortalService portal) : ControllerBase
{
    private int? UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpGet("dashboard")]
    public async Task<ActionResult<PatientDashboardDTO>> Dashboard(CancellationToken ct) => UserId is int id ? Ok(await portal.GetDashboardAsync(id, ct)) : Unauthorized();

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
    {
        if (UserId is not int id) return Unauthorized();
        var profile = await portal.GetProfileAsync(id, ct);
        return profile is null ? NotFound(new { message = "Patient profile has not been created yet." }) : Ok(profile);
    }

    [HttpGet("clinical-profile")]
    public async Task<ActionResult<PatientClinicalProfileDTO>> ClinicalProfile(CancellationToken ct) =>
        UserId is int id ? Ok(await portal.GetClinicalProfileAsync(id, ct)) : Unauthorized();

    [HttpPost("profile")]
    public async Task<IActionResult> CreateProfile(PatientProfileWriteDTO request, CancellationToken ct)
    {
        if (UserId is not int id) return Unauthorized();
        var profile = await portal.CreateProfileAsync(id, request, ct);
        return CreatedAtAction(nameof(GetProfile), new { }, profile);
    }

    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(PatientProfileWriteDTO request, CancellationToken ct)
    {
        if (UserId is not int id) return Unauthorized();
        var profile = await portal.UpdateProfileAsync(id, request, ct);
        return profile is null ? NotFound(new { message = "Create your patient profile first." }) : Ok(profile);
    }

    [HttpGet("doctors")]
    public async Task<ActionResult<List<DoctorSummaryDTO>>> Doctors([FromQuery] string? search, CancellationToken ct) =>
        UserId is int ? Ok(await portal.GetDoctorsAsync(search, ct)) : Unauthorized();

    [HttpGet("doctors/{doctorId:int}/available-slots")]
    public async Task<ActionResult<List<AvailableSlotDTO>>> AvailableSlots(int doctorId, [FromQuery] DateOnly date, CancellationToken ct) =>
        UserId is int ? Ok(await portal.GetAvailableSlotsAsync(doctorId, date, ct)) : Unauthorized();

    [HttpGet("appointments")]
    public async Task<ActionResult<List<AppointmentDTO>>> Appointments(CancellationToken ct) =>
        UserId is int id ? Ok(await portal.GetPatientAppointmentsAsync(id, ct)) : Unauthorized();

    [HttpPost("appointments")]
    public async Task<IActionResult> Book(AppointmentCreateDTO request, CancellationToken ct)
    {
        if (UserId is not int id) return Unauthorized();
        var appointment = await portal.BookAppointmentAsync(id, request, ct);
        return CreatedAtAction(nameof(Appointments), new { }, new { appointment.Id, appointment.DoctorId, appointment.StartsAt, appointment.Status, appointment.Reason });
    }

    [HttpDelete("appointments/{id:int}")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        if (UserId is not int userId) return Unauthorized();
        return await portal.CancelAppointmentAsync(userId, id, ct) ? NoContent() : NotFound();
    }

    [HttpGet("medical-history")]
    public async Task<ActionResult<List<MedicalRecordDTO>>> MedicalHistory(CancellationToken ct) => UserId is int id ? Ok(await portal.GetMedicalHistoryAsync(id, ct)) : Unauthorized();

    [HttpGet("prescriptions")]
    public async Task<ActionResult<List<PrescriptionDTO>>> Prescriptions(CancellationToken ct) => UserId is int id ? Ok(await portal.GetPrescriptionsAsync(id, ct)) : Unauthorized();

    [HttpGet("lab-results")]
    public async Task<ActionResult<List<LabResultDTO>>> LabResults(CancellationToken ct) => UserId is int id ? Ok(await portal.GetLabResultsAsync(id, ct)) : Unauthorized();

    [HttpGet("lab-results/{id:int}/download")]
    public async Task<IActionResult> DownloadLabResult(int id, CancellationToken ct)
    {
        if (UserId is not int userId) return Unauthorized();
        var result = await portal.DownloadLabResultAsync(userId, id, ct);
        return result is null ? NotFound(new { message = "No result file is available." }) : File(result.Content, result.ContentType, result.FileName);
    }

    [HttpGet("notifications")]
    public async Task<ActionResult<List<NotificationDTO>>> Notifications(CancellationToken ct) => UserId is int id ? Ok(await portal.GetNotificationsAsync(id, ct)) : Unauthorized();

    [HttpPatch("notifications/{id:int}/read")]
    public async Task<IActionResult> ReadNotification(int id, CancellationToken ct)
    {
        if (UserId is not int userId) return Unauthorized();
        return await portal.MarkNotificationReadAsync(userId, id, ct) ? NoContent() : NotFound();
    }
}
