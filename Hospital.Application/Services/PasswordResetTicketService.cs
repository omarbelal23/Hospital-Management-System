using System.Security.Cryptography;
using System.Text;
using Hospital.Application.Abstractions.Services;

namespace Hospital.Application.Services;

/// <summary>
/// Stateless, signed password-reset ticket: <c>v1.&lt;email&gt;.&lt;expiryTicks&gt;.&lt;signature&gt;</c>.
/// Signing keeps the flow free of extra storage while still expiring quickly.
/// </summary>
public sealed class PasswordResetTicketService(string signingKey, TimeProvider timeProvider) : IPasswordResetTicketService
{
    private const string Version = "v1";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);
    private readonly byte[] _key = Encoding.UTF8.GetBytes(signingKey);

    public PasswordResetTicket Issue(string email)
    {
        var expiresAtUtc = timeProvider.GetUtcNow().UtcDateTime.Add(Lifetime);
        var payload = $"{Version}.{Encode(email)}.{expiresAtUtc.Ticks}";
        return new PasswordResetTicket($"{payload}.{Sign(payload)}", expiresAtUtc);
    }

    public bool TryValidate(string? ticket, out string email)
    {
        email = string.Empty;
        if (string.IsNullOrWhiteSpace(ticket)) return false;
        var parts = ticket.Split('.');
        if (parts.Length != 4 || parts[0] != Version) return false;
        var payload = $"{parts[0]}.{parts[1]}.{parts[2]}";
        var expected = Encoding.UTF8.GetBytes(Sign(payload));
        var actual = Encoding.UTF8.GetBytes(parts[3]);
        if (expected.Length != actual.Length || !CryptographicOperations.FixedTimeEquals(expected, actual)) return false;
        if (!long.TryParse(parts[2], out var ticks)) return false;
        if (new DateTime(ticks, DateTimeKind.Utc) <= timeProvider.GetUtcNow().UtcDateTime) return false;
        try
        {
            email = Decode(parts[1]);
        }
        catch (FormatException)
        {
            return false;
        }
        return email.Length > 0;
    }

    private string Sign(string payload)
    {
        var signature = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(payload));
        return Base64Url(signature);
    }

    private static string Encode(string value) => Base64Url(Encoding.UTF8.GetBytes(value));

    private static string Decode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
        return Encoding.UTF8.GetString(Convert.FromBase64String(padded));
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
