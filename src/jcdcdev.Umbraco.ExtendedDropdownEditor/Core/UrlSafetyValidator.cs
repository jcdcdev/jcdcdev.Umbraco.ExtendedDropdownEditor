using System.Net;
using System.Net.Sockets;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Core;

internal static class UrlSafetyValidator
{
    public static bool TryValidateExternalUri(Uri uri, out string? error)
    {
        error = null;

        if (!uri.IsAbsoluteUri)
        {
            error = $"URL '{uri}' must be an absolute HTTP(S) URL.";
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            error = $"URL '{uri}' must use HTTP or HTTPS.";
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            error = $"URL '{uri}' must not contain user information.";
            return false;
        }

        var host = uri.DnsSafeHost.TrimEnd('.');
        if (string.IsNullOrWhiteSpace(host))
        {
            error = $"URL '{uri}' must contain a host.";
            return false;
        }

        if (uri.IsLoopback || host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
        {
            error = $"URL '{uri}' points to a loopback address.";
            return false;
        }

        if (IPAddress.TryParse(host, out var address) && IsBlockedAddress(address))
        {
            error = $"URL '{uri}' points to a private or reserved address.";
            return false;
        }

        return true;
    }

    public static bool IsBlockedAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        var bytes = address.GetAddressBytes();

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return bytes[0] == 0 // 0.0.0.0/8
                || bytes[0] == 10 // 10.0.0.0/8
                || bytes[0] == 127 // 127.0.0.0/8
                || (bytes[0] == 100 && bytes[1] >= 64 && bytes[1] <= 127) // 100.64.0.0/10
                || (bytes[0] == 169 && bytes[1] == 254) // 169.254.0.0/16
                || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) // 172.16.0.0/12
                || (bytes[0] == 192 && bytes[1] == 0 && bytes[2] == 0) // 192.0.0.0/24
                || (bytes[0] == 192 && bytes[1] == 0 && bytes[2] == 2) // 192.0.2.0/24
                || (bytes[0] == 192 && bytes[1] == 168) // 192.168.0.0/16
                || (bytes[0] == 198 && (bytes[1] == 18 || bytes[1] == 19)) // 198.18.0.0/15
                || (bytes[0] == 198 && bytes[1] == 51 && bytes[2] == 100) // 198.51.100.0/24
                || (bytes[0] == 203 && bytes[1] == 0 && bytes[2] == 113) // 203.0.113.0/24
                || bytes[0] >= 224; // multicast and reserved
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return address.Equals(IPAddress.IPv6Any)
                || address.Equals(IPAddress.IPv6None)
                || address.IsIPv6LinkLocal
                || address.IsIPv6SiteLocal
                || address.IsIPv6Multicast
                || (bytes[0] & 0xFE) == 0xFC; // fc00::/7 unique local
        }

        return false;
    }
}
