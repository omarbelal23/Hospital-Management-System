using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.API.Controllers;

[Authorize(Roles = "Doctor"), ApiController, Route("api/[controller]")]
public sealed class DoctorsController(IDoctorService doctors) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<DoctorDTO>>> GetAllDoctors(CancellationToken ct) => Ok(await doctors.GetAllDoctorsAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DoctorDTO>> GetDoctor(int id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest(new { message = "Id must be greater than zero." });
        var doctor = await doctors.GetDoctorByIdAsync(id, ct);
        return doctor is null ? NotFound() : Ok(doctor);
    }

    [HttpPost]
    public async Task<ActionResult<DoctorDTO>> CreateDoctor(DoctorCreateDto request, CancellationToken ct)
    {
        var doctor = await doctors.CreateDoctorAsync(request, ct);
        return CreatedAtAction(nameof(GetDoctor), new { id = doctor.Id }, doctor);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<DoctorDTO>> UpdateDoctor(int id, DoctorUpdateDto request, CancellationToken ct)
    {
        if (id <= 0) return BadRequest(new { message = "Id must be greater than zero." });
        var doctor = await doctors.UpdateDoctorAsync(id, request, ct);
        return doctor is null ? NotFound() : Ok(doctor);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteDoctor(int id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest(new { message = "Id must be greater than zero." });
        return await doctors.DeleteDoctorAsync(id, ct) ? NoContent() : NotFound();
    }

    [HttpGet("GetAdultDoctors")]
    public async Task<ActionResult<List<DoctorDTO>>> GetAdultDoctors(CancellationToken ct) => Ok(await doctors.GetAdultDoctorsAsync(ct));

    [HttpGet("search")]
    public async Task<ActionResult<List<DoctorDTO>>> SearchDoctors([FromQuery] string? name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) return BadRequest(new { message = "The name query parameter is required." });
        return Ok(await doctors.SearchDoctorsAsync(name, ct));
    }

    [HttpGet("with-patients")]
    public async Task<ActionResult<List<DoctorDetailDTO>>> GetDoctorsWithPatients(CancellationToken ct) => Ok(await doctors.GetDoctorsWithPatientsAsync(ct));

    [HttpGet("pagination")]
    public async Task<ActionResult<List<DoctorDTO>>> GetDoctorsWithPagination([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        if (pageNumber < 1 || pageSize is < 1 or > 100) return BadRequest(new { message = "pageNumber must be positive and pageSize must be between 1 and 100." });
        return Ok(await doctors.GetDoctorPageAsync(pageNumber, pageSize, ct));
    }

    [HttpGet("sorted")]
    public async Task<ActionResult<List<DoctorDTO>>> GetSortedDoctors(CancellationToken ct) => Ok(await doctors.GetSortedDoctorsAsync("Name", true, ct));
}
