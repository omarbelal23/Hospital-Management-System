namespace Hospital.Application.Abstractions.Services;

public interface IUserService
{
    Task<string?> LoginAsync(string username, string password, CancellationToken ct = default);
    Task RegisterAsync(string username, string password, CancellationToken ct = default);
}
