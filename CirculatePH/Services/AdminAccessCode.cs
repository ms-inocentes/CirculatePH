using System.Security.Cryptography;
using System.Text;

namespace CirculatePH.Services;

// Admin accounts can only be created from the sign-up page by someone who knows the
// access code the site owner configured ("AdminSignUp:AccessCode"). With no code
// configured, admin sign-up is switched off.
public static class AdminAccessCode
{
    public const string ConfigKey = "AdminSignUp:AccessCode";

    public static bool IsEnabled(IConfiguration config) =>
        !string.IsNullOrWhiteSpace(config[ConfigKey]);

    public static bool IsValid(IConfiguration config, string? entered)
    {
        var expected = config[ConfigKey];
        if (string.IsNullOrWhiteSpace(expected) || string.IsNullOrEmpty(entered))
            return false;

        // Hash both sides so the comparison always takes the same time and length.
        var a = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        var b = SHA256.HashData(Encoding.UTF8.GetBytes(entered));
        return CryptographicOperations.FixedTimeEquals(a, b);
    }
}
