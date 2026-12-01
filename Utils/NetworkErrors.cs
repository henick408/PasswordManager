using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;

namespace PasswordManager.Utils;

public static class NetworkErrors
{
    public static bool IsConnectionProblem(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is HttpRequestException or SocketException or WebSocketException or TimeoutException)
            {
                return true;
            }
        }
        return false;
    }
}
