using Hospital.Application.Abstractions.Repositories;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class DoctorRepository(HospitalDbContext db) : IDoctorRepository
{
    public Task<List<Doctor>> GetAllAsync(CancellationToken ct = default) => db.Doctors.AsNoTracking().OrderBy(d => d.Id).ToListAsync(ct);
    public Task<Doctor?> GetByIdAsync(int id, CancellationToken ct = default) => db.Doctors.Include(d => d.Patients).FirstOrDefaultAsync(d => d.Id == id, ct);
    public async Task AddAsync(Doctor doctor, CancellationToken ct = default) { db.Doctors.Add(doctor); await db.SaveChangesAsync(ct); }
    public async Task UpdateAsync(Doctor doctor, CancellationToken ct = default) { db.Doctors.Update(doctor); await db.SaveChangesAsync(ct); }
    public async Task DeleteAsync(Doctor doctor, CancellationToken ct = default) { db.Doctors.Remove(doctor); await db.SaveChangesAsync(ct); }
    public Task<List<Doctor>> GetAdultAsync(CancellationToken ct = default) => db.Doctors.AsNoTracking().Where(d => d.Patients.Any(p => p.Age >= 18)).OrderBy(d => d.Id).ToListAsync(ct);
    public Task<List<Doctor>> SearchAsync(string name, CancellationToken ct = default) => db.Doctors.AsNoTracking()
        .Where(d => d.Name != null && EF.Functions.Like(d.Name, $"%{name.Trim()}%")).OrderBy(d => d.Id).ToListAsync(ct);
    public Task<List<Doctor>> GetWithPatientsAsync(CancellationToken ct = default) => db.Doctors.AsNoTracking().Include(d => d.Patients)
        .Where(d => d.Patients.Any()).OrderBy(d => d.Id).ToListAsync(ct);
    public Task<List<Doctor>> GetPageAsync(int pageNumber, int pageSize, CancellationToken ct = default) => db.Doctors.AsNoTracking().OrderBy(d => d.Id)
        .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(ct);
    public Task<List<Doctor>> GetSortedAsync(string sortBy, bool ascending, CancellationToken ct = default)
    {
        var query = db.Doctors.AsNoTracking();
        query = sortBy.Trim().ToLowerInvariant() switch
        {
            "name" => ascending ? query.OrderBy(d => d.Name) : query.OrderByDescending(d => d.Name),
            "specialty" => ascending ? query.OrderBy(d => d.Specialty) : query.OrderByDescending(d => d.Specialty),
            "id" => ascending ? query.OrderBy(d => d.Id) : query.OrderByDescending(d => d.Id),
            _ => throw new ArgumentException("Sort field must be name, specialty, or id.", nameof(sortBy))
        };
        return query.ToListAsync(ct);
    }
}
