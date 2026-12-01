namespace PasswordManager.CustomExceptions;

public class VaultUnlockException : Exception
{
    public VaultUnlockException(string message, Exception? innerException = null) : base(message, innerException)
    {
    }
}
