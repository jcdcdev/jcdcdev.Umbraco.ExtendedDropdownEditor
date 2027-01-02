import { createExtensionElement } from "@umbraco-cms/backoffice/extension-api";
import { umbExtensionsRegistry } from "@umbraco-cms/backoffice/extension-registry";
import { UmbChangeEvent } from "@umbraco-cms/backoffice/event";
import { filter, firstValueFrom } from "@umbraco-cms/backoffice/external/rxjs";
import { customElement, html, property, state } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement } from "@umbraco-cms/backoffice/lit-element";
import type {
    ManifestPropertyEditorUi,
    UmbPropertyEditorConfigCollection,
    UmbPropertyEditorUiElement
} from "@umbraco-cms/backoffice/property-editor";
import { getNativeDropdownUiAlias, isMultipleSelection } from "./native-dropdown.ts";

@customElement("umb-property-editor-ui-extended-dropdown")
export class UmbPropertyEditorUiExtendedDropdownElement extends UmbLitElement implements UmbPropertyEditorUiElement {
    @property({ attribute: false }) value?: unknown;
    @property({ attribute: false }) config?: UmbPropertyEditorConfigCollection;
    @property({ type: Boolean, reflect: true }) readonly = false;
    @property({ type: Boolean }) mandatory?: boolean;
    @property({ attribute: false }) mandatoryMessage?: string;
    @property({ attribute: false }) name?: string;
    @property({ attribute: false }) alias?: string;
    @property({ attribute: false }) manifest?: ManifestPropertyEditorUi;
    @property({ attribute: false }) dataSourceAlias?: string;

    @state() private _nativeElement?: UmbPropertyEditorUiElement;

    private _loadedAlias?: string;
    private _loadGeneration = 0;

    override connectedCallback() {
        super.connectedCallback();
        this._ensureNativeElement();
    }

    override disconnectedCallback() {
        super.disconnectedCallback();
        this._loadGeneration++;
        this._loadedAlias = undefined;
        this._disposeNativeElement();
    }

    protected override updated(changedProperties: Map<PropertyKey, unknown>) {
        super.updated(changedProperties);
        if (changedProperties.has("config")) {
            this._ensureNativeElement();
        }
        this._mountNativeElement();
        this._syncNativeElement();
    }

    private _ensureNativeElement() {
        const alias = getNativeDropdownUiAlias(isMultipleSelection(this.config));
        if (alias === this._loadedAlias) return;
        this._loadedAlias = alias;
        const generation = ++this._loadGeneration;
        void this._loadNativeElement(alias, generation);
    }

    private async _loadNativeElement(alias: string, generation: number) {
        let element: UmbPropertyEditorUiElement | undefined;
        try {
            const manifest = await firstValueFrom(
                umbExtensionsRegistry.byAlias<ManifestPropertyEditorUi>(alias).pipe(
                    filter((manifest): manifest is ManifestPropertyEditorUi => manifest !== undefined)
                )
            );
            element = await createExtensionElement<UmbPropertyEditorUiElement>(manifest);
        } catch (error) {
            console.error(`[ExtendedDropdownEditor] Failed to load native property editor UI '${alias}'.`, error);
        }

        if (generation !== this._loadGeneration) {
            element?.remove();
            return;
        }

        this._disposeNativeElement();
        if (!element) return;

        element.addEventListener(UmbChangeEvent.TYPE, this._onNativeChange);
        this._nativeElement = element;
        this._syncNativeElement();
        this.requestUpdate();
    }

    private _onNativeChange = () => {
        if (!this._nativeElement) return;
        this.value = this._nativeElement.value;
        this.dispatchEvent(new UmbChangeEvent());
    };

    private _mountNativeElement() {
        const host = this.renderRoot.querySelector<HTMLDivElement>("#native-host");
        if (!host) return;
        const element = this._nativeElement;
        if (!element) {
            host.replaceChildren();
            return;
        }
        if (element.parentElement !== host) {
            host.replaceChildren(element);
        }
    }

    private _syncNativeElement() {
        const element = this._nativeElement;
        if (!element) return;
        element.value = this.value;
        element.config = this.config;
        element.readonly = this.readonly;
        if (this.mandatory !== undefined) element.mandatory = this.mandatory;
        if (this.mandatoryMessage !== undefined) element.mandatoryMessage = this.mandatoryMessage;
        if (this.name !== undefined) element.name = this.name;
        if (this.alias !== undefined) element.alias = this.alias;
        if (this.manifest !== undefined) element.manifest = this.manifest;
        if (this.dataSourceAlias !== undefined) element.dataSourceAlias = this.dataSourceAlias;
    }

    private _disposeNativeElement() {
        const element = this._nativeElement;
        if (!element) return;
        element.removeEventListener(UmbChangeEvent.TYPE, this._onNativeChange);
        element.remove();
        this._nativeElement = undefined;
    }

    override render() {
        return html`<div id="native-host"></div>`;
    }
}
