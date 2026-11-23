using Hospital.Domain.Entities;

namespace Hospital.Application.Abstractions.Services;

public interface IJwtTokenService
{
    string CreateToken(User user);
}
