/*
 * The resource views: one tree per area (Backlog, Fleet Actions, Delivery, Configuration, Activity, System), each
 * listing its kinds of record; expanding a kind loads its records. A record opens as a page drawn with the VS Code
 * theme (its fields, long text and structured values, and its actions), and can be created, edited and deleted
 * through native forms with confirmations.
 */

import * as crypto from 'crypto';
import * as vscode from 'vscode';
import { activeDirection, activeLocale, t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';
import { DetailAction, DetailPage, DetailSection, escapeHtml, isDetailMessage, renderDetailContent, renderDetailHtml } from '../ops/detailHtml';
import { statusTone } from '../ops/detailPages';
import { showForm } from '../ops/formPanel';
import { humanize } from '../ops/presentation';
import { openAsPage } from '../dashboard/pageRouting';
import { createRoute, KIND_ROUTES, recordRoute } from '../dashboard/routes';
import { actionOffered, applyEdits, createValues, editFields, fieldLabel, isLongText, leftOutTotal, recordId, recordStatus, recordTitle, ResourceRecord, ResourceSpec, rowsOf, writesOffered } from './resourceSpec';

/** A node in a resource tree. */
export type ResourceNode =
  | { kind: 'type'; spec: ResourceSpec }
  | { kind: 'record'; spec: ResourceSpec; record: ResourceRecord }
  | { kind: 'message'; spec: ResourceSpec; label: string; icon: string };

interface Loaded {
  state: 'loading' | 'ready' | 'error';
  records: ResourceRecord[];
  error?: string;
}

/** Records per kind, loaded on demand and kept until refreshed. */
export class ResourceStore {
  private readonly _Loaded = new Map<string, Loaded>();
  private readonly _Listeners = new Set<(key: string) => void>();
  private readonly _IsConnected: () => boolean;

  /**
   * @throws Error when isConnected is missing.
   */
  public constructor(isConnected: () => boolean) {
    if (!isConnected) throw new Error('isConnected is required');
    this._IsConnected = isConnected;
  }

  public onDidChange(listener: (key: string) => void): { dispose(): void } {
    this._Listeners.add(listener);
    return { dispose: () => this._Listeners.delete(listener) };
  }

  /** The loaded state of a kind, if it was ever loaded. */
  public get(spec: ResourceSpec): Loaded | undefined {
    return this._Loaded.get(spec.key);
  }

  /** Every kind that was loaded. */
  public loadedKeys(): string[] {
    return Array.from(this._Loaded.keys());
  }

  /** Loads (or reloads) a kind. Never throws. */
  public async load(spec: ResourceSpec): Promise<void> {
    if (!this._IsConnected()) {
      this._Loaded.delete(spec.key);
      this.fire(spec.key);
      return;
    }
    const previous = this._Loaded.get(spec.key);
    if (!previous) {
      this._Loaded.set(spec.key, { state: 'loading', records: [] });
      this.fire(spec.key);
    }
    try {
      const records = await spec.list();
      this._Loaded.set(spec.key, { state: 'ready', records });
    } catch (err) {
      this._Loaded.set(spec.key, { state: 'error', records: previous?.records ?? [], error: describeError(err) });
    }
    this.fire(spec.key);
  }

  /** Forgets everything (on disconnect). */
  public clear(): void {
    const keys = this.loadedKeys();
    this._Loaded.clear();
    for (const key of keys) this.fire(key);
  }

  private fire(key: string): void {
    for (const listener of this._Listeners) listener(key);
  }
}

/** One resource tree. */
export class ResourceTreeProvider implements vscode.TreeDataProvider<ResourceNode>, vscode.Disposable {
  private readonly _Specs: ResourceSpec[];
  private readonly _Store: ResourceStore;
  private readonly _IsConnected: () => boolean;
  private readonly _OnDidChange = new vscode.EventEmitter<ResourceNode | undefined>();
  private readonly _Subscription: { dispose(): void };
  private readonly _TypeNodes: Map<string, ResourceNode>;

  public readonly onDidChangeTreeData: vscode.Event<ResourceNode | undefined> = this._OnDidChange.event;

  /**
   * @throws Error when specs or store is missing.
   */
  public constructor(specs: ResourceSpec[], store: ResourceStore, isConnected: () => boolean) {
    if (!specs || !store) throw new Error('specs and store are required');
    this._Specs = specs;
    this._Store = store;
    this._IsConnected = isConnected;
    this._TypeNodes = new Map(specs.map((spec) => [spec.key, { kind: 'type', spec } as ResourceNode]));
    this._Subscription = store.onDidChange((key) => {
      const node = this._TypeNodes.get(key);
      if (node) this._OnDidChange.fire(node);
    });
  }

  public refresh(): void {
    this._OnDidChange.fire(undefined);
  }

  public getChildren(element?: ResourceNode): ResourceNode[] {
    if (!this._IsConnected()) return [];
    if (!element) return this._Specs.map((spec) => this._TypeNodes.get(spec.key) as ResourceNode);
    if (element.kind !== 'type') return [];
    const loaded = this._Store.get(element.spec);
    if (!loaded) {
      void this._Store.load(element.spec);
      return [{ kind: 'message', spec: element.spec, label: t('Loading...'), icon: 'loading~spin' }];
    }
    if (loaded.state === 'loading') return [{ kind: 'message', spec: element.spec, label: t('Loading...'), icon: 'loading~spin' }];
    const rows: ResourceNode[] = loaded.records.map((record) => ({ kind: 'record', spec: element.spec, record }));
    const total = leftOutTotal(loaded.records);
    if (total !== undefined) rows.push({ kind: 'message', spec: element.spec, label: tf('Showing {{shown}} of {{total}}', { shown: loaded.records.length, total }), icon: 'info' });
    if (loaded.state === 'error') rows.unshift({ kind: 'message', spec: element.spec, label: tf('Could not load: {{error}}', { error: loaded.error }), icon: 'error' });
    return rows.length ? rows : [{ kind: 'message', spec: element.spec, label: tf('{{kinds}}: none', { kinds: t(element.spec.plural) }), icon: 'info' }];
  }

  public getTreeItem(node: ResourceNode): vscode.TreeItem {
    if (node.kind === 'type') {
      const loaded = this._Store.get(node.spec);
      const item = new vscode.TreeItem(t(node.spec.plural), vscode.TreeItemCollapsibleState.Collapsed);
      item.id = `resource:type:${node.spec.key}`;
      item.iconPath = new vscode.ThemeIcon(node.spec.icon);
      item.description = loaded?.state === 'ready' ? String(leftOutTotal(loaded.records) ?? loaded.records.length) : undefined;
      item.command = KIND_ROUTES[node.spec.key] ? { command: 'armada.page.openList', title: t('Open|verb'), arguments: [node.spec.key] } : undefined;
      item.contextValue = `armadaResourceType${(node.spec.create && node.spec.createFields) || node.spec.createCommand ? ' armadaResourceType.creatable' : ''}`;
      return item;
    }
    if (node.kind === 'message') {
      const item = new vscode.TreeItem(node.label, vscode.TreeItemCollapsibleState.None);
      item.id = `resource:message:${node.spec.key}:${node.label}`;
      item.iconPath = new vscode.ThemeIcon(node.icon);
      return item;
    }
    const spec = node.spec;
    const id = recordId(spec, node.record);
    const item = new vscode.TreeItem(recordTitle(node.record), vscode.TreeItemCollapsibleState.None);
    item.id = `resource:${spec.key}:${id}`;
    const status = recordStatus(node.record);
    const tone = status ? statusTone(status) : 'muted';
    item.iconPath = new vscode.ThemeIcon(spec.icon, tone === 'error' ? new vscode.ThemeColor('testing.iconFailed') : tone === 'ok' ? new vscode.ThemeColor('testing.iconPassed') : tone === 'warn' ? new vscode.ThemeColor('list.warningForeground') : undefined);
    item.description = spec.describe?.(node.record) || humanize(status);
    const tooltip = new vscode.MarkdownString(`**${recordTitle(node.record).replace(/[*_`[\]]/g, '\\$&')}**\n\n${t(spec.label)} · \`${id}\``);
    item.tooltip = tooltip;
    const flags = [spec.update ? 'editable' : '', spec.remove ? 'deletable' : '', spec.actions?.length ? 'actionable' : ''].filter(Boolean).map((f) => ` armadaResource.${f}`).join('');
    item.contextValue = `armadaResource armadaResource.${spec.key}${flags}`;
    item.command = { command: 'armada.resource.open', title: t('Open|verb'), arguments: [spec.key, id] };
    return item;
  }

  public dispose(): void {
    this._Subscription.dispose();
    this._OnDidChange.dispose();
  }
}

/** The create form's title in the display language ("New Runtime Login"). Pure, for tests. */
export function createFormTitle(spec: ResourceSpec): string {
  return tf('New {{kind}}', { kind: t(spec.label) });
}

/** The edit form's title in the display language ("Edit Runtime Login: personal"). Pure, for tests. */
export function editFormTitle(spec: ResourceSpec, record: ResourceRecord): string {
  return tf('Edit {{kind}}: {{name}}', { kind: t(spec.label), name: recordTitle(record) });
}

/** Builds a record's page. isAdmin false hides the admin-only actions, edit and delete. Pure, for tests. */
export function resourcePage(spec: ResourceSpec, record: ResourceRecord, isAdmin = true): DetailPage {
  const id = recordId(spec, record);
  const actions: DetailAction[] = [];
  const writes = writesOffered(spec, isAdmin);
  if (spec.update && writes) actions.push({ label: 'Edit', command: 'armada.resource.edit', args: [spec.key, id], primary: true });
  (spec.actions ?? []).forEach((action, index) => {
    if (actionOffered(action, record, isAdmin)) actions.push({ label: action.label, command: 'armada.resource.action', args: [spec.key, id, index] });
  });
  if (spec.remove && writes) actions.push({ label: 'Delete', command: 'armada.resource.delete', args: [spec.key, id] });
  if (spec.route) actions.push({ label: 'Open in Browser', command: 'armada.openInBrowser', args: [spec.route(record)] });

  const rows: Array<{ label: string; value: string; code?: boolean }> = [];
  const sections: DetailSection[] = [];
  for (const [key, value] of Object.entries(spec.present ? spec.present(record) : record)) {
    if (value === null || value === undefined || value === '') continue;
    if (typeof value === 'string') {
      if (isLongText(key, value)) sections.push({ kind: 'pre', title: fieldLabel(key), text: value });
      else rows.push({ label: fieldLabel(key), value: /Utc$/.test(key) ? new Date(value).toLocaleString() : value, code: /Id$|^id$|Hash$|Branch|Name$/.test(key) && !/displayName/i.test(key) });
    } else if (typeof value === 'number' || typeof value === 'boolean') {
      rows.push({ label: fieldLabel(key), value: typeof value === 'boolean' ? t(value ? 'Yes' : 'No') : String(value) });
    } else if (Array.isArray(value) && value.every((v) => typeof v === 'string' || typeof v === 'number')) {
      if (value.length) rows.push({ label: fieldLabel(key), value: value.join(', ') });
    } else if (typeof value === 'object' && (!Array.isArray(value) || value.length)) {
      sections.push({ kind: 'pre', title: fieldLabel(key), text: JSON.stringify(value, null, 2) });
    }
  }
  const status = recordStatus(record);
  return {
    title: recordTitle(record),
    status: status ? { label: spec.presentStatus ? spec.presentStatus(record) : humanize(status), tone: statusTone(status === 'SignedIn' ? 'Complete' : status) } : undefined,
    subtitle: id,
    actions,
    sections: [{ kind: 'fields', rows }, ...sections],
  };
}

/** Record pages, commands and forms. */
export class ResourceController implements vscode.Disposable {
  private readonly _Specs: Map<string, ResourceSpec>;
  private readonly _Store: ResourceStore;
  private readonly _Pages = new Map<string, { panel: vscode.WebviewPanel; html: string }>();
  private readonly _Disposables: vscode.Disposable[] = [];
  private readonly _OnChanged: ((key: string) => void) | undefined;
  private readonly _IsAdmin: () => boolean;

  /**
   * isAdmin tells whether the caller is a tenant or global admin (admin-only actions, edit and delete are hidden
   * otherwise); it defaults to true.
   * @throws Error when specs or store is missing.
   */
  public constructor(specs: ResourceSpec[], store: ResourceStore, requireConnected: () => Promise<boolean>, onChanged?: (key: string) => void, isAdmin?: () => boolean) {
    if (!specs || !store) throw new Error('specs and store are required');
    this._Specs = new Map(specs.map((s) => [s.key, s]));
    this._Store = store;
    this._OnChanged = onChanged;
    this._IsAdmin = isAdmin ?? (() => true);
    const refuseWrite = (spec: ResourceSpec): boolean => {
      if (writesOffered(spec, this._IsAdmin())) return false;
      void vscode.window.showWarningMessage(`Armada: ${tf('{{kinds}}: only a tenant admin can change them. Ask an admin, or connect with an admin\'s key.', { kinds: t(spec.plural) })}`);
      return true;
    };
    const register = (command: string, fn: (...args: unknown[]) => Promise<unknown>): void => {
      this._Disposables.push(vscode.commands.registerCommand(command, async (...args: unknown[]) => {
        try {
          return await fn(...args);
        } catch (err) {
          void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
          return undefined;
        }
      }));
    };
    register('armada.resource.open', async (a, b) => {
      const target = this.target(a, b);
      if (target && (await requireConnected())) await this.open(target.spec, target.id);
    });
    register('armada.showResult', async (title, data) => {
      if (typeof title === 'string') await this.showResult(title, data);
    });
    register('armada.resource.refresh', async (a) => {
      const spec = this.specOf(a);
      if (spec) await store.load(spec);
      else for (const key of store.loadedKeys()) await store.load(this._Specs.get(key) as ResourceSpec);
    });
    register('armada.resource.create', async (a) => {
      const spec = this.specOf(a);
      if (spec && refuseWrite(spec)) return;
      // The dashboard's create form (with its vessel, fleet and captain pickers) when pages are preferred.
      if (spec && openAsPage(createRoute(spec.key))) return;
      if (spec) await this.create(spec);
    });
    register('armada.resource.edit', async (a, b) => {
      const target = this.target(a, b);
      if (target && refuseWrite(target.spec)) return;
      if (target && openAsPage(this.routeOf(target.spec, target.id))) return;
      if (target) await this.edit(target.spec, target.id);
    });
    register('armada.resource.delete', async (a, b) => {
      // From a tree with several records selected, VS Code passes the clicked node and the whole selection.
      if (Array.isArray(b) && b.length > 1) {
        const nodes = (b as ResourceNode[]).filter((n): n is Extract<ResourceNode, { kind: 'record' }> => n?.kind === 'record' && !!n.spec.remove);
        if (!nodes.length) return;
        if ((await vscode.window.showWarningMessage(tf('Delete {{count}} records? This cannot be undone.', { count: nodes.length }), { modal: true }, t('Delete'))) !== t('Delete')) return;
        const failures: string[] = [];
        for (const node of nodes) {
          try {
            await node.spec.remove?.(recordId(node.spec, node.record));
          } catch (err) {
            failures.push(`${recordTitle(node.record)}: ${describeError(err)}`);
          }
        }
        for (const spec of new Set(nodes.map((n) => n.spec))) await this._Store.load(spec);
        if (failures.length) void vscode.window.showErrorMessage(`Armada: ${tf('{{count}} could not be deleted. {{errors}}', { count: failures.length, errors: failures.slice(0, 3).join('; ') })}`);
        else void vscode.window.showInformationMessage(`Armada: ${tf('Deleted {{count}} records.', { count: nodes.length })}`);
        return;
      }
      const target = this.target(a, b);
      if (target && refuseWrite(target.spec)) return;
      if (target) await this.remove(target.spec, target.id);
    });
    register('armada.resource.action', async (a, b, c) => {
      const target = this.target(a, b);
      if (!target) return;
      const record = await this.read(target.spec, target.id);
      const available = (target.spec.actions ?? []).map((action, index) => ({ action, index })).filter(({ action }) => actionOffered(action, record, this._IsAdmin()));
      let index = typeof c === 'number' ? c : undefined;
      if (index === undefined) {
        if (!available.length) {
          void vscode.window.showInformationMessage(`Armada: ${tf('{{kind}}: your role has no actions here.', { kind: t(target.spec.label) })}`);
          return;
        }
        const picked = await vscode.window.showQuickPick(available.map(({ action, index: i }) => ({ label: t(action.label), index: i })), { title: `${t(target.spec.label)}: ${recordTitle(record)}` });
        if (!picked) return;
        index = picked.index;
      }
      const action = target.spec.actions?.[index];
      if (!action) return;
      if (action.adminOnly && !this._IsAdmin()) {
        void vscode.window.showWarningMessage(`Armada: ${tf('{{action}}: only a tenant admin can do this.', { action: t(action.label).replace(/\.\.\.$/, '') })}`);
        return;
      }
      const confirmLabel = t(action.label);
      if (action.confirm && (await vscode.window.showWarningMessage(t(await action.confirm(record)), { modal: true }, confirmLabel)) !== confirmLabel) return;
      const result = await action.run(record);
      if (action.showResult && result !== undefined) {
        await this.showResult(`${t(action.showResult)}: ${recordTitle(record)}`, result);
        return;
      }
      await this.afterChange(target.spec, target.id);
    });
  }

  /** Reloads every open page and every loaded kind (connection changes, poll ticks). */
  public async refreshAll(): Promise<void> {
    for (const key of this._Store.loadedKeys()) {
      const spec = this._Specs.get(key);
      if (spec) await this._Store.load(spec);
    }
  }

  public dispose(): void {
    for (const d of this._Disposables) d.dispose();
    for (const { panel } of this._Pages.values()) panel.dispose();
  }

  private specOf(arg: unknown): ResourceSpec | undefined {
    if (typeof arg === 'string') return this._Specs.get(arg);
    if (arg && typeof arg === 'object' && 'spec' in arg) return (arg as { spec: ResourceSpec }).spec;
    return undefined;
  }

  private target(a: unknown, b: unknown): { spec: ResourceSpec; id: string } | undefined {
    if (typeof a === 'string' && typeof b === 'string') {
      const spec = this._Specs.get(a);
      return spec ? { spec, id: b } : undefined;
    }
    if (a && typeof a === 'object' && (a as ResourceNode).kind === 'record') {
      const node = a as Extract<ResourceNode, { kind: 'record' }>;
      return { spec: node.spec, id: recordId(node.spec, node.record) };
    }
    return undefined;
  }

  private async read(spec: ResourceSpec, id: string): Promise<ResourceRecord> {
    if (spec.get) return spec.get(id);
    let found = this._Store.get(spec)?.records.find((r) => recordId(spec, r) === id);
    if (!found) {
      await this._Store.load(spec);
      found = this._Store.get(spec)?.records.find((r) => recordId(spec, r) === id);
    }
    if (!found) throw new Error(tf('{{kind}} {{id}} was not found.', { kind: t(spec.label), id }));
    return found;
  }

  /** The dashboard page of a record: its detail page, or its kind's list when the dashboard has none. */
  private routeOf(spec: ResourceSpec, id: string): string {
    const cached = this._Store.get(spec)?.records.find((r) => recordId(spec, r) === id);
    const record: ResourceRecord = cached ?? { [spec.idKey ?? 'id']: id };
    return recordRoute(spec.key, spec.route?.(record));
  }

  private async open(spec: ResourceSpec, id: string): Promise<void> {
    // The dashboard's page for the record (its detail page, or its kind's list when it has none).
    if (openAsPage(this.routeOf(spec, id))) return;
    if (spec.open) {
      await spec.open(await this.read(spec, id));
      return;
    }
    const key = `${spec.key}:${id}`;
    let entry = this._Pages.get(key);
    if (entry) entry.panel.reveal(undefined, false);
    else {
      const panel = vscode.window.createWebviewPanel('armada.resource', t(spec.label), vscode.ViewColumn.Active, { enableScripts: true, enableFindWidget: true });
      panel.webview.onDidReceiveMessage((message: unknown) => {
        if (isDetailMessage(message)) void vscode.commands.executeCommand(message.command, ...message.args);
      });
      panel.onDidDispose(() => this._Pages.delete(key));
      entry = { panel, html: '' };
      this._Pages.set(key, entry);
    }
    await this.render(spec, id);
  }

  private async render(spec: ResourceSpec, id: string): Promise<void> {
    const entry = this._Pages.get(`${spec.key}:${id}`);
    if (!entry) return;
    try {
      const page = resourcePage(spec, await this.read(spec, id), this._IsAdmin());
      entry.panel.title = page.title.length > 40 ? `${page.title.slice(0, 39)}…` : page.title;
      const body = renderDetailContent(page);
      if (!entry.html) entry.panel.webview.html = renderDetailHtml(page, crypto.randomBytes(16).toString('base64'));
      else if (body !== entry.html) void entry.panel.webview.postMessage({ type: 'update', html: body });
      entry.html = body;
    } catch (err) {
      entry.panel.webview.html = `<!DOCTYPE html><html lang="${escapeHtml(activeLocale())}" dir="${activeDirection()}"><body style="font-family:var(--vscode-font-family);color:var(--vscode-errorForeground);padding:16px" role="alert">${escapeHtml(t('This could not be loaded from Armada.'))} ${escapeHtml(describeError(err))}</body></html>`;
    }
  }

  /** Opens an action's result (an object, or a list of records) as a read-only page. */
  private async showResult(title: string, result: unknown): Promise<void> {
    const rows = Array.isArray(result) ? result : rowsOf(result).length ? rowsOf(result) : undefined;
    const record: ResourceRecord = rows ? { title, count: rows.length, items: rows } : { title, ...(result && typeof result === 'object' ? (result as ResourceRecord) : { value: String(result) }) };
    const page = resourcePage({ key: 'result', label: title, plural: title, icon: 'info', view: 'system', list: async () => [] }, record);
    page.title = title;
    page.subtitle = undefined;
    page.actions = [];
    const panel = vscode.window.createWebviewPanel('armada.result', title.length > 40 ? `${title.slice(0, 39)}…` : title, vscode.ViewColumn.Active, { enableScripts: true, enableFindWidget: true });
    panel.webview.onDidReceiveMessage((message: unknown) => {
      if (isDetailMessage(message)) void vscode.commands.executeCommand(message.command, ...message.args);
    });
    panel.webview.html = renderDetailHtml(page, crypto.randomBytes(16).toString('base64'));
  }

  private async afterChange(spec: ResourceSpec, id: string | undefined): Promise<void> {
    this._OnChanged?.(spec.key);
    await this._Store.load(spec);
    if (id) await this.render(spec, id);
  }

  private async create(spec: ResourceSpec): Promise<void> {
    if (spec.createCommand) {
      await vscode.commands.executeCommand(spec.createCommand);
      await this._Store.load(spec);
      return;
    }
    if (!spec.create || !spec.createFields) return;
    let fields = spec.createFields;
    if (spec.prepareCreateFields) {
      try {
        fields = await spec.prepareCreateFields(spec.createFields);
      } catch {
        fields = spec.createFields;
      }
    }
    const created = await showForm<unknown>({ title: createFormTitle(spec), submitLabel: 'Create', fields }, async (values) => {
      try {
        return { result: await spec.create?.(createValues(fields, values)) };
      } catch (err) {
        return { error: describeError(err) };
      }
    });
    if (created === undefined) return;
    void vscode.window.showInformationMessage(`Armada: ${tf('{{kind}} created.', { kind: t(spec.label) })}`);
    this._OnChanged?.(spec.key);
    await this._Store.load(spec);
    const id = created && typeof created === 'object' ? recordId(spec, created as ResourceRecord) : '';
    if (id) await this.open(spec, id);
  }

  private async edit(spec: ResourceSpec, id: string): Promise<void> {
    if (!spec.update) return;
    const record = await this.read(spec, id);
    let fields = editFields(spec, record);
    if (spec.prepareEditFields) {
      try {
        fields = await spec.prepareEditFields(fields, record);
      } catch {
        fields = editFields(spec, record);
      }
    }
    const saved = await showForm<boolean>({ title: editFormTitle(spec, record), submitLabel: 'Save', fields }, async (values) => {
      try {
        await spec.update?.(id, applyEdits(record, fields, values));
        return { result: true };
      } catch (err) {
        return { error: describeError(err) };
      }
    });
    if (!saved) return;
    void vscode.window.showInformationMessage(`Armada: ${tf('{{kind}} saved.', { kind: t(spec.label) })}`);
    await this.afterChange(spec, id);
  }

  private async remove(spec: ResourceSpec, id: string): Promise<void> {
    if (!spec.remove) return;
    const record = await this.read(spec, id).catch(() => ({} as ResourceRecord));
    const title = recordTitle(record) || id;
    if ((await vscode.window.showWarningMessage(tf('{{kind}}: delete "{{title}}"? This cannot be undone.', { kind: t(spec.label), title }), { modal: true }, t('Delete'))) !== t('Delete')) return;
    await spec.remove(id);
    void vscode.window.showInformationMessage(`Armada: ${tf('Deleted "{{title}}".', { title })}`);
    this._Pages.get(`${spec.key}:${id}`)?.panel.dispose();
    this._OnChanged?.(spec.key);
    await this._Store.load(spec);
  }
}

