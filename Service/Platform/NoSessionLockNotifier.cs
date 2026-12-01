namespace PasswordManager.Service.Platform;

public class NoSessionLockNotifier : ISessionLockNotifier
{
    public event EventHandler? SessionLocked
    {
        add { }
        remove { }
    }
}
