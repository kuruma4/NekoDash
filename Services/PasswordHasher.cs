using System.Security.Cryptography;
using System.Text;

namespace NekoDash.Services;

/// <summary>PBKDF2-SHA256 хеширование паролей. Формат: iter.salt.key (base64).</summary>
public static class PasswordHasher
{
    private const int Iterations = 120_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, Iterations,
            HashAlgorithmName.SHA256, KeySize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('.', 3);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iter)) return false;

        try
        {
            var salt = Convert.FromBase64String(parts[1]);
            var expected = Convert.FromBase64String(parts[2]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iter,
                HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Генерация ключа вида sk-neko-XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX.</summary>
    public static string NewApiKey()
    {
        return "sk-neko-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(20)).ToLowerInvariant();
    }
}
