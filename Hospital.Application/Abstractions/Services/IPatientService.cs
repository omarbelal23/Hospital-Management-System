using Hospital.Application.Dtos;

namespace Hospital.Application.Abstractions.Services;

public interface IPatientService
{
    Task<List<PatientDTO>> GetAllPatientsAsync(CancellationToken ct = default);
    Task<PatientDTO?> GetPatientByIdAsync(int id, CancellationToken ct = default);
    Task<PatientDTO> CreatePatientAsync(PatientWriteDTO request, CancellationToken ct = default);
    Task<PatientDTO?> UpdatePatientAsync(int id, PatientWriteDTO request, CancellationToken ct = default);
    Task<bool> DeletePatientAsync(int id, CancellationToken ct = default);
    Task<List<PatientDTO>> GetAdultPatientsAsync(CancellationToken ct = default);
    Task<List<PatientDTO>> SearchPatientsAsync(string name, CancellationToken ct = default);
    Task<List<PatientDTO>> GetPatientPageAsync(int pageNumber, int pageSize, CancellationToken ct = default);
    Task<List<PatientDTO>> GetSortedPatientsAsync(string sortBy, bool ascending, CancellationToken ct = default);
}
