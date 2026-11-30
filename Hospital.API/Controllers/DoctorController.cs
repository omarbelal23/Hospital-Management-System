using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.API.Controllers;

[ApiController, Route("api/[controller]")]
public sealed class DoctorsController(IDoctorService doctors) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<ActionResult<List<DoctorDTO>>> GetAllDoctors(CancellationToken ct) => Ok(await doctors.GetAllDoctorsAsync(ct));

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<ActionResult<DoctorDTO>> GetDoctor(int id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest(new { message = "Id must be greater than zero." });
        var doctor = await doctors.GetDoctorByIdAsync(id, ct);
        return doctor is null ? NotFound() : Ok(doctor);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<DoctorDTO>> CreateDoctor(DoctorCreateDto request, CancellationToken ct)
    {
        var doctor = await doctors.CreateDoctorAsync(request, ct);
        return CreatedAtAction(nameof(GetDoctor), new { id = doctor.Id }, doctor);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<DoctorDTO>> UpdateDoctor(int id, DoctorUpdateDto request, CancellationToken ct)
    {
        if (id <= 0) return BadRequest(new { message = "Id must be greater than zero." });
        var doctor = await doctors.UpdateDoctorAsync(id, request, ct);
        return doctor is null ? NotFound() : Ok(doctor);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteDoctor(int id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest(new { message = "Id must be greater than zero." });
        return Conflict(new { message = "Doctor records are retained for clinical history. Deactivate the account through the Admin API instead." });
    }

    [HttpGet("GetAdultDoctors")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<ActionResult<List<DoctorDTO>>> GetAdultDoctors(CancellationToken ct) => Ok(await doctors.GetAdultDoctorsAsync(ct));

    [HttpGet("search")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<ActionResult<List<DoctorDTO>>> SearchDoctors([FromQuery] string? name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) return BadRequest(new { message = "The name query parameter is required." });
        return Ok(await doctors.SearchDoctorsAsync(name, ct));
    }

    [HttpGet("with-patients")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<DoctorDetailDTO>>> GetDoctorsWithPatients(CancellationToken ct) => Ok(await doctors.GetDoctorsWithPatientsAsync(ct));

    [HttpGet("pagination")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<ActionResult<List<DoctorDTO>>> GetDoctorsWithPagination([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        if (pageNumber < 1 || pageSize is < 1 or > 100) return BadRequest(new { message = "pageNumber must be positive and pageSize must be between 1 and 100." });
        return Ok(await doctors.GetDoctorPageAsync(pageNumber, pageSize, ct));
    }

    [HttpGet("sorted")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<ActionResult<List<DoctorDTO>>> GetSortedDoctors(CancellationToken ct) => Ok(await doctors.GetSortedDoctorsAsync("Name", true, ct));
}
