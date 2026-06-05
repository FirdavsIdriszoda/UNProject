using System.Security.Cryptography;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;

namespace Server.Services;

/// <summary>
/// Хэширование паролей через PBKDF2 (HMAC-SHA256). На каждый пароль —
/// случайная соль 128 бит и 210 000 итераций (рекомендация OWASP 2023+).
/// </summary>
public class PasswordHasher
{
    private const int SaltSize = 16;       // 128 бит
    private const int KeySize = 32;        // 256 бит
    private const int Iterations = 210_000;
    private const KeyDerivationPrf Prf = KeyDerivationPrf.HMACSHA256;

    public (string Hash, string Salt) Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = KeyDerivation.Pbkdf2(password, salt, Prf, Iterations, KeySize);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public bool Verify(string password, string storedHash, string storedSalt)
    {
        byte[] salt = Convert.FromBase64String(storedSalt);
        byte[] expected = Convert.FromBase64String(storedHash);
        byte[] actual = KeyDerivation.Pbkdf2(password, salt, Prf, Iterations, KeySize);
        // Сравнение в постоянном времени, чтобы исключить timing-атаки.
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
