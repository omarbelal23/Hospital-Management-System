using Hospital.API.Controllers;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Hospital.Tests;

public sealed class PasswordResetPrivacyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ForgotPassword_ProviderFailureAndUnknownAccountReturnSameGenericResponse(bool providerFails)
    {
        var controller = CreateController(new StubUserService
        {
            ForgotPasswordFailure = providerFails ? new EmailProviderUnavailableException("private delivery detail") : null
        });

        var result = Assert.IsType<OkObjectResult>(await controller.ForgotPassword(new EmailRequestDTO { Email = "person@example.test" }));
        var body = Assert.IsType<AuthFlowResult>(result.Value);
        Assert.True(body.Succeeded);
        Assert.Equal("If the verified account exists, a reset code will be sent.", body.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ResendVerification_CooldownAndProviderFailureReturnSameGenericResponse(bool providerFails)
    {
        var controller = CreateController(new StubUserService
        {
            ResendFailure = providerFails ? new EmailProviderUnavailableException("private delivery detail") : null,
            ResendResult = new AuthFlowResult(false, "account-specific cooldown", DateTime.UtcNow.AddSeconds(30))
        });

        var result = Assert.IsType<OkObjectResult>(await controller.ResendVerification(new EmailRequestDTO { Email = "person@example.test" }));
        var body = Assert.IsType<AuthFlowResult>(result.Value);
        Assert.True(body.Succeeded);
        Assert.Equal("If the account can receive a verification message, one will be sent.", body.Message);
        Assert.Null(body.ResendAvailableAtUtc);
    }

    private static UserController CreateController(IUserService service) => new(service)
    {
        ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
    };

    private sealed class StubUserService : IUserService
    {
        public Exception? ForgotPasswordFailure { get; init; }
        public Exception? ResendFailure { get; init; }
        public AuthFlowResult ResendResult { get; init; } = new(true, "ok");

        public Task<string?> LoginAsync(string email, string password, CancellationToken ct = default) => Task.FromResult<string?>(null);
        public Task RegisterAsync(RegisterDTO request, CancellationToken ct = default) => Task.CompletedTask;
        public Task<AuthFlowResult> VerifyEmailAsync(string email, string code, CancellationToken ct = default) => Task.FromResult(new AuthFlowResult(false, "invalid"));
        public Task<AuthFlowResult> ResendVerificationAsync(string email, CancellationToken ct = default) =>
            ResendFailure is null ? Task.FromResult(ResendResult) : Task.FromException<AuthFlowResult>(ResendFailure);
        public Task<AuthFlowResult> RequestPasswordResetAsync(string email, CancellationToken ct = default) =>
            ForgotPasswordFailure is null ? Task.FromResult(new AuthFlowResult(true, "internal response")) : Task.FromException<AuthFlowResult>(ForgotPasswordFailure);
        public Task<PasswordResetTicketResult> VerifyPasswordResetCodeAsync(string email, string code, CancellationToken ct = default) => Task.FromResult(new PasswordResetTicketResult(false, "The code is invalid, expired, or no longer usable."));
        public Task<AuthFlowResult> ResetPasswordAsync(string ticket, string newPassword, CancellationToken ct = default) => Task.FromResult(new AuthFlowResult(false, "invalid"));
        public Task<AuthFlowResult> ActivateDoctorAsync(string email, string code, string password, CancellationToken ct = default) => Task.FromResult(new AuthFlowResult(false, "invalid"));
    }
}
