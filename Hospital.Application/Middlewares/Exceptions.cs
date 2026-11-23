
namespace Hospital.Application.Middlewares;

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}
