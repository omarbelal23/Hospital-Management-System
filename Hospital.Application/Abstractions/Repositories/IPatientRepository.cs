using Hospital.Domain.Entities;

namespace Hospital.Application.Abstractions.Repositories;

public interface IPatientRepository
{
    Task<List<Patient>> GetAllAsync(CancellationToken ct = default);
    Task<Patient?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(Patient patient, CancellationToken ct = default);
    Task UpdateAsync(Patient patient, CancellationToken ct = default);
    Task DeleteAsync(Patient patient, CancellationToken ct = default);
    Task<List<Patient>> GetAdultAsync(CancellationToken ct = default);
    Task<List<Patient>> SearchAsync(string name, CancellationToken ct = default);
    Task<List<Patient>> GetPageAsync(int pageNumber, int pageSize, CancellationToken ct = default);
    Task<List<Patient>> GetSortedAsync(string sortBy, bool ascending, CancellationToken ct = default);
    Task<bool> DoctorExistsAsync(int doctorId, CancellationToken ct = default);
}
