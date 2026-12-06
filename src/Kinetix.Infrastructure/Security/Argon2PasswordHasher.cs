using System.Security.Cryptography;
using System.Text;
using Kinetix.Core.Interfaces;
using Konscious.Security.Cryptography;

namespace Kinetix.Infrastructure.Security;

public sealed class Argon2PasswordHasher : IPasswordHasher
{
    private const int SaltSizeBytes = 16;
    private const int HashSizeBytes = 32;
    private const int MemorySizeKb = 65536;
    private const int Iterations = 4;
    private const int DegreeOfParallelism = 2;

    public string HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        byte[] hash = ComputeArgon2id(password, salt, MemorySizeKb, Iterations, DegreeOfParallelism);

        return $"$argon2id$v=19$m={MemorySizeKb},t={Iterations},p={DegreeOfParallelism}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool VerifyPassword(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(password) ||
            string.IsNullOrWhiteSpace(storedHash) ||
            !storedHash.StartsWith("$argon2id$", StringComparison.Ordinal))
            return false;

        try
        {

            var parts = storedHash.Split('$', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 5 || parts[0] != "argon2id")
                return false;

            var paramParts = parts[2].Split(',');
            int memoryKb = int.Parse(paramParts[0].Split('=')[1]);
            int iterations = int.Parse(paramParts[1].Split('=')[1]);
            int parallelism = int.Parse(paramParts[2].Split('=')[1]);

            byte[] salt = Convert.FromBase64String(parts[3]);
            byte[] expectedHash = Convert.FromBase64String(parts[4]);

            byte[] actualHash = ComputeArgon2id(password, salt, memoryKb, iterations, parallelism);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch
        {
            return false;
        }
    }

    private static byte[] ComputeArgon2id(string password, byte[] salt, int memoryKb, int iterations, int parallelism)
    {
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            DegreeOfParallelism = parallelism,
            MemorySize = memoryKb,
            Iterations = iterations
        };
        return argon2.GetBytes(HashSizeBytes);
    }
}
