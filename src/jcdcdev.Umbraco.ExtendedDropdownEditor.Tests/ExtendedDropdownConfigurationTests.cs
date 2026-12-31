using System.Text.Json;
using jcdcdev.Umbraco.ExtendedDropdownEditor.Core;
using jcdcdev.Umbraco.ExtendedDropdownEditor.PropertyEditors;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Tests;

public class ExtendedDropdownConfigurationTests
{
    [Fact]
    public void FilePath_PrefersFilePathOverrideOverSelectedFile()
    {
        var configuration = new ExtendedDropdownConfiguration
        {
            File = ["/wwwroot/data.json"],
            FilePathOverride = "/CustomDataPath/data.json"
        };

        Assert.Equal("/CustomDataPath/data.json", configuration.FilePath);
    }

    [Fact]
    public void FilePath_FallsBackToSelectedFileWhenOverrideIsWhiteSpace()
    {
        var configuration = new ExtendedDropdownConfiguration
        {
            File = ["/wwwroot/data.json"],
            FilePathOverride = "   "
        };

        Assert.Equal("/wwwroot/data.json", configuration.FilePath);
    }

    [Fact]
    public void FilePath_DecodesStaticFilePickerEncodedPath()
    {
        var configuration = new ExtendedDropdownConfiguration
        {
            File = ["%2Fwwwroot%2Fdata%25dot%25json"]
        };

        Assert.Equal("/wwwroot/data.json", configuration.FilePath);
    }

    [Fact]
    public void DropdownType_ReturnsFileWhenFilePathConfigured()
    {
        var configuration = new ExtendedDropdownConfiguration { FilePathOverride = "CustomDataPath/data.json" };

        Assert.Equal(ExtendedDropdownType.File, configuration.DropdownType);
    }

    [Fact]
    public void DropdownType_ReturnsUrlWhenOnlyUrlConfigured()
    {
        var configuration = new ExtendedDropdownConfiguration { Url = "/api/items" };

        Assert.Equal(ExtendedDropdownType.Url, configuration.DropdownType);
    }

    [Fact]
    public void DropdownType_ReturnsUnknownWhenNoSourceConfigured()
    {
        var configuration = new ExtendedDropdownConfiguration();

        Assert.Equal(ExtendedDropdownType.Unknown, configuration.DropdownType);
    }

    [Fact]
    public void Multiple_DefaultsToFalse()
    {
        var configuration = new ExtendedDropdownConfiguration();

        Assert.False(configuration.Multiple);
    }

    [Fact]
    public void JsonDeserialization_ReadsMultipleAndFile()
    {
        const string json = """{"multiple":true,"file":["/wwwroot/data.json"],"filePathOverride":"","url":""}""";
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        var configuration = JsonSerializer.Deserialize<ExtendedDropdownConfiguration>(json, options);

        Assert.NotNull(configuration);
        Assert.True(configuration.Multiple);
        Assert.Equal("/wwwroot/data.json", Assert.Single(configuration.File));
    }
}
