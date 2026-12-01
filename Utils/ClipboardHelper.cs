using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;

namespace PasswordManager.Utils;

public static class ClipboardHelper
{
    public static readonly TimeSpan SensitiveTextLifetime = TimeSpan.FromSeconds(30);

    private static string? _sensitiveText;

    private static CancellationTokenSource? _clearCancellation;

    public static bool HasSensitiveText => _sensitiveText is not null;

    public static IClipboard? GetClipboard()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.MainWindow?.Clipboard;
        }
        return null;
    }

    public static async Task SetSensitiveTextAsync(string text)
    {
        IClipboard? clipboard = GetClipboard();
        if (clipboard is null) return;

        await clipboard.SetTextAsync(text);
        _sensitiveText = text;

        _clearCancellation?.Cancel();
        _clearCancellation?.Dispose();
        _clearCancellation = new CancellationTokenSource();

        _ = ClearAfterDelayAsync(_clearCancellation.Token);
    }

    private static async Task ClearAfterDelayAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(SensitiveTextLifetime, token);
        }
        catch (TaskCanceledException)
        {
            return;
        }
        await ClearIfOursAsync();
    }

    public static async Task ClearIfOursAsync()
    {
        string? sensitiveText = _sensitiveText;
        if (sensitiveText is null) return;

        _sensitiveText = null;
        _clearCancellation?.Cancel();

        IClipboard? clipboard = GetClipboard();
        if (clipboard is null) return;

        try
        {
            if (await clipboard.TryGetTextAsync() == sensitiveText)
            {
                await clipboard.ClearAsync();
            }
        }
        catch (Exception)
        {
        }
    }
}
