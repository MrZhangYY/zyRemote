using System.Security.Cryptography;

namespace PcAgent;

public sealed class AuthService
{
    private readonly HashSet<string> _tokens = [];

    public AuthService()
    {
        Pin = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
    }

    public string Pin { get; }

    public bool ValidatePin(string? pin)
    {
        return string.Equals(Pin, pin, StringComparison.Ordinal);
    }

    public string CreateSession()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        var token = Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        lock (_tokens)
        {
            _tokens.Add(token);
        }

        return token;
    }

    public bool ValidateToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        lock (_tokens)
        {
            return _tokens.Contains(token);
        }
    }
}
