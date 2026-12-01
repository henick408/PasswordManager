using System.Security.Cryptography;
using System.Text;
using PasswordManager.CustomExceptions;
using PasswordManager.Dto;
using PasswordManager.Model;
using PasswordManager.Service.Crypto;

namespace PasswordManager.Service;

public class EncryptionService(UserSession session) : IEncryptionService
{
    public const short CurrentVersion = 2;
    private const string EntryAadPrefix = "PasswordManager.entry.v2|";

    public EncryptedPassword Encrypt(PasswordEntry decryptedPassword)
    {
        EnsureThatLoggedIn();
        if (decryptedPassword.Id == Guid.Empty)
        {
            decryptedPassword.Id = Guid.CreateVersion7();
        }

        byte[] plainText = Encoding.UTF8.GetBytes(decryptedPassword.ToString());
        try
        {
            SealedData sealedData = AesGcmBox.Seal(session.VaultKey!, plainText,
                BuildAssociatedData(decryptedPassword.Id));

            return new EncryptedPassword
            {
                Id = decryptedPassword.Id,
                Version = CurrentVersion,
                Content = Convert.ToBase64String(sealedData.CipherText),
                Nonce = Convert.ToBase64String(sealedData.Nonce),
                Tag = Convert.ToBase64String(sealedData.Tag)
            };
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainText);
        }
    }

    public PasswordEntry Decrypt(EncryptedPassword encryptedPassword)
    {
        EnsureThatLoggedIn();
        if (encryptedPassword.Version != CurrentVersion)
        {
            throw new CryptographicException($"Unsupported entry version {encryptedPassword.Version}.");
        }

        byte[] plainText;
        try
        {
            plainText = AesGcmBox.Open(session.VaultKey!,
                Convert.FromBase64String(encryptedPassword.Nonce),
                Convert.FromBase64String(encryptedPassword.Tag),
                Convert.FromBase64String(encryptedPassword.Content),
                BuildAssociatedData(encryptedPassword.Id));
        }
        catch (FormatException exception)
        {
            throw new CryptographicException("Entry is not valid Base64.", exception);
        }

        try
        {
            PasswordEntry decryptedPassword = PasswordEntry.FromJson(Encoding.UTF8.GetString(plainText));
            decryptedPassword.Id = encryptedPassword.Id;
            return decryptedPassword;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainText);
        }
    }

    private byte[] BuildAssociatedData(Guid entryId) =>
        Encoding.UTF8.GetBytes($"{EntryAadPrefix}{session.UserId}|{entryId:D}");

    private void EnsureThatLoggedIn()
    {
        if (!session.IsUnlocked)
        {
            throw new UnauthenticatedUserException();
        }
    }
}
