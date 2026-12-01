using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PasswordManager.CustomExceptions;
using PasswordManager.Dto;
using PasswordManager.Model;
using PasswordManager.Repository;
using PasswordManager.Service.Crypto;
using PasswordManager.Utils;
using Supabase.Gotrue;
using Supabase.Gotrue.Exceptions;

namespace PasswordManager.Service;

public class AuthService(Supabase.Client supabase, UserSession userSession, UserKeysRepository userKeysRepository)
    : IAuthService
{
    private const string VaultKeyAadPrefix = "PasswordManager.vault-key.v1|";

    public async Task SignUpAsync(UserRequest request)
    {
        using DerivedKeys keys = await MasterKeyDerivation.DeriveAsync(request.Email, request.Password);
        try
        {
            await supabase.Auth.SignUp(request.Email, keys.AuthKeyBase64);
        }
        catch (GotrueException exception)
        {
            throw TranslateAuthException(exception);
        }
    }

    public async Task SignInAsync(UserRequest request)
    {
        using DerivedKeys keys = await MasterKeyDerivation.DeriveAsync(request.Email, request.Password);

        Session? session;
        try
        {
            session = await supabase.Auth.SignIn(request.Email, keys.AuthKeyBase64);
        }
        catch (GotrueException exception)
        {
            throw TranslateAuthException(exception);
        }

        string? userId = supabase.Auth.CurrentUser?.Id;
        if (session is null || userId is null)
        {
            throw new VaultUnlockException("Supabase did not return a session.");
        }

        try
        {
            (byte[] vaultKey, byte[] wrappedVaultKey) = await LoadOrCreateVaultKeyAsync(keys.Kek, userId);
            userSession.Clear();
            userSession.VaultKey = vaultKey;
            userSession.WrappedVaultKey = wrappedVaultKey;
            userSession.UserId = userId;
            userSession.Email = request.Email;
        }
        catch (Exception exception)
        {
            SignOut();
            if (NetworkErrors.IsConnectionProblem(exception))
            {
                throw new ServerConnectionException(exception);
            }
            throw exception as VaultUnlockException
                  ?? new VaultUnlockException("Unable to unlock the vault.", exception);
        }
    }

    public string? CurrentEmail => userSession.Email;

    public async Task<bool> VerifyMasterPasswordAsync(string password)
    {
        string? email = userSession.Email;
        string? userId = userSession.UserId;
        byte[]? wrappedVaultKey = userSession.WrappedVaultKey;
        if (email is null || userId is null || wrappedVaultKey is null) return false;

        using DerivedKeys keys = await MasterKeyDerivation.DeriveAsync(email, password);
        try
        {
            byte[] vaultKey = AesGcmBox.OpenBlob(keys.Kek, wrappedVaultKey, VaultKeyAad(userId));
            CryptographicOperations.ZeroMemory(vaultKey);
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    public void SignOut()
    {
        supabase.Auth.SignOut();
        userSession.Clear();
    }

    private async Task<(byte[] VaultKey, byte[] WrappedVaultKey)> LoadOrCreateVaultKeyAsync(byte[] kek, string userId)
    {
        byte[] aad = VaultKeyAad(userId);
        UserKeys? userKeys = await userKeysRepository.GetAsync();

        if (userKeys is null)
        {
            byte[] newVaultKey = RandomNumberGenerator.GetBytes(AesGcmBox.KeySize);
            byte[] newWrapped = AesGcmBox.SealBlob(kek, newVaultKey, aad);
            await userKeysRepository.InsertAsync(new UserKeys
            {
                KdfVersion = MasterKeyDerivation.CurrentVersion,
                WrappedVaultKey = Convert.ToBase64String(newWrapped)
            });
            return (newVaultKey, newWrapped);
        }

        if (userKeys.KdfVersion != MasterKeyDerivation.CurrentVersion)
        {
            throw new VaultUnlockException($"Unsupported key derivation version {userKeys.KdfVersion}.");
        }

        byte[] wrapped;
        try
        {
            wrapped = Convert.FromBase64String(userKeys.WrappedVaultKey);
        }
        catch (FormatException exception)
        {
            throw new VaultUnlockException("The stored vault key is corrupted.", exception);
        }

        try
        {
            return (AesGcmBox.OpenBlob(kek, wrapped, aad), wrapped);
        }
        catch (CryptographicException exception)
        {
            throw new VaultUnlockException(
                "The vault key cannot be unlocked with this master password.", exception);
        }
    }

    private static byte[] VaultKeyAad(string userId) => Encoding.UTF8.GetBytes(VaultKeyAadPrefix + userId);

    private static Exception TranslateAuthException(GotrueException exception)
    {
        if (NetworkErrors.IsConnectionProblem(exception))
        {
            return new ServerConnectionException(exception);
        }

        AuthError? error = null;
        try
        {
            error = JsonSerializer.Deserialize<AuthError>(exception.Message);
        }
        catch (JsonException)
        {
        }
        return new SupabaseAuthException(error ?? new AuthError(), exception.Reason);
    }
}
