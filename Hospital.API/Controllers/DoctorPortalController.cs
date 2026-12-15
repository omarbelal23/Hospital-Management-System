using System.Security.Claims;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.API.Controllers;

[ApiController, Authorize(Roles = "Doctor"), Route("api/doctor-portal")]
public sealed class DoctorPortalController(IPatientPortalService portal) : ControllerBase
{
    private int? UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpGet("appointments")]
    public async Task<ActionResult<List<DoctorAppointmentDTO>>> Appointments(CancellationToken ct) =>
        UserId is int id ? Ok(await portal.GetDoctorAppointmentsAsync(id, ct)) : Unauthorized();

    [HttpGet("availability")]
    public async Task<ActionResult<List<DoctorAvailabilityDTO>>> Availability(CancellationToken ct) =>
        UserId is int id ? Ok(await portal.GetDoctorAvailabilityAsync(id, ct)) : Unauthorized();

    [HttpPut("availability")]
    public async Task<IActionResult> SetAvailability([FromBody] List<DoctorAvailabilityDTO> request, CancellationToken ct) =>
        UserId is int id && await portal.SetDoctorAvailabilityAsync(id, request, ct) ? NoContent() : Unauthorized();

    [HttpPost("time-off")]
    public async Task<IActionResult> AddTimeOff(DoctorTimeOffWriteDTO request, CancellationToken ct) =>
        UserId is int id && await portal.AddDoctorTimeOffAsync(id, request, ct) ? NoContent() : Unauthorized();

    [HttpPatch("appointments/{id:int}/status")]
    public async Task<IActionResult> SetAppointmentStatus(int id, AppointmentStatusDTO request, CancellationToken ct)
    {
        if (UserId is not int userId) return Unauthorized();
        var status = await portal.UpdateAppointmentStatusAsync(userId, id, request.Status, ct);
        return status is null ? NotFound() : Ok(new { id, status });
    }

    [HttpGet("patients/{patientId:int}/chart")]
    public async Task<IActionResult> PatientChart(int patientId, CancellationToken ct)
    {
        if (UserId is not int userId) return Unauthorized();
        var chart = await portal.GetPatientChartAsync(userId, patientId, ct);
        return chart is null ? NotFound(new { message = "Patient is not connected to this doctor's care." }) : Ok(chart);
    }

    [HttpPost("patients/{patientId:int}/medical-history")]
    public async Task<IActionResult> AddMedicalRecord(int patientId, MedicalRecordCreateDTO request, CancellationToken ct)
    {
        if (UserId is not int userId) return Unauthorized();
        var record = await portal.AddMedicalRecordAsync(userId, patientId, request, ct);
        return record is null ? NotFound(new { message = "Patient not found in this doctor's assigned care relationships." }) : Created("/api/patient-portal/medical-history", record);
    }

    [HttpPost("patients/{patientId:int}/clinical-facts")]
    public async Task<IActionResult> AddClinicalFact(int patientId, ClinicalFactCreateDTO request, CancellationToken ct)
    {
        if (UserId is not int userId) return Unauthorized();
        var fact = await portal.AddClinicalFactAsync(userId, patientId, request, ct);
        return fact is null ? NotFound(new { message = "Patient is not connected to this doctor's care." }) : Created("/api/patient-portal/clinical-profile", fact);
    }

    [HttpPost("patients/{patientId:int}/vital-signs")]
    public async Task<IActionResult> AddVitalSign(int patientId, VitalSignCreateDTO request, CancellationToken ct)
    {
        if (UserId is not int userId) return Unauthorized();
        var vital = await portal.AddVitalSignAsync(userId, patientId, request, ct);
        return vital is null ? NotFound(new { message = "Patient is not connected to this doctor's care." }) : Created("/api/patient-portal/clinical-profile", vital);
    }

    [HttpPut("patients/{patientId:int}/blood-type")]
    public async Task<IActionResult> SetBloodType(int patientId, [FromBody] BloodTypeWriteDTO request, CancellationToken ct)
    {
        if (UserId is not int userId) return Unauthorized();
        return await portal.SetPatientBloodTypeAsync(userId, patientId, request.BloodType, ct) ? NoContent() : NotFound();
    }

    [HttpPost("patients/{patientId:int}/prescriptions")]
    public async Task<IActionResult> AddPrescription(int patientId, PrescriptionCreateDTO request, CancellationToken ct)
    {
        if (UserId is not int userId) return Unauthorized();
        var prescription = await portal.AddPrescriptionAsync(userId, patientId, request, ct);
        return prescription is null ? NotFound(new { message = "Patient not found in this doctor's assigned care relationships." }) : Created("/api/patient-portal/prescriptions", prescription);
    }

    [HttpPost("patients/{patientId:int}/lab-results")]
    [RequestSizeLimit(5_500_000)]
    public async Task<IActionResult> AddLabResult(int patientId, [FromForm] LabResultCreateDTO request, [FromForm] IFormFile? file, CancellationToken ct)
    {
        byte[]? bytes = null;
        if (file is not null)
        {
            await using var stream = new MemoryStream(); await file.CopyToAsync(stream, ct); bytes = stream.ToArray();
        }
        if (UserId is not int userId) return Unauthorized();
        var result = await portal.AddLabResultAsync(userId, patientId, request, bytes, file is null ? null : Path.GetFileName(file.FileName), file?.ContentType, ct);
        return result is null ? NotFound(new { message = "Patient not found in this doctor's assigned care relationships." }) : Created("/api/patient-portal/lab-results", result);
    }
}
