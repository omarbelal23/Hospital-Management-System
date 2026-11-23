namespace Hospital.Application.Middlewares;

public sealed class ConflictException(string message) : Exception(message);
