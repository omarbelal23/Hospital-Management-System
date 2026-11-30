using Hospital.Application.Dtos;

namespace Hospital.Application.Abstractions.Services;

public interface IUserService
{
    Task<string?> LoginAsync(string email, string password, CancellationToken ct = default);
    Task RegisterAsync(RegisterDTO request, CancellationToken ct = default);
    Task<AuthFlowResult> VerifyEmailAsync(string email, string code, CancellationToken ct = default);
    Task<AuthFlowResult> ResendVerificationAsync(string email, CancellationToken ct = default);
    Task<AuthFlowResult> RequestPasswordResetAsync(string email, CancellationToken ct = default);
    Task<AuthFlowResult> ResetPasswordAsync(string email, string code, string newPassword, CancellationToken ct = default);
    Task<AuthFlowResult> ActivateDoctorAsync(string email, string code, string password, CancellationToken ct = default);
}
