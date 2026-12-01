using System.Runtime.InteropServices;

namespace PasswordManager.Platform.Windows;

internal static class TpmDetector
{
    private const string PlatformCryptoProvider = "Microsoft Platform Crypto Provider";

    public static bool IsTpmAvailable()
    {
        try
        {
            int status = NCryptOpenStorageProvider(out IntPtr provider, PlatformCryptoProvider, 0);
            if (status != 0) return false;
            NCryptFreeObject(provider);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    [DllImport("ncrypt.dll", CharSet = CharSet.Unicode)]
    private static extern int NCryptOpenStorageProvider(out IntPtr phProvider, string pszProviderName, int dwFlags);

    [DllImport("ncrypt.dll")]
    private static extern int NCryptFreeObject(IntPtr hObject);
}
