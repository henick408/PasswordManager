namespace PasswordManager.CustomExceptions;

public class PasswordNotFoundException : Exception
{
    public Guid PasswordId { get; }

    public PasswordNotFoundException(Guid id) : base($"Password with ID = {id} was not found")
    {
        PasswordId = id;
    }
}
