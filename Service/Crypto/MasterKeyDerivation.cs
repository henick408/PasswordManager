using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace PasswordManager.Service.Crypto;

public sealed class DerivedKeys : IDisposable
{
    public byte[] AuthKey { get; }

    public byte[] Kek { get; }

    public DerivedKeys(byte[] authKey, byte[] kek)
    {
        AuthKey = authKey;
        Kek = kek;
    }

    public string AuthKeyBase64 => Convert.ToBase64String(AuthKey);

    public void Dispose()
    {
        CryptographicOperations.ZeroMemory(AuthKey);
        CryptographicOperations.ZeroMemory(Kek);
    }
}

public static class MasterKeyDerivation
{
    public const short CurrentVersion = 1;

    private const int KeySize = 32;

    private const int Argon2MemoryKiB = 64 * 1024;

    private const int Argon2Iterations = 3;

    private const int Argon2Parallelism = 4;

    private const string SaltPrefix = "PasswordManager.kdf.v1|";

    private static readonly byte[] AuthKeyInfo = "PasswordManager.auth.v1"u8.ToArray();

    private static readonly byte[] KekInfo = "PasswordManager.kek.v1"u8.ToArray();

    public static async Task<DerivedKeys> DeriveAsync(string email, string password)
    {
        byte[] salt = SHA256.HashData(Encoding.UTF8.GetBytes(SaltPrefix + NormalizeEmail(email)));
        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
        byte[]? masterKey = null;
        try
        {
            masterKey = await Task.Run(() =>
            {
                using Argon2id argon2 = new(passwordBytes)
                {
                    Salt = salt,
                    MemorySize = Argon2MemoryKiB,
                    Iterations = Argon2Iterations,
                    DegreeOfParallelism = Argon2Parallelism
                };
                return argon2.GetBytes(KeySize);
            });

            byte[] authKey = HKDF.Expand(HashAlgorithmName.SHA256, masterKey, KeySize, AuthKeyInfo);
            byte[] kek = HKDF.Expand(HashAlgorithmName.SHA256, masterKey, KeySize, KekInfo);
            return new DerivedKeys(authKey, kek);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
            if (masterKey is not null)
            {
                CryptographicOperations.ZeroMemory(masterKey);
            }
        }
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
