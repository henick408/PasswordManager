namespace PasswordManager.Service.Platform;

public interface ISessionLockNotifier
{
    event EventHandler? SessionLocked;
}
