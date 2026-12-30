using System.Net;
using jcdcdev.Umbraco.ExtendedDropdownEditor.Core;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Tests;

public class UrlSafetyValidatorTests
{
    [Theory]
    [InlineData("https://example.com/api/items?page=2", true)]
    [InlineData("http://example.com/data", true)]
    [InlineData("https://8.8.8.8/data", true)]
    [InlineData("http://[2606:4700:4700::1111]/data", true)]
    [InlineData("ftp://example.com/data", false)]
    [InlineData("file:///etc/passwd", false)]
    [InlineData("mailto:test@example.com", false)]
    [InlineData("https://user:password@example.com/data", false)]
    [InlineData("http://localhost/data", false)]
    [InlineData("http://sub.localhost/data", false)]
    [InlineData("http://127.0.0.1/data", false)]
    [InlineData("http://10.0.0.1/data", false)]
    [InlineData("http://169.254.169.254/latest/meta-data", false)]
    [InlineData("http://192.168.1.1/data", false)]
    [InlineData("http://[::1]/data", false)]
    [InlineData("http://[fd12:3456::1]/data", false)]
    public void TryValidateExternalUri_ValidatesSchemeHostAndAddress(string url, bool expected)
    {
        var uri = new Uri(url, UriKind.Absolute);

        var result = UrlSafetyValidator.TryValidateExternalUri(uri, out var error);

        Assert.Equal(expected, result);
        Assert.Equal(expected, error is null);
    }

    [Fact]
    public void TryValidateExternalUri_RejectsRelativeUri()
    {
        var uri = new Uri("/api/items", UriKind.Relative);

        var result = UrlSafetyValidator.TryValidateExternalUri(uri, out var error);

        Assert.False(result);
        Assert.NotNull(error);
    }

    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("10.0.0.1", true)]
    [InlineData("172.16.0.1", true)]
    [InlineData("172.31.255.255", true)]
    [InlineData("192.168.0.1", true)]
    [InlineData("169.254.169.254", true)]
    [InlineData("100.64.0.1", true)]
    [InlineData("0.0.0.0", true)]
    [InlineData("224.0.0.1", true)]
    [InlineData("255.255.255.255", true)]
    [InlineData("::1", true)]
    [InlineData("::", true)]
    [InlineData("fc00::1", true)]
    [InlineData("fd12:3456::1", true)]
    [InlineData("fe80::1", true)]
    [InlineData("ff02::1", true)]
    [InlineData("8.8.8.8", false)]
    [InlineData("1.1.1.1", false)]
    [InlineData("172.32.0.1", false)]
    [InlineData("192.169.0.1", false)]
    [InlineData("2606:4700:4700::1111", false)]
    public void IsBlockedAddress_ClassifiesPrivateAndPublicAddresses(string addressText, bool expectedBlocked)
    {
        var address = IPAddress.Parse(addressText);

        var result = UrlSafetyValidator.IsBlockedAddress(address);

        Assert.Equal(expectedBlocked, result);
    }
}
