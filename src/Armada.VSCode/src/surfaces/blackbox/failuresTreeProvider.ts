import * as vscode from 'vscode';
import type { BlackBoxEntrySummary } from 'armada-ai-client/types/blackbox';
import { entryKind, entryLabel, formatAge, isOpen } from '../../util/format';
import { BlackBoxStore } from './blackBoxStore';
import { t, tf } from '../../i18n';
import { humanize } from '../ops/presentation';

/** Tree view id in the Armada container (package.json contributes.views.armada). */
export const FAILURES_VIEW_ID = 'armadaFailures';

/** Tree view id of the optional copy in the Explorer (armada.failures.showInExplorer). */
export const FAILURES_EXPLORER_VIEW_ID = 'armadaFailuresExplorer';

/** A vessel group. */
export interface VesselNode {
  kind: 'vessel';
  vesselId: string;
  vesselName: string;
  entries: BlackBoxEntrySummary[];
}

/** One black box entry. */
export interface EntryNode {
  kind: 'entry';
  entry: BlackBoxEntrySummary;
}

/** An informational row (errors, empty states). */
export interface MessageNode {
  kind: 'message';
  text: string;
  detail?: string;
  icon: string;
  command?: string;
}

export type FailureNode = VesselNode | EntryNode | MessageNode;

/** Tree data for "Armada Failures": recent entries grouped by vessel. */
export class FailuresTreeProvider implements vscode.TreeDataProvider<FailureNode>, vscode.Disposable {
  private readonly _Store: BlackBoxStore;
  private readonly _OnDidChange = new vscode.EventEmitter<FailureNode | undefined>();
  private readonly _Subscription: { dispose(): void };
  private readonly _Now: () => Date;

  public readonly onDidChangeTreeData: vscode.Event<FailureNode | undefined> = this._OnDidChange.event;

  /**
   * @throws Error when store is missing.
   */
  public constructor(store: BlackBoxStore, now?: () => Date) {
    if (!store) throw new Error('store is required');
    this._Store = store;
    this._Now = now ?? (() => new Date());
    this._Subscription = store.onDidChange(() => this._OnDidChange.fire(undefined));
  }

  /** Badge for the view: open entry count, or undefined when zero. */
  public badge(): vscode.ViewBadge | undefined {
    const count = this._Store.openCount;
    if (!count) return undefined;
    return { value: count, tooltip: tf('{count, plural, one {# open Armada black box entry} other {# open Armada black box entries}}', { count }) };
  }

  /** Short description for the view header. */
  public viewDescription(): string | undefined {
    if (this._Store.status !== 'ready') return undefined;
    if (this._Store.filtered) return this._Store.matches.map((m) => m.vessel.name || m.vessel.id).filter((v, i, a) => a.indexOf(v) === i).join(', ');
    return t('all vessels');
  }

  public getChildren(element?: FailureNode): FailureNode[] {
    if (!element) return this.rootNodes();
    if (element.kind === 'vessel') return element.entries.map((entry) => ({ kind: 'entry', entry }));
    return [];
  }

  public getTreeItem(element: FailureNode): vscode.TreeItem {
    if (element.kind === 'message') {
      const item = new vscode.TreeItem(element.text, vscode.TreeItemCollapsibleState.None);
      item.iconPath = new vscode.ThemeIcon(element.icon);
      item.tooltip = element.detail ?? element.text;
      if (element.command) item.command = { command: element.command, title: element.text };
      item.contextValue = 'armadaMessage';
      return item;
    }
    if (element.kind === 'vessel') {
      const open = element.entries.filter(isOpen).length;
      const item = new vscode.TreeItem(element.vesselName, vscode.TreeItemCollapsibleState.Expanded);
      item.id = `vessel:${element.vesselId}`;
      item.iconPath = new vscode.ThemeIcon('repo');
      item.description = tf('{{count}} open', { count: open });
      item.tooltip = `${element.vesselName} (${element.vesselId}): ${tf('{count, plural, one {# entry} other {# entries}}', { count: element.entries.length })}, ${tf('{{count}} open', { count: open })}`;
      item.contextValue = 'armadaFailuresVessel';
      return item;
    }
    const entry = element.entry;
    const open = isOpen(entry);
    const item = new vscode.TreeItem(entryLabel(entry), vscode.TreeItemCollapsibleState.None);
    item.id = `entry:${entry.id}`;
    const parts = [entryKind(entry), entry.step, formatAge(entry.createdUtc, this._Now())].filter((p) => !!p);
    item.description = parts.join(', ');
    const tooltip = new vscode.MarkdownString(undefined, false);
    tooltip.appendMarkdown(`**${escapeMd(entryLabel(entry))}**\n\n`);
    tooltip.appendMarkdown(`- ${t('Entry')}: \`${entry.id}\`\n`);
    if (entry.phase || entry.step) tooltip.appendMarkdown(`- ${t('Where')}: ${escapeMd([entry.phase, entry.step].filter(Boolean).join(' / '))}\n`);
    if (entry.statusBefore || entry.statusAfter) tooltip.appendMarkdown(`- ${t('Status')}: ${escapeMd(`${humanize(entry.statusBefore) || '?'} → ${humanize(entry.statusAfter) || '?'}`)}\n`);
    if (entry.triage) tooltip.appendMarkdown(`- ${t('Triage')}: ${escapeMd(humanize(entry.triage))}\n`);
    tooltip.appendMarkdown(`- ${t('Resolution')}: ${escapeMd(humanize(entry.resolution ?? 'Open'))}\n`);
    tooltip.appendMarkdown(`- ${t('Captured')}: ${escapeMd(entry.createdUtc)}\n`);
    item.tooltip = tooltip;
    item.iconPath = new vscode.ThemeIcon(open ? 'error' : 'pass', new vscode.ThemeColor(open ? 'problemsErrorIcon.foreground' : 'testing.iconPassed'));
    item.contextValue = open ? 'armadaEntryOpen' : 'armadaEntryResolved';
    item.command = { command: 'armada.openEntry', title: t('Open Black Box'), arguments: [element] };
    return item;
  }

  public dispose(): void {
    this._Subscription.dispose();
    this._OnDidChange.dispose();
  }

  private rootNodes(): FailureNode[] {
    const store = this._Store;
    // Empty when disconnected so VS Code shows the view's welcome content (contributes.viewsWelcome) with its Connect button.
    if (store.status === 'disconnected') return [];
    if (store.status === 'error') {
      return [{ kind: 'message', text: store.error ?? t('Could not load black box entries.'), detail: store.error, icon: 'warning', command: 'armada.refreshFailures' }];
    }
    if (store.status === 'loading' && store.entries.length === 0) {
      return [{ kind: 'message', text: t('Loading black box entries...'), icon: 'loading~spin' }];
    }

    const groups = new Map<string, VesselNode>();
    for (const entry of store.entries) {
      const vesselId = entry.vesselId || '(none)';
      let group = groups.get(vesselId);
      if (!group) {
        const vessel = store.vessels.find((v) => v.id === entry.vesselId);
        group = { kind: 'vessel', vesselId, vesselName: entry.vesselName || vessel?.name || (entry.vesselId ? entry.vesselId : t('No vessel')), entries: [] };
        groups.set(vesselId, group);
      }
      group.entries.push(entry);
    }

    const nodes: FailureNode[] = [];
    if (store.unmatchedWorkspace) {
      nodes.push({ kind: 'message', text: t('No vessel matches this workspace; showing all vessels.'), icon: 'info' });
    }
    if (groups.size === 0) {
      nodes.push({ kind: 'message', text: store.filtered ? t('No open failures for this repository.') : t('No open black box entries.'), icon: 'check' });
      return nodes;
    }
    nodes.push(...Array.from(groups.values()).sort((a, b) => a.vesselName.localeCompare(b.vesselName)));
    return nodes;
  }
}

function escapeMd(value: string): string {
  return value.replace(/[\\`*_[\]<>|]/g, (c) => `\\${c}`);
}
