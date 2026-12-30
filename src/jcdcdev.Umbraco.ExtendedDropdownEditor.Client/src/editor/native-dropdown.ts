import type { UmbPropertyEditorConfigCollection } from "@umbraco-cms/backoffice/property-editor";

export const MULTIPLE_DROPDOWN_UI_ALIAS = "Umb.PropertyEditorUi.Dropdown";
export const SINGLE_DROPDOWN_UI_ALIAS = "Umb.PropertyEditorUi.Dropdown.Single";

export const getNativeDropdownUiAlias = (multiple: boolean): string =>
    multiple ? MULTIPLE_DROPDOWN_UI_ALIAS : SINGLE_DROPDOWN_UI_ALIAS;

export const isMultipleSelection = (
    config?: Pick<UmbPropertyEditorConfigCollection, "getValueByAlias">
): boolean => config?.getValueByAlias<boolean>("multiple") === true;
