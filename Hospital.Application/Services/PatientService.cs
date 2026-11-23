using Hospital.Application.Abstractions.Repositories;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Hospital.Domain.Entities;

namespace Hospital.Application.Services;

public sealed class PatientService(IPatientRepository repository) : IPatientService
{
    public async Task<List<PatientDTO>> GetAllPatientsAsync(CancellationToken ct = default) => (await repository.GetAllAsync(ct)).Select(Map).ToList();
    public async Task<PatientDTO?> GetPatientByIdAsync(int id, CancellationToken ct = default) => MapOrNull(await repository.GetByIdAsync(id, ct));
    public async Task<PatientDTO> CreatePatientAsync(PatientWriteDTO request, CancellationToken ct = default)
    {
        await ValidateDoctor(request.DoctorId, ct);
        var patient = new Patient(); Apply(patient, request); await repository.AddAsync(patient, ct); return Map(patient);
    }
    public async Task<PatientDTO?> UpdatePatientAsync(int id, PatientWriteDTO request, CancellationToken ct = default)
    {
        var patient = await repository.GetByIdAsync(id, ct); if (patient is null) return null;
        await ValidateDoctor(request.DoctorId, ct); Apply(patient, request); await repository.UpdateAsync(patient, ct); return Map(patient);
    }
    public async Task<bool> DeletePatientAsync(int id, CancellationToken ct = default)
    {
        var patient = await repository.GetByIdAsync(id, ct); if (patient is null) return false;
        await repository.DeleteAsync(patient, ct); return true;
    }
    public async Task<List<PatientDTO>> GetAdultPatientsAsync(CancellationToken ct = default) => (await repository.GetAdultAsync(ct)).Select(Map).ToList();
    public async Task<List<PatientDTO>> SearchPatientsAsync(string name, CancellationToken ct = default) => (await repository.SearchAsync(name, ct)).Select(Map).ToList();
    public async Task<List<PatientDTO>> GetPatientPageAsync(int pageNumber, int pageSize, CancellationToken ct = default) => (await repository.GetPageAsync(pageNumber, pageSize, ct)).Select(Map).ToList();
    public async Task<List<PatientDTO>> GetSortedPatientsAsync(string sortBy, bool ascending, CancellationToken ct = default) => (await repository.GetSortedAsync(sortBy, ascending, ct)).Select(Map).ToList();
    private async Task ValidateDoctor(int? doctorId, CancellationToken ct)
    {
        if (doctorId is not null && !await repository.DoctorExistsAsync(doctorId.Value, ct)) throw new ArgumentException("The specified doctor does not exist.");
    }
    private static void Apply(Patient patient, PatientWriteDTO request)
    {
        patient.Name = request.Name.Trim(); patient.Age = request.Age; patient.Gender = request.Gender.Trim();
        patient.Address = request.Address?.Trim(); patient.PhoneNumber = request.PhoneNumber?.Trim(); patient.DoctorId = request.DoctorId;
    }
    private static PatientDTO Map(Patient p) => new() { Id = p.Id, DoctorId = p.DoctorId, Name = p.Name, Age = p.Age, Gender = p.Gender ?? string.Empty, Address = p.Address, PhoneNumber = p.PhoneNumber };
    private static PatientDTO? MapOrNull(Patient? p) => p is null ? null : Map(p);
}
