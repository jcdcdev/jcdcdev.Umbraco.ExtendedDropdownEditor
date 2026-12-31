using jcdcdev.Umbraco.ExtendedDropdownEditor.PropertyEditors;
using Moq;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Tests;

public class ExtendedDropdownEditorValueConverterTests
{
    private static ExtendedDropdownEditorValueConverter CreateConverter(IJsonSerializer? serializer = null) =>
        new(serializer ?? Mock.Of<IJsonSerializer>());

    [Fact]
    public void IsConverter_ReturnsTrueForExtendedDropdownEditor()
    {
        var propertyType = TestHelpers.CreatePropertyType(new ExtendedDropdownConfiguration());

        Assert.True(CreateConverter().IsConverter(propertyType));
    }

    [Fact]
    public void IsConverter_ReturnsFalseForOtherEditor()
    {
        var propertyType = TestHelpers.CreatePropertyType(new ExtendedDropdownConfiguration(), "Umbraco.TextBox");

        Assert.False(CreateConverter().IsConverter(propertyType));
    }

    [Fact]
    public void GetPropertyValueType_ReturnsStringWhenMultipleIsFalse()
    {
        var propertyType = TestHelpers.CreatePropertyType(new ExtendedDropdownConfiguration { Multiple = false });

        Assert.Equal(typeof(string), CreateConverter().GetPropertyValueType(propertyType));
    }

    [Fact]
    public void GetPropertyValueType_ReturnsEnumerableStringWhenMultipleIsTrue()
    {
        var propertyType = TestHelpers.CreatePropertyType(new ExtendedDropdownConfiguration { Multiple = true });

        Assert.Equal(typeof(IEnumerable<string>), CreateConverter().GetPropertyValueType(propertyType));
    }

    [Fact]
    public void ConvertIntermediateToObject_ReturnsFirstValueWhenSingle()
    {
        var propertyType = TestHelpers.CreatePropertyType(new ExtendedDropdownConfiguration { Multiple = false });

        var result = CreateConverter().ConvertIntermediateToObject(
            null!,
            propertyType,
            PropertyCacheLevel.Element,
            new[] { "Apple", "Banana" },
            false);

        Assert.Equal("Apple", result);
    }

    [Fact]
    public void ConvertIntermediateToObject_ReturnsEmptyStringWhenSingleAndEmpty()
    {
        var propertyType = TestHelpers.CreatePropertyType(new ExtendedDropdownConfiguration { Multiple = false });

        var result = CreateConverter().ConvertIntermediateToObject(
            null!,
            propertyType,
            PropertyCacheLevel.Element,
            Array.Empty<string>(),
            false);

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void ConvertIntermediateToObject_ReturnsAllValuesWhenMultiple()
    {
        var propertyType = TestHelpers.CreatePropertyType(new ExtendedDropdownConfiguration { Multiple = true });
        var values = new[] { "Apple", "Banana" };

        var result = CreateConverter().ConvertIntermediateToObject(
            null!,
            propertyType,
            PropertyCacheLevel.Element,
            values,
            false);

        Assert.Same(values, result);
    }

    [Fact]
    public void ConvertIntermediateToObject_ReturnsNullWhenIntermediateIsNull()
    {
        var propertyType = TestHelpers.CreatePropertyType(new ExtendedDropdownConfiguration { Multiple = false });

        var result = CreateConverter().ConvertIntermediateToObject(
            null!,
            propertyType,
            PropertyCacheLevel.Element,
            null,
            false);

        Assert.Null(result);
    }

    [Fact]
    public void ConvertSourceToIntermediate_DeserializesJsonArray()
    {
        var serializer = new Mock<IJsonSerializer>();
        serializer
            .Setup(s => s.Deserialize<string[]>("[\"Apple\",\"Banana\"]"))
            .Returns(["Apple", "Banana"]);
        var propertyType = TestHelpers.CreatePropertyType(new ExtendedDropdownConfiguration { Multiple = true });

        var result = CreateConverter(serializer.Object).ConvertSourceToIntermediate(
            null!,
            propertyType,
            "[\"Apple\",\"Banana\"]",
            false);

        Assert.Equal(["Apple", "Banana"], Assert.IsType<string[]>(result));
    }

    [Fact]
    public void ConvertSourceToIntermediate_ReturnsEmptyArrayWhenSourceIsNull()
    {
        var propertyType = TestHelpers.CreatePropertyType(new ExtendedDropdownConfiguration());

        var result = CreateConverter().ConvertSourceToIntermediate(null!, propertyType, null, false);

        Assert.Empty(Assert.IsType<string[]>(result));
    }
}
