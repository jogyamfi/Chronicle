using System.Security.Cryptography;

namespace Chronicle.Web.Services;

/// <summary>
/// PBKDF2-HMAC-SHA256 hashing for the single local admin credential. Deliberately hand-rolled on
/// BCL primitives rather than pulling in ASP.NET Identity, which this app otherwise avoids.
/// Encoded form: <c>v1.{iterations}.{base64 salt}.{base64 subkey}</c>.
/// </summary>
public static class PasswordHasher
{
    private const int SaltBytes = 16;
    private const int SubkeyBytes = 32;

    // OWASP guidance for PBKDF2-HMAC-SHA256; stored per-hash so it can be raised without breaking old hashes.
    private const int DefaultIterations = 210_000;

    public static string Hash(string password, int iterations = DefaultIterations)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var subkey = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, SubkeyBytes);
        return $"v1.{iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(subkey)}";
    }

    public static bool Verify(string password, string? encodedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(encodedHash))
        {
            return false;
        }

        var parts = encodedHash.Split('.');
        if (parts.Length != 4 || parts[0] != "v1" || !int.TryParse(parts[1], out var iterations) || iterations < 1)
        {
            return false;
        }

        byte[] salt;
        byte[] expected;
        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expected = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        if (salt.Length == 0 || expected.Length == 0)
        {
            return false;
        }

        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
