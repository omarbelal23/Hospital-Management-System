using System.Security.Claims;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hospital.API.Controllers;

[ApiController, Authorize(Roles = "Admin"), Route("api/admin")]
public sealed class AdminController(IAdminService admin) : ControllerBase
{
    private int ActorId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpGet("dashboard")]
    public async Task<ActionResult<AdminOverviewDTO>> Dashboard(CancellationToken ct) => Ok(await admin.GetOverviewAsync(ct));

    [HttpGet("doctors")]
    public async Task<IActionResult> Doctors([FromQuery] string? search, [FromQuery] int? departmentId, [FromQuery] int? specialtyId,
        [FromQuery] bool? active, [FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken ct = default) =>
        await Execute(() => admin.GetDoctorsAsync(search, departmentId, specialtyId, active, page, size, ct));

    [HttpGet("doctors/{id:int}")]
    public async Task<IActionResult> Doctor(int id, CancellationToken ct)
    {
        if (id < 1) return BadRequest(new { message = "Doctor id must be positive." });
        var result = await admin.GetDoctorAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("doctors")]
    public async Task<IActionResult> CreateDoctor(AdminDoctorWriteDTO request, CancellationToken ct)
    {
        try
        {
            var result = await admin.CreateDoctorAsync(request, ActorId, ClientIp, ct);
            return Created($"/api/admin/doctors/{result.Doctor.Id}", result);
        }
        catch (EmailProviderUnavailableException ex) { return StatusCode(503, new { message = ex.Message, invitationStatus = "PendingDelivery" }); }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException) { return Conflict(new { message = ex.Message }); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 }) { return Conflict(new { message = "Email or medical license number is already assigned." }); }
    }

    [HttpPost("doctors/{id:int}/resend-invitation")]
    public async Task<IActionResult> ResendDoctorInvitation(int id, CancellationToken ct)
    {
        try { return await admin.ResendDoctorInvitationAsync(id, ActorId, ClientIp, ct) ? Ok(new { status = "InvitationSent" }) : NotFound(); }
        catch (EmailProviderUnavailableException ex) { return StatusCode(503, new { message = ex.Message, invitationStatus = "PendingDelivery" }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPut("doctors/{id:int}")]
    public async Task<IActionResult> UpdateDoctor(int id, AdminDoctorWriteDTO request, CancellationToken ct)
    {
        try { return await admin.UpdateDoctorAsync(id, request, ActorId, ClientIp, ct) ? NoContent() : NotFound(); }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException) { return Conflict(new { message = ex.Message }); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 }) { return Conflict(new { message = "Medical license number is already assigned." }); }
    }

    [HttpPatch("doctors/{id:int}/status")]
    public async Task<IActionResult> SetDoctorStatus(int id, AdminActiveDTO request, CancellationToken ct) =>
        await admin.SetDoctorActiveAsync(id, request.IsActive!.Value, ActorId, ClientIp, ct) ? NoContent() : NotFound();

    [HttpGet("departments")]
    public async Task<IActionResult> Departments([FromQuery] string? search, [FromQuery] bool? active, [FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken ct = default) =>
        await Execute(() => admin.GetDepartmentsAsync(search, active, page, size, ct));

    [HttpPost("departments")]
    public async Task<IActionResult> CreateDepartment(DepartmentWriteDTO request, CancellationToken ct)
    {
        try { return Created("/api/admin/departments", await admin.CreateDepartmentAsync(request, ActorId, ClientIp, ct)); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 }) { return Conflict(new { message = "A department with that name already exists." }); }
    }

    [HttpPut("departments/{id:int}")]
    public async Task<IActionResult> UpdateDepartment(int id, DepartmentWriteDTO request, CancellationToken ct)
    {
        try { return await admin.UpdateDepartmentAsync(id, request, ActorId, ClientIp, ct) ? NoContent() : NotFound(); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 }) { return Conflict(new { message = "A department with that name already exists." }); }
    }

    [HttpPatch("departments/{id:int}/status")]
    public async Task<IActionResult> SetDepartmentStatus(int id, AdminActiveDTO request, CancellationToken ct)
    {
        try { return await admin.SetDepartmentActiveAsync(id, request.IsActive!.Value, ActorId, ClientIp, ct) ? NoContent() : NotFound(); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpGet("specialties")]
    public async Task<IActionResult> Specialties([FromQuery] string? search, [FromQuery] int? departmentId, [FromQuery] bool? active,
        [FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken ct = default) => await Execute(() => admin.GetSpecialtiesAsync(search, departmentId, active, page, size, ct));

    [HttpPost("specialties")]
    public async Task<IActionResult> CreateSpecialty(SpecialtyWriteDTO request, CancellationToken ct)
    {
        try { return Created("/api/admin/specialties", await admin.CreateSpecialtyAsync(request, ActorId, ClientIp, ct)); }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException) { return Conflict(new { message = ex.Message }); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 }) { return Conflict(new { message = "A specialty with that name already exists." }); }
    }

    [HttpPut("specialties/{id:int}")]
    public async Task<IActionResult> UpdateSpecialty(int id, SpecialtyWriteDTO request, CancellationToken ct)
    {
        try { return await admin.UpdateSpecialtyAsync(id, request, ActorId, ClientIp, ct) ? NoContent() : NotFound(); }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException) { return Conflict(new { message = ex.Message }); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 }) { return Conflict(new { message = "A specialty with that name already exists." }); }
    }

    [HttpPatch("specialties/{id:int}/status")]
    public async Task<IActionResult> SetSpecialtyStatus(int id, AdminActiveDTO request, CancellationToken ct)
    {
        try { return await admin.SetSpecialtyActiveAsync(id, request.IsActive!.Value, ActorId, ClientIp, ct) ? NoContent() : NotFound(); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpGet("patients")]
    public async Task<IActionResult> Patients([FromQuery] string? search, [FromQuery] bool? active, [FromQuery] DateTime? registeredFrom,
        [FromQuery] DateTime? registeredTo, [FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken ct = default) =>
        await Execute(() => admin.GetPatientsAsync(search, active, registeredFrom, registeredTo, page, size, ct));

    [HttpPatch("patients/{id:int}/status")]
    public async Task<IActionResult> SetPatientStatus(int id, AdminActiveDTO request, CancellationToken ct) =>
        await admin.SetPatientActiveAsync(id, request.IsActive!.Value, ActorId, ClientIp, ct) ? NoContent() : NotFound();

    [HttpGet("patients/{id:int}")]
    public async Task<IActionResult> Patient(int id, CancellationToken ct)
    {
        if (id < 1) return BadRequest(new { message = "Patient id must be positive." });
        var patient = await admin.GetPatientAsync(id, ct);
        return patient is null ? NotFound() : Ok(patient);
    }

    [HttpGet("appointments")]
    public async Task<IActionResult> Appointments([FromQuery] string? search, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int? doctorId, [FromQuery] int? patientId, [FromQuery] int? departmentId, [FromQuery] string? status,
        [FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken ct = default) =>
        await Execute(() => admin.GetAppointmentsAsync(search, from, to, doctorId, patientId, departmentId, status, page, size, ct));

    [HttpPost("appointments/{id:int}/cancel")]
    public async Task<IActionResult> CancelAppointment(int id, AppointmentCancelDTO request, CancellationToken ct)
    {
        try { return await admin.CancelAppointmentAsync(id, request.Reason, ActorId, ClientIp, ct) ? NoContent() : NotFound(new { message = "Appointment was not found." }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> AuditLogs([FromQuery] string? search, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int size = 50, CancellationToken ct = default) =>
        await Execute(() => admin.GetAuditLogsAsync(search, from, to, page, size, ct));

    private async Task<IActionResult> Execute<T>(Func<Task<T>> action)
    {
        try { return Ok(await action()); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
