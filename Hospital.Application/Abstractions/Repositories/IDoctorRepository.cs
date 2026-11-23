using Hospital.Domain.Entities;

namespace Hospital.Application.Abstractions.Repositories;

public interface IDoctorRepository
{
    Task<List<Doctor>> GetAllAsync(CancellationToken ct = default);
    Task<Doctor?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(Doctor doctor, CancellationToken ct = default);
    Task UpdateAsync(Doctor doctor, CancellationToken ct = default);
    Task DeleteAsync(Doctor doctor, CancellationToken ct = default);
    Task<List<Doctor>> GetAdultAsync(CancellationToken ct = default);
    Task<List<Doctor>> SearchAsync(string name, CancellationToken ct = default);
    Task<List<Doctor>> GetWithPatientsAsync(CancellationToken ct = default);
    Task<List<Doctor>> GetPageAsync(int pageNumber, int pageSize, CancellationToken ct = default);
    Task<List<Doctor>> GetSortedAsync(string sortBy, bool ascending, CancellationToken ct = default);
}
