using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.API.Controllers;

[ApiController, Route("api/[controller]")]
public sealed class PatientsController(IPatientService patients) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<PatientDTO>>> GetAllPatients(CancellationToken ct) => Ok(await patients.GetAllPatientsAsync(ct));

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PatientDTO>> GetPatient(int id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest(new { message = "Id must be greater than zero." });
        var patient = await patients.GetPatientByIdAsync(id, ct);
        return patient is null ? NotFound() : Ok(patient);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PatientDTO>> CreatePatient(PatientWriteDTO request, CancellationToken ct)
    {
        var patient = await patients.CreatePatientAsync(request, ct);
        return CreatedAtAction(nameof(GetPatient), new { id = patient.Id }, patient);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PatientDTO>> UpdatePatient(int id, PatientWriteDTO request, CancellationToken ct)
    {
        if (id <= 0) return BadRequest(new { message = "Id must be greater than zero." });
        var patient = await patients.UpdatePatientAsync(id, request, ct);
        return patient is null ? NotFound() : Ok(patient);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeletePatient(int id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest(new { message = "Id must be greater than zero." });
        return Conflict(new { message = "Patient records are retained for clinical history. Deactivate the account through the Admin API instead." });
    }

    [HttpGet("GetAdultPatients")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<PatientDTO>>> GetAdultPatients(CancellationToken ct) => Ok(await patients.GetAdultPatientsAsync(ct));

    [HttpGet("search")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<PatientDTO>>> SearchPatients([FromQuery] string? name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) return BadRequest(new { message = "The name query parameter is required." });
        return Ok(await patients.SearchPatientsAsync(name, ct));
    }

    [HttpGet("pagination")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<PatientDTO>>> GetPatientsWithPagination([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        if (pageNumber < 1 || pageSize is < 1 or > 100) return BadRequest(new { message = "pageNumber must be positive and pageSize must be between 1 and 100." });
        return Ok(await patients.GetPatientPageAsync(pageNumber, pageSize, ct));
    }

    [HttpGet("sorted")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<PatientDTO>>> GetSortedPatients(CancellationToken ct) => Ok(await patients.GetSortedPatientsAsync("age", true, ct));
}
