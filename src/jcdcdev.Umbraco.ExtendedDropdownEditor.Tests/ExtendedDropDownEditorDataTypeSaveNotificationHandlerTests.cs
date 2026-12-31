using jcdcdev.Umbraco.ExtendedDropdownEditor.Core;
using jcdcdev.Umbraco.ExtendedDropdownEditor.PropertyEditors;
using Moq;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Tests;

public class ExtendedDropDownEditorDataTypeSaveNotificationHandlerTests
{
    [Fact]
    public async Task HandleAsync_NonExtendedDropdownDataType_DoesNotCallService()
    {
        var dataType = CreateDataType(
            new ExtendedDropdownConfiguration(),
            editorAlias: "Umbraco.TextBox",
            configurationData: new Dictionary<string, object>());
        var service = new Mock<IExtendedDropdownEditorService>();
        var handler = new ExtendedDropDownEditorDataTypeSaveNotificationHandler(service.Object);
        var notification = new DataTypeSavingNotification([dataType.Object], new EventMessages());

        await handler.HandleAsync(notification, CancellationToken.None);

        service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_NullConfiguration_SkipsServiceCall()
    {
        var dataType = CreateDataType(null, configurationData: new Dictionary<string, object>());
        var service = new Mock<IExtendedDropdownEditorService>();
        var handler = new ExtendedDropDownEditorDataTypeSaveNotificationHandler(service.Object);
        var notification = new DataTypeSavingNotification([dataType.Object], new EventMessages());

        await handler.HandleAsync(notification, CancellationToken.None);

        service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_ExtendedDropdownDataType_ReplacesItems()
    {
        var configuration = new ExtendedDropdownConfiguration { Url = "/api/cats" };
        var configurationData = new Dictionary<string, object> { ["items"] = new List<string> { "Old" } };
        var dataType = CreateDataType(configuration, configurationData: configurationData);
        var service = new Mock<IExtendedDropdownEditorService>();
        service.Setup(s => s.GetItems(configuration)).ReturnsAsync(["One", "Two"]);
        var handler = new ExtendedDropDownEditorDataTypeSaveNotificationHandler(service.Object);
        var notification = new DataTypeSavingNotification([dataType.Object], new EventMessages());

        await handler.HandleAsync(notification, CancellationToken.None);

        Assert.Equal(["One", "Two"], Assert.IsType<List<string>>(configurationData["items"]));
    }

    [Fact]
    public async Task HandleAsync_WhenServiceThrows_PropagatesException()
    {
        var configuration = new ExtendedDropdownConfiguration { Url = "https://example.com/items" };
        var existingItems = new List<string> { "Existing" };
        var configurationData = new Dictionary<string, object> { ["items"] = existingItems };
        var dataType = CreateDataType(configuration, configurationData: configurationData);
        var service = new Mock<IExtendedDropdownEditorService>();
        service.Setup(s => s.GetItems(configuration))
            .ThrowsAsync(new InvalidOperationException("boom"));
        var handler = new ExtendedDropDownEditorDataTypeSaveNotificationHandler(service.Object);
        var notification = new DataTypeSavingNotification([dataType.Object], new EventMessages());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.HandleAsync(notification, CancellationToken.None));

        Assert.Same(existingItems, configurationData["items"]);
    }

    private static Mock<IDataType> CreateDataType(
        ExtendedDropdownConfiguration? configuration,
        string editorAlias = Constants.PropertyEditors.Aliases.ExtendedDropdownEditor,
        Dictionary<string, object>? configurationData = null)
    {
        var dataType = new Mock<IDataType>();
        dataType.SetupGet(type => type.EditorAlias).Returns(editorAlias);
        dataType.SetupGet(type => type.ConfigurationObject).Returns(configuration);
        dataType.SetupGet(type => type.ConfigurationData).Returns(configurationData ?? new Dictionary<string, object>());
        dataType.SetupGet(type => type.Name).Returns("Test Data Type");
        dataType.SetupGet(type => type.Id).Returns(42);
        return dataType;
    }
}
