import type { UmbEntryPointOnInit } from "@umbraco-cms/backoffice/extension-api";
import { ManifestLocalizations } from "./lang/manifests.ts";
import { manifest } from "./editor/manifests.ts";

export const onInit: UmbEntryPointOnInit = (_host, extensionRegistry) => {
    extensionRegistry.registerMany([...ManifestLocalizations, manifest]);
};
