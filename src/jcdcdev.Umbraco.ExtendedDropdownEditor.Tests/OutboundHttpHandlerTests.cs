using System.Net;
using jcdcdev.Umbraco.ExtendedDropdownEditor.Core;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Tests;

public class OutboundHttpHandlerTests
{
    [Fact]
    public void SelectAllowedAddress_ReturnsFirstPublicAddress()
    {
        var addresses = new[]
        {
            IPAddress.Parse("10.0.0.1"),
            IPAddress.Parse("127.0.0.1"),
            IPAddress.Parse("8.8.8.8"),
            IPAddress.Parse("1.1.1.1")
        };

        Assert.Equal(IPAddress.Parse("8.8.8.8"), OutboundHttpHandler.SelectAllowedAddress(addresses));
    }

    [Fact]
    public void SelectAllowedAddress_ReturnsNullWhenAllAddressesAreBlocked()
    {
        var addresses = new[]
        {
            IPAddress.Parse("127.0.0.1"),
            IPAddress.Parse("192.168.1.1"),
            IPAddress.Parse("::1")
        };

        Assert.Null(OutboundHttpHandler.SelectAllowedAddress(addresses));
    }

    [Fact]
    public void Create_DisablesProxyAndConfiguresConnectCallback()
    {
        using var handler = OutboundHttpHandler.Create();

        Assert.False(handler.UseProxy);
        Assert.NotNull(handler.ConnectCallback);
    }
}
