using Hospital.Application.Dtos;

namespace Hospital.Application.Abstractions.Services;

public interface IAdminService
{
    Task<AdminOverviewDTO> GetOverviewAsync(CancellationToken ct = default);
    Task<AdminPageDTO<AdminDoctorDTO>> GetDoctorsAsync(string? search, int? departmentId, int? specialtyId, bool? active, int page, int size, CancellationToken ct = default);
    Task<AdminDoctorDTO?> GetDoctorAsync(int id, CancellationToken ct = default);
    Task<DoctorInvitationDTO> CreateDoctorAsync(AdminDoctorWriteDTO request, int actorId, string? ip, CancellationToken ct = default);
    Task<bool> ResendDoctorInvitationAsync(int id, int actorId, string? ip, CancellationToken ct = default);
    Task<bool> UpdateDoctorAsync(int id, AdminDoctorWriteDTO request, int actorId, string? ip, CancellationToken ct = default);
    Task<bool> SetDoctorActiveAsync(int id, bool active, int actorId, string? ip, CancellationToken ct = default);
    Task<AdminPageDTO<DepartmentDTO>> GetDepartmentsAsync(string? search, bool? active, int page, int size, CancellationToken ct = default);
    Task<DepartmentDTO> CreateDepartmentAsync(DepartmentWriteDTO request, int actorId, string? ip, CancellationToken ct = default);
    Task<bool> UpdateDepartmentAsync(int id, DepartmentWriteDTO request, int actorId, string? ip, CancellationToken ct = default);
    Task<bool> SetDepartmentActiveAsync(int id, bool active, int actorId, string? ip, CancellationToken ct = default);
    Task<AdminPageDTO<SpecialtyDTO>> GetSpecialtiesAsync(string? search, int? departmentId, bool? active, int page, int size, CancellationToken ct = default);
    Task<SpecialtyDTO> CreateSpecialtyAsync(SpecialtyWriteDTO request, int actorId, string? ip, CancellationToken ct = default);
    Task<bool> UpdateSpecialtyAsync(int id, SpecialtyWriteDTO request, int actorId, string? ip, CancellationToken ct = default);
    Task<bool> SetSpecialtyActiveAsync(int id, bool active, int actorId, string? ip, CancellationToken ct = default);
    Task<AdminPageDTO<AdminPatientDTO>> GetPatientsAsync(string? search, bool? active, DateTime? from, DateTime? to, int page, int size, CancellationToken ct = default);
    Task<AdminPatientDTO?> GetPatientAsync(int id, CancellationToken ct = default);
    Task<bool> SetPatientActiveAsync(int id, bool active, int actorId, string? ip, CancellationToken ct = default);
    Task<AdminPageDTO<AdminAppointmentDTO>> GetAppointmentsAsync(string? search, DateTime? from, DateTime? to, int? doctorId, int? patientId, int? departmentId, string? status, int page, int size, CancellationToken ct = default);
    Task<bool> CancelAppointmentAsync(int id, string reason, int actorId, string? ip, CancellationToken ct = default);
    Task<AdminPageDTO<AdminAuditDTO>> GetAuditLogsAsync(string? search, DateTime? from, DateTime? to, int page, int size, CancellationToken ct = default);
}
