using System.Security.Cryptography;

namespace PasswordManager.Service.Crypto;

public sealed record SealedData(byte[] Nonce, byte[] Tag, byte[] CipherText);

public static class AesGcmBox
{
    public const int KeySize = 32;

    public const int NonceSize = 12;

    public const int TagSize = 16;

    public static SealedData Seal(byte[] key, ReadOnlySpan<byte> plaintext, ReadOnlySpan<byte> associatedData)
    {
        EnsureKeySize(key);
        byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);
        byte[] tag = new byte[TagSize];
        byte[] cipherText = new byte[plaintext.Length];

        using AesGcm aes = new(key, TagSize);
        aes.Encrypt(nonce, plaintext, cipherText, tag, associatedData);

        return new SealedData(nonce, tag, cipherText);
    }

    public static byte[] Open(byte[] key, SealedData data, ReadOnlySpan<byte> associatedData) =>
        Open(key, data.Nonce, data.Tag, data.CipherText, associatedData);

    public static byte[] Open(byte[] key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> tag,
        ReadOnlySpan<byte> cipherText, ReadOnlySpan<byte> associatedData)
    {
        EnsureKeySize(key);
        if (nonce.Length != NonceSize || tag.Length != TagSize)
        {
            throw new CryptographicException("Invalid nonce or tag length.");
        }

        byte[] plaintext = new byte[cipherText.Length];
        try
        {
            using AesGcm aes = new(key, TagSize);
            aes.Decrypt(nonce, cipherText, tag, plaintext, associatedData);
            return plaintext;
        }
        catch
        {
            CryptographicOperations.ZeroMemory(plaintext);
            throw;
        }
    }

    public static byte[] SealBlob(byte[] key, ReadOnlySpan<byte> plaintext, ReadOnlySpan<byte> associatedData)
    {
        SealedData sealedData = Seal(key, plaintext, associatedData);
        return [..sealedData.Nonce, ..sealedData.Tag, ..sealedData.CipherText];
    }

    public static byte[] OpenBlob(byte[] key, ReadOnlySpan<byte> blob, ReadOnlySpan<byte> associatedData)
    {
        if (blob.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("Encrypted blob is too short.");
        }

        return Open(key,
            blob[..NonceSize],
            blob.Slice(NonceSize, TagSize),
            blob[(NonceSize + TagSize)..],
            associatedData);
    }

    private static void EnsureKeySize(byte[] key)
    {
        if (key.Length != KeySize)
        {
            throw new CryptographicException($"AES-256 key must be {KeySize} bytes.");
        }
    }
}
