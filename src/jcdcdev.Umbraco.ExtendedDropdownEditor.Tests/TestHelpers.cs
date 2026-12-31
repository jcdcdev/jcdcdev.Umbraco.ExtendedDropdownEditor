using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using jcdcdev.Umbraco.ExtendedDropdownEditor.Core;
using jcdcdev.Umbraco.ExtendedDropdownEditor.PropertyEditors;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Tests;

internal static class TestHelpers
{
    public static IPublishedPropertyType CreatePropertyType(
        ExtendedDropdownConfiguration configuration,
        string editorAlias = Constants.PropertyEditors.Aliases.ExtendedDropdownEditor)
    {
        var dataType = new PublishedDataType(1, editorAlias, "test-ui", new Lazy<object?>(() => configuration));
        var propertyType = new Mock<IPublishedPropertyType>();
        propertyType.SetupGet(type => type.DataType).Returns(dataType);
        propertyType.SetupGet(type => type.EditorAlias).Returns(editorAlias);
        propertyType.SetupGet(type => type.EditorUiAlias).Returns("test-ui");
        return propertyType.Object;
    }

    public static ExtendedDropdownEditorService CreateService(
        HttpClient client,
        IPhysicalFileSystem? fileSystem = null,
        string? applicationUrl = null,
        string[]? addresses = null)
    {
        var features = new FeatureCollection();
        if (addresses is not null)
        {
            features.Set<IServerAddressesFeature>(new TestServerAddressesFeature(addresses));
        }

        var server = new Mock<IServer>();
        server.SetupGet(s => s.Features).Returns(features);
        var options = Options.Create(new WebRoutingSettings { UmbracoApplicationUrl = applicationUrl ?? string.Empty });
        var logger = new RecordingLogger<ExtendedDropdownEditorService>();
        var resolvedFileSystem = fileSystem ?? Mock.Of<IPhysicalFileSystem>();

        return new ExtendedDropdownEditorService(server.Object, options, client, logger, resolvedFileSystem);
    }

    private sealed class TestServerAddressesFeature(IEnumerable<string> addresses) : IServerAddressesFeature
    {
        public ICollection<string> Addresses { get; set; } = addresses.ToList();
        public bool PreferHostingUrls { get; set; }
    }
}

internal sealed class RecordingLogger<T> : ILogger<T>
{
    public List<(LogLevel Level, string Message)> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        Entries.Add((logLevel, formatter(state, exception)));
    }
}

internal sealed class RecordingHttpMessageHandler(
    Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
{
    public List<Uri?> RequestUris { get; } = [];

    public static RecordingHttpMessageHandler Json(string json) =>
        new((_, cancellationToken) =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        });

    public HttpClient CreateClient() => new(this, disposeHandler: false) { Timeout = Timeout.InfiniteTimeSpan };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestUris.Add(request.RequestUri);
        return responder(request, cancellationToken);
    }
}
