namespace PasswordManager.CustomExceptions;

public class ServerConnectionException : Exception
{
    public ServerConnectionException(Exception innerException)
        : base("Cannot connect to the server.", innerException)
    {
    }
}
