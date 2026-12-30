using jcdcdev.Umbraco.ExtendedDropdownEditor.PropertyEditors;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.Core;

public interface IExtendedDropdownEditorService
{
    Task<List<string>> GetItemsFromUrl(string url, CancellationToken cancellationToken = default);
    Task<List<string>> GetItemsFromFile(string? filePath, CancellationToken cancellationToken = default);
    Task<List<string>> GetItems(ExtendedDropdownConfiguration configuration, CancellationToken cancellationToken = default);
}