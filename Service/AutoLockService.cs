using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using PasswordManager.Service.Platform;

namespace PasswordManager.Service;

public class AutoLockService
{
    public static readonly TimeSpan InactivityTimeout = TimeSpan.FromMinutes(5);

    private readonly ISessionLockNotifier sessionLockNotifier;
    private readonly DispatcherTimer inactivityTimer;
    private static bool inputHandlersRegistered;
    private static event Action? UserActivity;

    public event EventHandler? LockRequested;

    public bool IsRunning { get; private set; }

    public AutoLockService(ISessionLockNotifier sessionLockNotifier)
    {
        this.sessionLockNotifier = sessionLockNotifier;
        inactivityTimer = new DispatcherTimer { Interval = InactivityTimeout };
        inactivityTimer.Tick += (_, _) => RequestLock();
        RegisterInputHandlers();
    }

    public void Start()
    {
        if (IsRunning) return;
        IsRunning = true;
        UserActivity += ResetTimer;
        sessionLockNotifier.SessionLocked += OnSessionLocked;
        inactivityTimer.Start();
    }

    public void Stop()
    {
        if (!IsRunning) return;
        IsRunning = false;
        inactivityTimer.Stop();
        UserActivity -= ResetTimer;
        sessionLockNotifier.SessionLocked -= OnSessionLocked;
    }

    private void ResetTimer()
    {
        inactivityTimer.Stop();
        inactivityTimer.Start();
    }

    private void OnSessionLocked(object? sender, EventArgs e) => RequestLock();

    private void RequestLock()
    {
        if (!IsRunning) return;
        Stop();
        LockRequested?.Invoke(this, EventArgs.Empty);
    }

    private static void RegisterInputHandlers()
    {
        if (inputHandlersRegistered) return;
        inputHandlersRegistered = true;

        const RoutingStrategies tunnel = RoutingStrategies.Tunnel;
        InputElement.KeyDownEvent.AddClassHandler<Window>((_, _) => UserActivity?.Invoke(), tunnel, true);
        InputElement.PointerPressedEvent.AddClassHandler<Window>((_, _) => UserActivity?.Invoke(), tunnel, true);
        InputElement.PointerMovedEvent.AddClassHandler<Window>((_, _) => UserActivity?.Invoke(), tunnel, true);
        InputElement.PointerWheelChangedEvent.AddClassHandler<Window>((_, _) => UserActivity?.Invoke(), tunnel, true);
    }
}
