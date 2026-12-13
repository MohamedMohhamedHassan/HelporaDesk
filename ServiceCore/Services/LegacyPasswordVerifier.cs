using System.Security.Cryptography;
using System.Text;

namespace ServiceCore.Services;

/// <summary>
/// Verifies the legacy SHA-256 format only so existing users can migrate at login.
/// New passwords must always be created with ASP.NET Core PasswordHasher.
/// </summary>
public static class LegacyPasswordVerifier
{
    public static bool Verify(string password, string? storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
            return false;

        byte[] expected;
        try
        {
            expected = Convert.FromBase64String(storedHash);
        }
        catch (FormatException)
        {
            return false;
        }

        var candidate = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return CryptographicOperations.FixedTimeEquals(candidate, expected);
    }
}
