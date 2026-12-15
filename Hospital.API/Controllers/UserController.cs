using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hospital.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
public sealed class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService) => _userService = userService;

    [HttpPost("login")]
    [EnableRateLimiting("public-auth")]
    public async Task<IActionResult> Login(LoginDTO request)
    {
        var token = await _userService.LoginAsync(request.Email, request.Password, HttpContext.RequestAborted);
        if (token is null)
            return Unauthorized(new { message = "Invalid username or password." });

        return Ok(new { accessToken = token, tokenType = "Bearer" });
    }

    [HttpPost("register")]
    [EnableRateLimiting("public-auth")]
    public async Task<IActionResult> Register(RegisterDTO request)
    {
        try
        {
            await _userService.RegisterAsync(request, HttpContext.RequestAborted);
            return StatusCode(StatusCodes.Status201Created,
                new { message = "Registration started. Check your email for the verification code.", email = request.Email.Trim() });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (EmailProviderUnavailableException exception)
        {
            return StatusCode(503, new { message = exception.Message });
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { message = "An account with this email already exists." });
        }
    }

    [HttpPost("verify-email")]
    [EnableRateLimiting("public-auth")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailDTO request) => Flow(await _userService.VerifyEmailAsync(request.Email, request.Code, HttpContext.RequestAborted));

    [HttpPost("resend-verification")]
    [EnableRateLimiting("public-auth")]
    public async Task<IActionResult> ResendVerification(EmailRequestDTO request)
    {
        try { await _userService.ResendVerificationAsync(request.Email, HttpContext.RequestAborted); }
        catch (EmailProviderUnavailableException) { /* Delivery diagnostics are logged by the provider; keep this endpoint non-enumerating. */ }
        return Ok(new AuthFlowResult(true, "If the account can receive a verification message, one will be sent."));
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting("public-auth")]
    public async Task<IActionResult> ForgotPassword(EmailRequestDTO request)
    {
        try { await _userService.RequestPasswordResetAsync(request.Email, HttpContext.RequestAborted); }
        catch (EmailProviderUnavailableException) { /* Delivery diagnostics are logged by the provider; keep this endpoint non-enumerating. */ }
        return Ok(new AuthFlowResult(true, "If the verified account exists, a reset code will be sent."));
    }

    [HttpPost("forgot-password/verify")]
    [EnableRateLimiting("public-auth")]
    public async Task<IActionResult> VerifyResetCode(PasswordResetVerifyDTO request)
    {
        var result = await _userService.VerifyPasswordResetCodeAsync(request.Email, request.Code, HttpContext.RequestAborted);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("public-auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordDTO request) => Flow(await _userService.ResetPasswordAsync(request.Ticket, request.NewPassword, HttpContext.RequestAborted));

    [HttpPost("activate-doctor")]
    [EnableRateLimiting("public-auth")]
    public async Task<IActionResult> ActivateDoctor(ActivateDoctorDTO request) => Flow(await _userService.ActivateDoctorAsync(request.Email, request.Code, request.Password, HttpContext.RequestAborted));

    private IActionResult Flow(AuthFlowResult result) => result.Succeeded ? Ok(result) : BadRequest(result);
}
