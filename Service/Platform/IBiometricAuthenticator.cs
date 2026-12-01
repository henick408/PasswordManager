namespace PasswordManager.Service.Platform;

public interface IBiometricAuthenticator
{
    string DisplayName { get; }

    Task<bool> IsAvailableAsync();

    Task<byte[]?> ProtectAsync(byte[] plaintext, byte[] associatedData, Func<string, Task<bool>> confirmWeakProtection);

    Task<byte[]?> UnprotectAsync(byte[] protectedData, byte[] associatedData);

    Task RemoveAsync();
}
