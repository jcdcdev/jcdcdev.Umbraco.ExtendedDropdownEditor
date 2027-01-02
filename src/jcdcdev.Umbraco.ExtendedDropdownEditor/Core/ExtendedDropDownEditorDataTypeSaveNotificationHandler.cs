using jcdcdev.Umbraco.ExtendedDropdownEditor.PropertyEditors;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Extensions;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Core;

public class ExtendedDropDownEditorDataTypeSaveNotificationHandler(
    IExtendedDropdownEditorService service,
    ILogger<ExtendedDropDownEditorDataTypeSaveNotificationHandler> logger)
    : INotificationAsyncHandler<DataTypeSavingNotification>
{
    public async Task HandleAsync(DataTypeSavingNotification notification, CancellationToken cancellationToken)
    {
        foreach (var dataType in notification.SavedEntities)
        {
            if (dataType.EditorAlias != Constants.PropertyEditors.Aliases.ExtendedDropdownEditor)
            {
                continue;
            }

            var config = dataType.ConfigurationAs<ExtendedDropdownConfiguration>();
            if (config == null)
            {
                continue;
            }

            try
            {
                var items = await service.GetItems(config, cancellationToken);
                dataType.ConfigurationData["items"] = items;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Failed to load items for Extended Dropdown data type {DataTypeName} ({DataTypeId}).",
                    dataType.Name,
                    dataType.Id);
                dataType.ConfigurationData.TryAdd("items", new List<string>());
            }
        }
    }
}
