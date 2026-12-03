using System;
using System.Security.Cryptography;
using System.Text;

namespace BarberBooking.Infrastructure;

/// <summary>
/// Хеширование паролей: PBKDF2-HMAC-SHA256, 210 000 итераций,
/// случайная соль 16 байт и ключ 32 байта для каждого пользователя.
/// </summary>
public static class PasswordHasher
{
    public const int Iterations = 210_000;
    public const int SaltSize = 16;
    public const int HashSize = 32;

    public static (byte[] Salt, byte[] Hash) Create(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password), salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return (salt, hash);
    }

    public static bool Verify(string password, byte[] salt, byte[] expectedHash)
    {
        if (salt is null || expectedHash is null) return false;
        var actual = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password), salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return CryptographicOperations.FixedTimeEquals(actual, expectedHash);
    }
}
