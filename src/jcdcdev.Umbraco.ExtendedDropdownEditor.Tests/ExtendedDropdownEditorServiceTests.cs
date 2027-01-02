using System.Text;
using System.Text.Json;
using jcdcdev.Umbraco.ExtendedDropdownEditor.Core;
using jcdcdev.Umbraco.ExtendedDropdownEditor.PropertyEditors;
using Moq;
using Umbraco.Cms.Core.IO;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Tests;

public class ExtendedDropdownEditorServiceTests
{
    [Theory]
    [InlineData("/api/cats", true)]
    [InlineData("/api/cats?type=fluffy", true)]
    [InlineData("//evil.example/api/cats", false)]
    [InlineData("/\\evil.example/api/cats", false)]
    [InlineData("https://example.com/api/cats", false)]
    [InlineData("api/cats", false)]
    public void IsSiteRelativeUrl_ClassifiesUrls(string url, bool expected)
    {
        Assert.Equal(expected, ExtendedDropdownEditorService.IsSiteRelativeUrl(url));
    }

    [Fact]
    public void BuildAbsoluteUri_PreservesQueryString()
    {
        var uri = ExtendedDropdownEditorService.BuildAbsoluteUri(
            "http://localhost:5000",
            "/api/cats?type=fluffy&page=2");

        Assert.Equal("http://localhost:5000/api/cats?type=fluffy&page=2", uri.AbsoluteUri);
    }

    [Fact]
    public void BuildAbsoluteUri_ThrowsForInvalidBaseUrl()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ExtendedDropdownEditorService.BuildAbsoluteUri("not-a-url", "/api/cats"));
    }

    [Fact]
    public async Task GetItemsFromUrl_RelativeUrl_ReturnsItems()
    {
        var handler = RecordingHttpMessageHandler.Json("""["British Short Hair","Bengal"]""");
        var factory = new FakeHttpClientFactory(
            (ExtendedDropdownEditorService.InternalHttpClientName, handler));
        var service = TestHelpers.CreateService(factory, addresses: ["http://localhost:5000"]);

        var result = await service.GetItemsFromUrl("/api/cats");

        Assert.Equal(["British Short Hair", "Bengal"], result);
        Assert.Equal(["http://localhost:5000/api/cats"], handler.RequestUris.Select(uri => uri?.AbsoluteUri));
        Assert.Equal([ExtendedDropdownEditorService.InternalHttpClientName], factory.RequestedClientNames);
    }

    [Fact]
    public async Task GetItemsFromUrl_RelativeUrl_PrefersHttpsAddress()
    {
        var handler = RecordingHttpMessageHandler.Json("[]");
        var factory = new FakeHttpClientFactory(
            (ExtendedDropdownEditorService.InternalHttpClientName, handler));
        var service = TestHelpers.CreateService(factory, addresses: ["http://localhost:5000", "https://localhost:5001"]);

        await service.GetItemsFromUrl("/api/cats");

        Assert.Equal("https://localhost:5001/api/cats", handler.RequestUris.Single()?.AbsoluteUri);
    }

    [Fact]
    public async Task GetItemsFromUrl_RelativeUrl_FallsBackToHttpAddress()
    {
        var handler = RecordingHttpMessageHandler.Json("[]");
        var factory = new FakeHttpClientFactory(
            (ExtendedDropdownEditorService.InternalHttpClientName, handler));
        var service = TestHelpers.CreateService(factory, addresses: ["http://localhost:5000"]);

        await service.GetItemsFromUrl("/api/cats?page=2");

        Assert.Equal("http://localhost:5000/api/cats?page=2", handler.RequestUris.Single()?.AbsoluteUri);
    }

    [Fact]
    public async Task GetItemsFromUrl_RelativeUrl_UsesConfiguredApplicationUrl()
    {
        var handler = RecordingHttpMessageHandler.Json("[]");
        var factory = new FakeHttpClientFactory(
            (ExtendedDropdownEditorService.InternalHttpClientName, handler));
        var service = TestHelpers.CreateService(
            factory,
            applicationUrl: "https://site.example/",
            addresses: ["http://localhost:5000"]);

        await service.GetItemsFromUrl("/api/cats");

        Assert.Equal("https://site.example/api/cats", handler.RequestUris.Single()?.AbsoluteUri);
    }

    [Fact]
    public async Task GetItemsFromUrl_RelativeUrlWithoutBaseUrl_Throws()
    {
        var factory = new FakeHttpClientFactory();
        var service = TestHelpers.CreateService(factory);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetItemsFromUrl("/api/cats"));
        Assert.Empty(factory.RequestedClientNames);
    }

    [Fact]
    public async Task GetItemsFromUrl_ExternalUrl_UsesExternalClient()
    {
        var handler = RecordingHttpMessageHandler.Json("""["Cat","Dog"]""");
        var factory = new FakeHttpClientFactory(
            (ExtendedDropdownEditorService.ExternalHttpClientName, handler));
        var service = TestHelpers.CreateService(factory);

        var result = await service.GetItemsFromUrl("https://example.com/api/items");

        Assert.Equal(["Cat", "Dog"], result);
        Assert.Equal("https://example.com/api/items", handler.RequestUris.Single()?.AbsoluteUri);
        Assert.Equal([ExtendedDropdownEditorService.ExternalHttpClientName], factory.RequestedClientNames);
    }

    [Theory]
    [InlineData("http://localhost/items")]
    [InlineData("http://127.0.0.1/items")]
    [InlineData("http://10.0.0.1/items")]
    [InlineData("http://169.254.169.254/latest/meta-data")]
    [InlineData("ftp://example.com/items")]
    [InlineData("file:///etc/passwd")]
    [InlineData("https://user:password@example.com/items")]
    public async Task GetItemsFromUrl_BlockedExternalUrl_ThrowsWithoutClientCall(string url)
    {
        var factory = new FakeHttpClientFactory();
        var service = TestHelpers.CreateService(factory);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetItemsFromUrl(url));
        Assert.Empty(factory.RequestedClientNames);
    }

    [Fact]
    public async Task GetItemsFromUrl_ProtocolRelativeUrl_Throws()
    {
        var factory = new FakeHttpClientFactory();
        var service = TestHelpers.CreateService(factory);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetItemsFromUrl("//evil.example/items"));
        Assert.Empty(factory.RequestedClientNames);
    }

    [Fact]
    public async Task GetItemsFromUrl_WhiteSpace_ReturnsEmptyWithoutClientCall()
    {
        var factory = new FakeHttpClientFactory();
        var service = TestHelpers.CreateService(factory);

        var result = await service.GetItemsFromUrl("   ");

        Assert.Empty(result);
        Assert.Empty(factory.RequestedClientNames);
    }

    [Fact]
    public async Task GetItemsFromUrl_CancelledToken_ThrowsOperationCanceled()
    {
        var handler = RecordingHttpMessageHandler.Json("[]");
        var factory = new FakeHttpClientFactory(
            (ExtendedDropdownEditorService.ExternalHttpClientName, handler));
        var service = TestHelpers.CreateService(factory);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.GetItemsFromUrl("https://example.com/items", cts.Token));
    }

    [Fact]
    public async Task GetItemsFromUrl_Timeout_ThrowsTimeoutException()
    {
        var handler = RecordingHttpMessageHandler.Hang();
        var factory = new FakeHttpClientFactory(
            (ExtendedDropdownEditorService.ExternalHttpClientName, handler));
        var service = TestHelpers.CreateService(
            factory,
            requestTimeout: TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAsync<TimeoutException>(() =>
            service.GetItemsFromUrl("https://example.com/items"));
    }

    [Fact]
    public async Task GetItemsFromFile_ReturnsDeserializedItems()
    {
        var fileSystem = new Mock<IPhysicalFileSystem>();
        fileSystem.Setup(fs => fs.GetFullPath("/wwwroot/data.json")).Returns("/srv/wwwroot/data.json");
        fileSystem.Setup(fs => fs.FileExists("/wwwroot/data.json")).Returns(true);
        fileSystem.Setup(fs => fs.OpenFile("/wwwroot/data.json"))
            .Returns(() => new MemoryStream(Encoding.UTF8.GetBytes("""["Earth","Mars"]""")));
        var service = TestHelpers.CreateService(new FakeHttpClientFactory(), fileSystem.Object);

        var result = await service.GetItemsFromFile("/wwwroot/data.json");

        Assert.Equal(["Earth", "Mars"], result);
        fileSystem.Verify(fs => fs.GetFullPath("/wwwroot/data.json"), Times.Once);
        fileSystem.Verify(fs => fs.OpenFile("/wwwroot/data.json"), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetItemsFromFile_EmptyPath_ReturnsEmpty(string? path)
    {
        var fileSystem = new Mock<IPhysicalFileSystem>();
        var service = TestHelpers.CreateService(new FakeHttpClientFactory(), fileSystem.Object);

        var result = await service.GetItemsFromFile(path);

        Assert.Empty(result);
        fileSystem.Verify(fs => fs.GetFullPath(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GetItemsFromFile_MissingFile_ReturnsEmpty()
    {
        var fileSystem = new Mock<IPhysicalFileSystem>();
        fileSystem.Setup(fs => fs.GetFullPath("/wwwroot/missing.json")).Returns("/srv/wwwroot/missing.json");
        fileSystem.Setup(fs => fs.FileExists("/wwwroot/missing.json")).Returns(false);
        var service = TestHelpers.CreateService(new FakeHttpClientFactory(), fileSystem.Object);

        var result = await service.GetItemsFromFile("/wwwroot/missing.json");

        Assert.Empty(result);
        fileSystem.Verify(fs => fs.OpenFile(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GetItemsFromFile_PathOutsideRoot_Throws()
    {
        var fileSystem = new Mock<IPhysicalFileSystem>();
        fileSystem.Setup(fs => fs.GetFullPath("../secrets.json"))
            .Throws(new UnauthorizedAccessException("outside root"));
        var service = TestHelpers.CreateService(new FakeHttpClientFactory(), fileSystem.Object);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.GetItemsFromFile("../secrets.json"));

        Assert.Contains("outside the application root", exception.Message);
        fileSystem.Verify(fs => fs.FileExists(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GetItemsFromFile_InvalidJson_ThrowsJsonException()
    {
        var fileSystem = new Mock<IPhysicalFileSystem>();
        fileSystem.Setup(fs => fs.GetFullPath("/wwwroot/bad.json")).Returns("/srv/wwwroot/bad.json");
        fileSystem.Setup(fs => fs.FileExists("/wwwroot/bad.json")).Returns(true);
        fileSystem.Setup(fs => fs.OpenFile("/wwwroot/bad.json"))
            .Returns(() => new MemoryStream(Encoding.UTF8.GetBytes("not json")));
        var service = TestHelpers.CreateService(new FakeHttpClientFactory(), fileSystem.Object);

        await Assert.ThrowsAsync<JsonException>(() => service.GetItemsFromFile("/wwwroot/bad.json"));
    }

    [Fact]
    public async Task GetItems_UrlConfiguration_ReturnsUrlItems()
    {
        var handler = RecordingHttpMessageHandler.Json("""["Cat"]""");
        var factory = new FakeHttpClientFactory(
            (ExtendedDropdownEditorService.InternalHttpClientName, handler));
        var service = TestHelpers.CreateService(factory, addresses: ["https://localhost:5001"]);
        var configuration = new ExtendedDropdownConfiguration { Url = "/api/cats" };

        var result = await service.GetItems(configuration);

        Assert.Equal(["Cat"], result);
    }

    [Fact]
    public async Task GetItems_NoSourceConfiguration_ReturnsEmpty()
    {
        var factory = new FakeHttpClientFactory();
        var service = TestHelpers.CreateService(factory);

        var result = await service.GetItems(new ExtendedDropdownConfiguration());

        Assert.Empty(result);
        Assert.Empty(factory.RequestedClientNames);
    }
}
