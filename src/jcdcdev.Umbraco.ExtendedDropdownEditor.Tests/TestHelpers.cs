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
        IHttpClientFactory httpClientFactory,
        IPhysicalFileSystem? fileSystem = null,
        string? applicationUrl = null,
        string[]? addresses = null,
        TimeSpan? requestTimeout = null)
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

        return requestTimeout is null
            ? new ExtendedDropdownEditorService(server.Object, options, httpClientFactory, logger, resolvedFileSystem)
            : new ExtendedDropdownEditorService(server.Object, options, httpClientFactory, logger, resolvedFileSystem, requestTimeout.Value);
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

internal sealed class FakeHttpClientFactory : IHttpClientFactory
{
    private readonly Dictionary<string, HttpClient> _clients;

    public FakeHttpClientFactory(params (string Name, HttpMessageHandler Handler)[] clients)
    {
        _clients = clients.ToDictionary(
            client => client.Name,
            client => new HttpClient(client.Handler, disposeHandler: false) { Timeout = Timeout.InfiniteTimeSpan });
    }

    public List<string> RequestedClientNames { get; } = [];

    public HttpClient CreateClient(string name)
    {
        RequestedClientNames.Add(name);
        return _clients.TryGetValue(name, out var client)
            ? client
            : throw new InvalidOperationException($"Unexpected HTTP client name '{name}'.");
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

    public static RecordingHttpMessageHandler Hang() =>
        new(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestUris.Add(request.RequestUri);
        return responder(request, cancellationToken);
    }
}
