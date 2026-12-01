using System.Security.Cryptography;

namespace PasswordManager.Model;

public class UserSession
{
    public byte[]? VaultKey { get; set; }

    public string? UserId { get; set; }

    public string? Email { get; set; }

    public byte[]? WrappedVaultKey { get; set; }

    public bool IsUnlocked => VaultKey is not null && UserId is not null;

    public void Clear()
    {
        if (VaultKey is not null)
        {
            CryptographicOperations.ZeroMemory(VaultKey);
        }
        VaultKey = null;
        UserId = null;
        Email = null;
        WrappedVaultKey = null;
    }
}
