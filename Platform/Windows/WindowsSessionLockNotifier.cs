using Avalonia.Threading;
using Microsoft.Win32;
using PasswordManager.Service.Platform;

namespace PasswordManager.Platform.Windows;

public class WindowsSessionLockNotifier : ISessionLockNotifier
{
    private EventHandler? sessionLocked;

    public event EventHandler? SessionLocked
    {
        add
        {
            if (sessionLocked is null)
            {
                SystemEvents.SessionSwitch += OnSessionSwitch;
            }
            sessionLocked += value;
        }
        remove
        {
            sessionLocked -= value;
            if (sessionLocked is null)
            {
                SystemEvents.SessionSwitch -= OnSessionSwitch;
            }
        }
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason != SessionSwitchReason.SessionLock) return;
        Dispatcher.UIThread.Post(() => sessionLocked?.Invoke(this, EventArgs.Empty));
    }
}
