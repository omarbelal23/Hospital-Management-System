using Hospital.Application.Dtos;

namespace Hospital.Application.Abstractions.Services;

public interface IDoctorService
{
    Task<List<DoctorDTO>> GetAllDoctorsAsync(CancellationToken ct = default);
    Task<DoctorDTO?> GetDoctorByIdAsync(int id, CancellationToken ct = default);
    Task<DoctorDTO> CreateDoctorAsync(DoctorCreateDto doctor, CancellationToken ct = default);
    Task<DoctorDTO?> UpdateDoctorAsync(int id, DoctorUpdateDto doctor, CancellationToken ct = default);
    Task<bool> DeleteDoctorAsync(int id, CancellationToken ct = default);
    Task<List<DoctorDTO>> GetAdultDoctorsAsync(CancellationToken ct = default);
    Task<List<DoctorDTO>> SearchDoctorsAsync(string name, CancellationToken ct = default);
    Task<List<DoctorDetailDTO>> GetDoctorsWithPatientsAsync(CancellationToken ct = default);
    Task<List<DoctorDTO>> GetDoctorPageAsync(int pageNumber, int pageSize, CancellationToken ct = default);
    Task<List<DoctorDTO>> GetSortedDoctorsAsync(string sortBy, bool ascending, CancellationToken ct = default);
}
