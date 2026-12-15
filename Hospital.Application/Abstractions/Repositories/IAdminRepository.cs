using Hospital.Application.Dtos;
using Hospital.Domain.Entities;

namespace Hospital.Application.Abstractions.Repositories;

public interface IAdminRepository
{
    Task<AdminOverviewDTO> GetOverviewAsync(DateTime todayStartUtc, DateTime todayEndUtc, CancellationToken ct = default);
    Task<AdminPageDTO<AdminDoctorDTO>> GetDoctorsAsync(string? search, int? departmentId, int? specialtyId, bool? active, int page, int size, CancellationToken ct = default);
    Task<AdminDoctorDTO?> GetDoctorAsync(int id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct = default);
    Task<User?> GetDoctorUserAsync(int doctorId, CancellationToken ct = default);
    Task<EmailVerification?> GetLatestVerificationAsync(int userId, string purpose, CancellationToken ct = default);
    Task<bool> AddDoctorInvitationAsync(int doctorId, EmailVerification challenge, AdminAuditLog audit, CancellationToken ct = default);
    Task<bool> LicenseExistsAsync(string license, int? exceptId = null, CancellationToken ct = default);
    Task<bool> DepartmentSpecialtyIsActiveAsync(int departmentId, int specialtyId, CancellationToken ct = default);
    Task<string?> GetSpecialtyNameAsync(int specialtyId, CancellationToken ct = default);
    Task CreateDoctorAsync(User user, Doctor doctor, EmailVerification verification, AdminAuditLog audit, CancellationToken ct = default);
    Task<bool> UpdateDoctorAsync(int id, AdminDoctorWriteDTO request, AdminAuditLog audit, CancellationToken ct = default);
    Task<bool> SetDoctorActiveAsync(int id, bool active, AdminAuditLog audit, CancellationToken ct = default);
    Task<AdminPageDTO<DepartmentDTO>> GetDepartmentsAsync(string? search, bool? active, int page, int size, CancellationToken ct = default);
    Task<DepartmentDTO> CreateDepartmentAsync(Department department, AdminAuditLog audit, CancellationToken ct = default);
    Task<bool> UpdateDepartmentAsync(int id, Department department, AdminAuditLog audit, CancellationToken ct = default);
    Task<bool> SetDepartmentActiveAsync(int id, bool active, AdminAuditLog audit, CancellationToken ct = default);
    Task<bool> DepartmentNameExistsAsync(string normalizedName, int? exceptId = null, CancellationToken ct = default);
    Task<AdminPageDTO<SpecialtyDTO>> GetSpecialtiesAsync(string? search, int? departmentId, bool? active, int page, int size, CancellationToken ct = default);
    Task<SpecialtyDTO> CreateSpecialtyAsync(Specialty specialty, AdminAuditLog audit, CancellationToken ct = default);
    Task<bool> UpdateSpecialtyAsync(int id, Specialty specialty, AdminAuditLog audit, CancellationToken ct = default);
    Task<bool> SetSpecialtyActiveAsync(int id, bool active, AdminAuditLog audit, CancellationToken ct = default);
    Task<bool> SpecialtyNameExistsAsync(string normalizedName, int? exceptId = null, CancellationToken ct = default);
    Task<bool> ActiveDepartmentExistsAsync(int id, CancellationToken ct = default);
    Task<AdminPageDTO<AdminPatientDTO>> GetPatientsAsync(string? search, bool? active, DateTime? registeredFrom, DateTime? registeredTo, int page, int size, CancellationToken ct = default);
    Task<AdminPatientDTO?> GetPatientAsync(int id, CancellationToken ct = default);
    Task<bool> SetPatientActiveAsync(int id, bool active, AdminAuditLog audit, CancellationToken ct = default);
    Task<AdminPageDTO<AdminAppointmentDTO>> GetAppointmentsAsync(string? search, DateTime? from, DateTime? to, int? doctorId, int? patientId, int? departmentId, string? status, int page, int size, CancellationToken ct = default);
    Task<bool> CancelAppointmentAsync(int id, string reason, DateTime nowUtc, AdminAuditLog audit, CancellationToken ct = default);
    Task<AdminPageDTO<AdminAuditDTO>> GetAuditLogsAsync(string? search, DateTime? from, DateTime? to, int page, int size, CancellationToken ct = default);
}
