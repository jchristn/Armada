/*
 * A paged list of records as a tree view: the first page when the view opens, more on request, a reload on live events
 * and poll ticks once it was shown, and rows that say when there is nothing or the load failed. The Briefs and Reports
 * view and the Standing Orders view are made of it.
 */

import * as vscode from 'vscode';
import type { EnumerationResult, PageParams } from 'armada-ai-client/types/models';
import type { BadgeTone } from '@dashboard/lib/badgeTypes';
import { formatRelativeFromUtc } from '@dashboard/i18n/catalog';
import { activeLocale, t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';

/** Records read at a time. */
export const RECORD_PAGE = 25;

/** The most a reload reads again at once, however many pages were opened. */
const RELOAD_LIMIT = 200;

/** A row that is not a record: an error, an empty list, or the way to more. */
export interface MessageRow {
  recordKind: 'message';
  label: string;
  icon: string;
  command?: string;
}

/** A moment relative to now, in the display language ("2 hours ago", "in 20 minutes"). */
export function relative(utc: string | null | undefined): string {
  return utc ? formatRelativeFromUtc(activeLocale(), utc) : '';
}

/** Text that a Markdown tooltip shows as it is. */
export function escapeMarkdown(text: string): string {
  return text.replace(/[\\`*_{}[\]()#+\-.!|<>]/g, (c) => `\\${c}`);
}

const TONE_COLOR: Partial<Record<BadgeTone, string>> = { warning: 'list.warningForeground', failed: 'list.errorForeground', success: 'testing.iconPassed', info: 'charts.blue', running: 'charts.blue' };

/** An icon in the colour of a tone; a plain one for a tone that asks for nothing. The row says the same in words. */
export function toneIcon(icon: string, tone: BadgeTone): vscode.ThemeIcon {
  const color = TONE_COLOR[tone];
  return color ? new vscode.ThemeIcon(icon, new vscode.ThemeColor(color)) : new vscode.ThemeIcon(icon);
}

/**
 * Names a row for a screen reader: its label and its state. Without this a row with a plain text tooltip is read as the
 * tooltip alone, which leaves out what the row is and where it stands.
 */
export function speak(item: vscode.TreeItem): vscode.TreeItem {
  const label = typeof item.label === 'string' ? item.label : item.label?.label ?? '';
  const more = typeof item.tooltip === 'string' && item.tooltip !== label ? item.tooltip : '';
  item.accessibilityInformation = { label: [label, typeof item.description === 'string' ? item.description : '', more].filter(Boolean).join('. ').replace(/\s*\n+\s*/g, ' ') };
  return item;
}

/** The words of a list's own rows, as catalog keys. `failed` takes {{error}}. */
export interface RecordTreeText {
  empty: string;
  failed: string;
}

/** A paged tree of records. Subclasses read a page and draw a record. */
export abstract class RecordTree<T, N> implements vscode.TreeDataProvider<N | MessageRow>, vscode.Disposable {
  private readonly _IsConnected: () => boolean;
  private readonly _MoreCommand: string;
  private readonly _OnDidChange = new vscode.EventEmitter<N | MessageRow | undefined>();
  private _Records: T[] = [];
  private _Next: string | null = null;
  private _Loaded = false;
  private _Error: string | undefined;
  private _Loading: Promise<void> | undefined;
  /** A change arrived while a load was running, so what that load reads may already be old. */
  private _Stale = false;
  /** Counts the times the list was cleared, so a page of the last Admiral never lands in the next one's list. */
  private _Epoch = 0;

  public readonly onDidChangeTreeData: vscode.Event<N | MessageRow | undefined> = this._OnDidChange.event;

  /**
   * @param isConnected Whether an Admiral is connected.
   * @param moreCommand The command that loads the next page.
   * @throws Error when isConnected is missing.
   */
  protected constructor(isConnected: () => boolean, moreCommand: string) {
    if (!isConnected) throw new Error('isConnected is required');
    this._IsConnected = isConnected;
    this._MoreCommand = moreCommand;
  }

  /** The records read so far, newest first. */
  public get records(): readonly T[] {
    return this._Records;
  }

  /** Reads one page. */
  protected abstract read(page: PageParams): Promise<EnumerationResult<T>>;

  /** The row of a record. */
  protected abstract rowOf(record: T): N;

  /** The rows under a row. */
  protected childrenOf(_element: N): Promise<Array<N | MessageRow>> {
    return Promise.resolve([]);
  }

  /** The tree item of a row. */
  protected abstract itemOf(element: N): vscode.TreeItem;

  /** The words of the empty and the failed list. */
  protected abstract text(): RecordTreeText;

  /** Reads the list again, as far as it was opened. Never throws. */
  public reload(): Promise<void> {
    if (!this._IsConnected()) {
      this.clear();
      return Promise.resolve();
    }
    if (this._Loading) {
      this._Stale = true;
      return this._Loading;
    }
    return this.run(true);
  }

  /** Reads it again only when the view has shown it (poll ticks and live events). */
  public refreshIfLoaded(): void {
    if (this._Loaded || this._Loading) void this.reload();
  }

  /** Adds the next page. */
  public async loadMore(): Promise<void> {
    if (!this._Next || this._Loading) return;
    const epoch = this._Epoch;
    try {
      const page = await this.read({ maxResults: RECORD_PAGE, continuationToken: this._Next });
      if (epoch !== this._Epoch) return;
      this._Records = [...this._Records, ...(page.objects ?? [])];
      this._Next = page.continuationToken ?? null;
      this._Error = undefined;
    } catch (err) {
      if (epoch !== this._Epoch) return;
      this._Error = describeError(err);
    }
    this._OnDidChange.fire(undefined);
  }

  /** Forgets everything (on disconnect, or before another Admiral's records load). */
  public clear(): void {
    this._Epoch++;
    if (this._Loading) this._Stale = true;
    this._Records = [];
    this._Next = null;
    this._Loaded = false;
    this._Error = undefined;
    this._OnDidChange.fire(undefined);
  }

  public async getChildren(element?: N | MessageRow): Promise<Array<N | MessageRow>> {
    if (element) return isMessage(element) ? [] : this.childrenOf(element);
    if (!this._IsConnected()) return [];
    if (!this._Loaded) await (this._Loading ?? this.run(false));
    const rows: Array<N | MessageRow> = this._Records.map((record) => this.rowOf(record));
    if (this._Error) rows.unshift({ recordKind: 'message', label: tf(this.text().failed, { error: this._Error }), icon: 'error' });
    else if (!rows.length && this._IsConnected()) rows.push({ recordKind: 'message', label: t(this.text().empty), icon: 'info' });
    if (this._Next) rows.push({ recordKind: 'message', label: t('Load more'), icon: 'ellipsis', command: this._MoreCommand });
    return rows;
  }

  public getTreeItem(element: N | MessageRow): vscode.TreeItem {
    if (!isMessage(element)) return this.itemOf(element);
    const item = new vscode.TreeItem(element.label, vscode.TreeItemCollapsibleState.None);
    item.iconPath = new vscode.ThemeIcon(element.icon);
    if (element.command) item.command = { command: element.command, title: element.label };
    return item;
  }

  public dispose(): void {
    this._OnDidChange.dispose();
  }

  /** Loads; `tell` raises the change event, which a view that waits on its first rows does not need. */
  private run(tell: boolean): Promise<void> {
    this._Loading = this.load().finally(() => {
      this._Loading = undefined;
      if (tell) this._OnDidChange.fire(undefined);
    });
    return this._Loading;
  }

  private async load(): Promise<void> {
    do {
      this._Stale = false;
      try {
        const page = await this.read({ maxResults: Math.min(RELOAD_LIMIT, Math.max(RECORD_PAGE, this._Records.length)) });
        this._Records = page.objects ?? [];
        this._Next = page.continuationToken ?? null;
        this._Error = undefined;
      } catch (err) {
        this._Error = describeError(err);
      }
    } while (this._Stale && this._IsConnected());
    this._Loaded = this._IsConnected();
    if (!this._Loaded) {
      this._Records = [];
      this._Next = null;
    }
  }
}

/** True for a row that is no record. */
export function isMessage(element: unknown): element is MessageRow {
  return !!element && typeof element === 'object' && (element as MessageRow).recordKind === 'message';
}
