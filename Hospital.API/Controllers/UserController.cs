using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;

namespace Hospital.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
public sealed class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService) => _userService = userService;

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDTO request)
    {
        var token = await _userService.LoginAsync(request.Username, request.Password, HttpContext.RequestAborted);
        if (token is null)
            return Unauthorized(new { message = "Invalid username or password." });

        return Ok(new { accessToken = token, tokenType = "Bearer" });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDTO request)
    {
        try
        {
            await _userService.RegisterAsync(request.Username, request.Password, HttpContext.RequestAborted);
            return StatusCode(StatusCodes.Status201Created,
                new { message = "User registered successfully." });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }
}
