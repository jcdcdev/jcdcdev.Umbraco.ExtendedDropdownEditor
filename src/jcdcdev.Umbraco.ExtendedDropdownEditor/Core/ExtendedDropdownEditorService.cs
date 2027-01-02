using System.Net.Http.Json;
using System.Text.Json;
using jcdcdev.Umbraco.ExtendedDropdownEditor.PropertyEditors;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.IO;
using Umbraco.Extensions;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Core;

public class ExtendedDropdownEditorService : IExtendedDropdownEditorService
{
    internal const string InternalHttpClientName = "jcdcdev.Umbraco.ExtendedDropdownEditor.Internal";
    internal const string ExternalHttpClientName = "jcdcdev.Umbraco.ExtendedDropdownEditor.External";
    internal static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IPhysicalFileSystem _fileSystem;
    private readonly ILogger<ExtendedDropdownEditorService> _logger;
    private readonly IOptions<WebRoutingSettings> _options;
    private readonly TimeSpan _requestTimeout;
    private readonly IServer _server;

    public ExtendedDropdownEditorService(
        IServer server,
        IOptions<WebRoutingSettings> options,
        IHttpClientFactory httpClientFactory,
        ILogger<ExtendedDropdownEditorService> logger,
        IPhysicalFileSystem fileSystem)
        : this(server, options, httpClientFactory, logger, fileSystem, RequestTimeout)
    {
    }

    internal ExtendedDropdownEditorService(
        IServer server,
        IOptions<WebRoutingSettings> options,
        IHttpClientFactory httpClientFactory,
        ILogger<ExtendedDropdownEditorService> logger,
        IPhysicalFileSystem fileSystem,
        TimeSpan requestTimeout)
    {
        _server = server;
        _options = options;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _fileSystem = fileSystem;
        _requestTimeout = requestTimeout;
    }

    public async Task<List<string>> GetItemsFromUrl(string url, CancellationToken cancellationToken = default)
    {
        if (url.IsNullOrWhiteSpace())
        {
            return [];
        }

        var isSiteRelative = IsSiteRelativeUrl(url);
        Uri requestUri;

        if (isSiteRelative)
        {
            var baseUrl = GetBaseUrl();
            if (baseUrl.IsNullOrWhiteSpace())
            {
                throw new InvalidOperationException("Could not determine base URL for relative dropdown URL.");
            }

            requestUri = BuildAbsoluteUri(baseUrl!, url);
        }
        else
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var absoluteUri))
            {
                throw new ArgumentException("URL must be an absolute HTTP(S) URL or a site-relative path starting with '/'.", nameof(url));
            }

            if (!UrlSafetyValidator.TryValidateExternalUri(absoluteUri, out var error))
            {
                throw new InvalidOperationException(error);
            }

            requestUri = absoluteUri;
        }

        if (requestUri.Scheme != Uri.UriSchemeHttp && requestUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException($"URL '{url}' must use HTTP or HTTPS.");
        }

        var client = _httpClientFactory.CreateClient(isSiteRelative ? InternalHttpClientName : ExternalHttpClientName);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_requestTimeout);

        try
        {
            return await client.GetFromJsonAsync<List<string>>(requestUri, timeoutCts.Token) ?? [];
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(exception, "Timed out loading dropdown items from {Url}", requestUri);
            throw new TimeoutException($"Timed out loading dropdown items from '{requestUri}'.", exception);
        }
    }

    public async Task<List<string>> GetItemsFromFile(string? filePath, CancellationToken cancellationToken = default)
    {
        if (filePath.IsNullOrWhiteSpace())
        {
            _logger.LogDebug("No file path specified");
            return [];
        }

        try
        {
            _ = _fileSystem.GetFullPath(filePath);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new InvalidOperationException($"File path '{filePath}' is outside the application root.", exception);
        }

        if (!_fileSystem.FileExists(filePath))
        {
            _logger.LogDebug("File {FilePath} does not exist", filePath);
            return [];
        }

        await using var stream = _fileSystem.OpenFile(filePath);
        return await JsonSerializer.DeserializeAsync<List<string>>(stream, cancellationToken: cancellationToken) ?? [];
    }

    public async Task<List<string>> GetItems(ExtendedDropdownConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var items = configuration.DropdownType switch
        {
            ExtendedDropdownType.File => await GetItemsFromFile(configuration.FilePath, cancellationToken),
            ExtendedDropdownType.Url => await GetItemsFromUrl(configuration.Url, cancellationToken),
            _ => []
        };

        return items;
    }

    internal static bool IsSiteRelativeUrl(string url) =>
        url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal) && !url.StartsWith("/\\", StringComparison.Ordinal);

    internal static Uri BuildAbsoluteUri(string baseUrl, string relativeUrl)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
        {
            throw new InvalidOperationException($"Configured base URL '{baseUrl}' is not a valid absolute URL.");
        }

        if (!Uri.TryCreate(baseUri, relativeUrl, out var combined))
        {
            throw new InvalidOperationException($"Relative URL '{relativeUrl}' could not be combined with base URL '{baseUrl}'.");
        }

        return combined;
    }

    private string? GetBaseUrl()
    {
        if (!_options.Value.UmbracoApplicationUrl.IsNullOrWhiteSpace())
        {
            return _options.Value.UmbracoApplicationUrl;
        }

        var addresses = _server.Features.Get<IServerAddressesFeature>()?.Addresses;
        if (addresses is null)
        {
            return null;
        }

        return addresses.FirstOrDefault(address => address.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            ?? addresses.FirstOrDefault();
    }
}
