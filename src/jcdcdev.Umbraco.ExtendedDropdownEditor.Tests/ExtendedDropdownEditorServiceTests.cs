using System.Text;
using System.Text.Json;
using jcdcdev.Umbraco.ExtendedDropdownEditor.Core;
using jcdcdev.Umbraco.ExtendedDropdownEditor.PropertyEditors;
using Moq;
using Umbraco.Cms.Core.IO;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Tests;

public class ExtendedDropdownEditorServiceTests
{
    [Fact]
    public async Task GetItemsFromUrl_RelativeUrl_UsesConfiguredApplicationUrl()
    {
        var handler = RecordingHttpMessageHandler.Json("""["British Short Hair","Bengal"]""");
        var service = TestHelpers.CreateService(
            handler.CreateClient(),
            applicationUrl: "https://site.example/",
            addresses: ["http://localhost:5000"]);

        var result = await service.GetItemsFromUrl("/api/cats");

        Assert.Equal(["British Short Hair", "Bengal"], result);
        Assert.Equal("https://site.example/api/cats", handler.RequestUris.Single()?.AbsoluteUri);
    }

    [Fact]
    public async Task GetItemsFromUrl_RelativeUrl_PrefersHttpsServerAddress()
    {
        var handler = RecordingHttpMessageHandler.Json("[]");
        var service = TestHelpers.CreateService(
            handler.CreateClient(),
            addresses: ["http://localhost:5000", "https://localhost:5001"]);

        await service.GetItemsFromUrl("/api/cats");

        Assert.Equal("https://localhost:5001/api/cats", handler.RequestUris.Single()?.AbsoluteUri);
    }

    [Fact]
    public async Task GetItemsFromUrl_RelativeUrlWithoutHttpsAddress_Throws()
    {
        var handler = RecordingHttpMessageHandler.Json("[]");
        var service = TestHelpers.CreateService(
            handler.CreateClient(),
            addresses: ["http://localhost:5000"]);

        var exception = await Assert.ThrowsAsync<Exception>(() => service.GetItemsFromUrl("/api/cats"));

        Assert.Contains("Could not determine base URL", exception.Message);
        Assert.Empty(handler.RequestUris);
    }

    [Fact]
    public async Task GetItemsFromUrl_ExternalUrl_ReturnsItems()
    {
        var handler = RecordingHttpMessageHandler.Json("""["Cat","Dog"]""");
        var service = TestHelpers.CreateService(handler.CreateClient());

        var result = await service.GetItemsFromUrl("https://example.com/api/items");

        Assert.Equal(["Cat", "Dog"], result);
        Assert.Equal("https://example.com/api/items", handler.RequestUris.Single()?.AbsoluteUri);
    }

    [Fact]
    public async Task GetItemsFromUrl_InvalidJson_LogsAndRethrows()
    {
        var handler = RecordingHttpMessageHandler.Json("not json");
        var service = TestHelpers.CreateService(handler.CreateClient());

        await Assert.ThrowsAsync<JsonException>(() =>
            service.GetItemsFromUrl("https://example.com/api/items"));
    }

    [Fact]
    public async Task GetItemsFromFile_ReturnsDeserializedItems()
    {
        var fileSystem = new Mock<IPhysicalFileSystem>();
        fileSystem.Setup(fs => fs.FileExists("/wwwroot/data.json")).Returns(true);
        fileSystem.Setup(fs => fs.OpenFile("/wwwroot/data.json"))
            .Returns(() => new MemoryStream(Encoding.UTF8.GetBytes("""["Earth","Mars"]""")));
        var service = TestHelpers.CreateService(
            RecordingHttpMessageHandler.Json("[]").CreateClient(),
            fileSystem.Object);

        var result = await service.GetItemsFromFile("/wwwroot/data.json");

        Assert.Equal(["Earth", "Mars"], result);
        fileSystem.Verify(fs => fs.OpenFile("/wwwroot/data.json"), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetItemsFromFile_EmptyPath_ReturnsEmpty(string? path)
    {
        var fileSystem = new Mock<IPhysicalFileSystem>();
        var service = TestHelpers.CreateService(
            RecordingHttpMessageHandler.Json("[]").CreateClient(),
            fileSystem.Object);

        var result = await service.GetItemsFromFile(path);

        Assert.Empty(result);
        fileSystem.Verify(fs => fs.FileExists(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GetItemsFromFile_MissingFile_ReturnsEmpty()
    {
        var fileSystem = new Mock<IPhysicalFileSystem>();
        fileSystem.Setup(fs => fs.FileExists("/wwwroot/missing.json")).Returns(false);
        var service = TestHelpers.CreateService(
            RecordingHttpMessageHandler.Json("[]").CreateClient(),
            fileSystem.Object);

        var result = await service.GetItemsFromFile("/wwwroot/missing.json");

        Assert.Empty(result);
        fileSystem.Verify(fs => fs.OpenFile(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GetItemsFromFile_InvalidJson_ThrowsJsonException()
    {
        var fileSystem = new Mock<IPhysicalFileSystem>();
        fileSystem.Setup(fs => fs.FileExists("/wwwroot/bad.json")).Returns(true);
        fileSystem.Setup(fs => fs.OpenFile("/wwwroot/bad.json"))
            .Returns(() => new MemoryStream(Encoding.UTF8.GetBytes("not json")));
        var service = TestHelpers.CreateService(
            RecordingHttpMessageHandler.Json("[]").CreateClient(),
            fileSystem.Object);

        await Assert.ThrowsAsync<JsonException>(() => service.GetItemsFromFile("/wwwroot/bad.json"));
    }

    [Fact]
    public async Task GetItems_UrlConfiguration_ReturnsUrlItems()
    {
        var handler = RecordingHttpMessageHandler.Json("""["Cat"]""");
        var service = TestHelpers.CreateService(
            handler.CreateClient(),
            addresses: ["https://localhost:5001"]);
        var configuration = new ExtendedDropdownConfiguration { Url = "/api/cats" };

        var result = await service.GetItems(configuration);

        Assert.Equal(["Cat"], result);
        Assert.Equal("https://localhost:5001/api/cats", handler.RequestUris.Single()?.AbsoluteUri);
    }

    [Fact]
    public async Task GetItems_NoSourceConfiguration_ReturnsEmpty()
    {
        var handler = RecordingHttpMessageHandler.Json("[]");
        var service = TestHelpers.CreateService(handler.CreateClient());

        var result = await service.GetItems(new ExtendedDropdownConfiguration());

        Assert.Empty(result);
        Assert.Empty(handler.RequestUris);
    }
}
