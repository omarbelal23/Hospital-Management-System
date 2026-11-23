using Hospital.Application.Abstractions.Repositories;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class PatientRepository(HospitalDbContext db) : IPatientRepository
{
    public Task<List<Patient>> GetAllAsync(CancellationToken ct = default) => db.Patients.AsNoTracking().OrderBy(p => p.Id).ToListAsync(ct);
    public Task<Patient?> GetByIdAsync(int id, CancellationToken ct = default) => db.Patients.FirstOrDefaultAsync(p => p.Id == id, ct);
    public async Task AddAsync(Patient patient, CancellationToken ct = default) { db.Patients.Add(patient); await db.SaveChangesAsync(ct); }
    public async Task UpdateAsync(Patient patient, CancellationToken ct = default) { db.Patients.Update(patient); await db.SaveChangesAsync(ct); }
    public async Task DeleteAsync(Patient patient, CancellationToken ct = default) { db.Patients.Remove(patient); await db.SaveChangesAsync(ct); }
    public Task<List<Patient>> GetAdultAsync(CancellationToken ct = default) => db.Patients.AsNoTracking().Where(p => p.Age >= 18).OrderBy(p => p.Id).ToListAsync(ct);
    public Task<List<Patient>> SearchAsync(string name, CancellationToken ct = default) => db.Patients.AsNoTracking()
        .Where(p => p.Name != null && EF.Functions.Like(p.Name, $"%{name.Trim()}%")).OrderBy(p => p.Id).ToListAsync(ct);
    public Task<List<Patient>> GetPageAsync(int pageNumber, int pageSize, CancellationToken ct = default) => db.Patients.AsNoTracking().OrderBy(p => p.Id)
        .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(ct);
    public Task<List<Patient>> GetSortedAsync(string sortBy, bool ascending, CancellationToken ct = default)
    {
        var query = db.Patients.AsNoTracking();
        query = sortBy.Trim().ToLowerInvariant() switch
        {
            "name" => ascending ? query.OrderBy(p => p.Name) : query.OrderByDescending(p => p.Name),
            "age" => ascending ? query.OrderBy(p => p.Age) : query.OrderByDescending(p => p.Age),
            "id" => ascending ? query.OrderBy(p => p.Id) : query.OrderByDescending(p => p.Id),
            _ => throw new ArgumentException("Sort field must be name, age, or id.", nameof(sortBy))
        };
        return query.ToListAsync(ct);
    }
    public Task<bool> DoctorExistsAsync(int doctorId, CancellationToken ct = default) => db.Doctors.AnyAsync(d => d.Id == doctorId, ct);
}
