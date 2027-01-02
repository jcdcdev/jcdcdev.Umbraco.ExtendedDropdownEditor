using jcdcdev.Umbraco.ExtendedDropdownEditor.Core;
using jcdcdev.Umbraco.ExtendedDropdownEditor.PropertyEditors;
using Microsoft.Extensions.Logging;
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
        var handler = new ExtendedDropDownEditorDataTypeSaveNotificationHandler(
            service.Object,
            new RecordingLogger<ExtendedDropDownEditorDataTypeSaveNotificationHandler>());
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
        service.Setup(s => s.GetItems(configuration, It.IsAny<CancellationToken>()))
            .ReturnsAsync(["One", "Two"]);
        var handler = new ExtendedDropDownEditorDataTypeSaveNotificationHandler(
            service.Object,
            new RecordingLogger<ExtendedDropDownEditorDataTypeSaveNotificationHandler>());
        var notification = new DataTypeSavingNotification([dataType.Object], new EventMessages());

        await handler.HandleAsync(notification, CancellationToken.None);

        Assert.Equal(["One", "Two"], Assert.IsType<List<string>>(configurationData["items"]));
    }

    [Fact]
    public async Task HandleAsync_WhenServiceThrows_LogsAndPreservesExistingItems()
    {
        var configuration = new ExtendedDropdownConfiguration { Url = "https://example.com/items" };
        var existingItems = new List<string> { "Existing" };
        var configurationData = new Dictionary<string, object> { ["items"] = existingItems };
        var dataType = CreateDataType(configuration, configurationData: configurationData);
        var service = new Mock<IExtendedDropdownEditorService>();
        service.Setup(s => s.GetItems(configuration, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));
        var logger = new RecordingLogger<ExtendedDropDownEditorDataTypeSaveNotificationHandler>();
        var handler = new ExtendedDropDownEditorDataTypeSaveNotificationHandler(service.Object, logger);
        var notification = new DataTypeSavingNotification([dataType.Object], new EventMessages());

        await handler.HandleAsync(notification, CancellationToken.None);

        Assert.Same(existingItems, configurationData["items"]);
        Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, logger.Entries[0].Level);
    }

    [Fact]
    public async Task HandleAsync_WhenServiceThrowsAndNoItemsExist_AddsEmptyItems()
    {
        var configuration = new ExtendedDropdownConfiguration { Url = "https://example.com/items" };
        var configurationData = new Dictionary<string, object>();
        var dataType = CreateDataType(configuration, configurationData: configurationData);
        var service = new Mock<IExtendedDropdownEditorService>();
        service.Setup(s => s.GetItems(configuration, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));
        var handler = new ExtendedDropDownEditorDataTypeSaveNotificationHandler(
            service.Object,
            new RecordingLogger<ExtendedDropDownEditorDataTypeSaveNotificationHandler>());
        var notification = new DataTypeSavingNotification([dataType.Object], new EventMessages());

        await handler.HandleAsync(notification, CancellationToken.None);

        Assert.Empty(Assert.IsType<List<string>>(configurationData["items"]));
    }

    [Fact]
    public async Task HandleAsync_WhenCancelled_RethrowsOperationCanceledException()
    {
        var configuration = new ExtendedDropdownConfiguration { Url = "https://example.com/items" };
        var dataType = CreateDataType(configuration, configurationData: new Dictionary<string, object>());
        var service = new Mock<IExtendedDropdownEditorService>();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        service.Setup(s => s.GetItems(configuration, cts.Token))
            .ThrowsAsync(new OperationCanceledException(cts.Token));
        var handler = new ExtendedDropDownEditorDataTypeSaveNotificationHandler(
            service.Object,
            new RecordingLogger<ExtendedDropDownEditorDataTypeSaveNotificationHandler>());
        var notification = new DataTypeSavingNotification([dataType.Object], new EventMessages());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            handler.HandleAsync(notification, cts.Token));
    }

    private static Mock<IDataType> CreateDataType(
        ExtendedDropdownConfiguration configuration,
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
