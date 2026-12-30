using jcdcdev.Umbraco.ExtendedDropdownEditor.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.PropertyEditors;

namespace jcdcdev.Umbraco.ExtendedDropdownEditor.PropertyEditors;

[DataEditor(
    Constants.PropertyEditors.Aliases.ExtendedDropdownEditor,
    ValueType = ValueTypes.Text,
    ValueEditorIsReusable = true)]
public class ExtendedDropdownPropertyEditor(
    IDataValueEditorFactory dataValueEditorFactory,
    IIOHelper ioHelper)
    : DropDownPropertyEditorBase(dataValueEditorFactory)
{
    private readonly IIOHelper _ioHelper = ioHelper;

    protected override IConfigurationEditor CreateConfigurationEditor() =>
        new ExtendedDropdownConfigurationEditor(_ioHelper);
}
