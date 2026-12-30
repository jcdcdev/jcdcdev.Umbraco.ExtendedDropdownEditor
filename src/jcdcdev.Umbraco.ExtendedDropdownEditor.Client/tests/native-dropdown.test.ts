import assert from "node:assert/strict";
import test from "node:test";
import {
    getNativeDropdownUiAlias,
    isMultipleSelection,
    MULTIPLE_DROPDOWN_UI_ALIAS,
    SINGLE_DROPDOWN_UI_ALIAS
} from "../src/editor/native-dropdown.ts";

test("getNativeDropdownUiAlias returns the multiple dropdown UI when multiple is true", () => {
    assert.equal(getNativeDropdownUiAlias(true), MULTIPLE_DROPDOWN_UI_ALIAS);
});

test("getNativeDropdownUiAlias returns the single dropdown UI when multiple is false", () => {
    assert.equal(getNativeDropdownUiAlias(false), SINGLE_DROPDOWN_UI_ALIAS);
});

test("isMultipleSelection returns true when the multiple config value is true", () => {
    assert.equal(isMultipleSelection({ getValueByAlias: () => true }), true);
});

test("isMultipleSelection returns false when the multiple config value is false or missing", () => {
    assert.equal(isMultipleSelection({ getValueByAlias: () => false }), false);
    assert.equal(isMultipleSelection({ getValueByAlias: () => undefined }), false);
    assert.equal(isMultipleSelection(undefined), false);
});
