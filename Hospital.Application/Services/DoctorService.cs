using Hospital.Application.Abstractions.Repositories;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Hospital.Domain.Entities;

namespace Hospital.Application.Services;

public sealed class DoctorService(IDoctorRepository repository) : IDoctorService
{
    public async Task<List<DoctorDTO>> GetAllDoctorsAsync(CancellationToken ct = default) => (await repository.GetAllAsync(ct)).Select(Map).ToList();
    public async Task<DoctorDTO?> GetDoctorByIdAsync(int id, CancellationToken ct = default) => MapOrNull(await repository.GetByIdAsync(id, ct));
    public async Task<DoctorDTO> CreateDoctorAsync(DoctorCreateDto request, CancellationToken ct = default)
    {
        var doctor = new Doctor { Name = request.Name.Trim(), Specialty = request.Specialty.Trim() };
        await repository.AddAsync(doctor, ct); return Map(doctor);
    }
    public async Task<DoctorDTO?> UpdateDoctorAsync(int id, DoctorUpdateDto request, CancellationToken ct = default)
    {
        var doctor = await repository.GetByIdAsync(id, ct); if (doctor is null) return null;
        doctor.Name = request.Name.Trim(); doctor.Specialty = request.Specialty.Trim();
        await repository.UpdateAsync(doctor, ct); return Map(doctor);
    }
    public async Task<bool> DeleteDoctorAsync(int id, CancellationToken ct = default)
    {
        var doctor = await repository.GetByIdAsync(id, ct); if (doctor is null) return false;
        await repository.DeleteAsync(doctor, ct); return true;
    }
    public async Task<List<DoctorDTO>> GetAdultDoctorsAsync(CancellationToken ct = default) => (await repository.GetAdultAsync(ct)).Select(Map).ToList();
    public async Task<List<DoctorDTO>> SearchDoctorsAsync(string name, CancellationToken ct = default) => (await repository.SearchAsync(name, ct)).Select(Map).ToList();
    public async Task<List<DoctorDetailDTO>> GetDoctorsWithPatientsAsync(CancellationToken ct = default) =>
        (await repository.GetWithPatientsAsync(ct)).Select(d => new DoctorDetailDTO
        {
            Id = d.Id, Name = d.Name, Specialty = d.Specialty,
            Patients = d.Patients.Select(p => new PatientDTO { Id = p.Id, Name = p.Name, Age = p.Age }).ToList()
        }).ToList();
    public async Task<List<DoctorDTO>> GetDoctorPageAsync(int pageNumber, int pageSize, CancellationToken ct = default) => (await repository.GetPageAsync(pageNumber, pageSize, ct)).Select(Map).ToList();
    public async Task<List<DoctorDTO>> GetSortedDoctorsAsync(string sortBy, bool ascending, CancellationToken ct = default) => (await repository.GetSortedAsync(sortBy, ascending, ct)).Select(Map).ToList();
    private static DoctorDTO Map(Doctor d) => new() { Id = d.Id, Name = d.Name, Specialty = d.Specialty };
    private static DoctorDTO? MapOrNull(Doctor? d) => d is null ? null : Map(d);
}
