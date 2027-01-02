using System.Net;
using System.Net.Sockets;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Core;

internal static class OutboundHttpHandler
{
    public static SocketsHttpHandler Create() =>
        new()
        {
            ConnectCallback = ConnectAsync,
            UseProxy = false
        };

    internal static async ValueTask<Stream> ConnectAsync(
        SocketsHttpConnectionContext context,
        CancellationToken cancellationToken)
    {
        var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, cancellationToken);
        var allowedAddresses = addresses.Where(address => !UrlSafetyValidator.IsBlockedAddress(address)).ToArray();

        if (allowedAddresses.Length == 0)
        {
            throw new HttpRequestException(
                $"Blocked outbound connection to '{context.DnsEndPoint.Host}': the host resolved to a private or reserved address.");
        }

        Exception? lastException = null;

        foreach (var address in allowedAddresses)
        {
            var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };

            try
            {
                await socket.ConnectAsync(new IPEndPoint(address, context.DnsEndPoint.Port), cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                socket.Dispose();
                lastException = exception;
            }
        }

        throw new HttpRequestException(
            $"Could not connect to '{context.DnsEndPoint.Host}' on an allowed public address.",
            lastException);
    }

    internal static IPAddress? SelectAllowedAddress(IEnumerable<IPAddress> addresses) =>
        addresses.FirstOrDefault(address => !UrlSafetyValidator.IsBlockedAddress(address));
}
