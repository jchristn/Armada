/*
 * What the Conversations view has read: the folders, the conversations outside them, and those of each folder that was opened.
 * A change is shown at once and taken back when the Admiral refuses it. An Admiral older than folders gives one flat list.
 */

import * as vscode from 'vscode';
import { enumerateConversationFolders, enumerateConversations, getExecutive, moveConversations, updateConversationFolder } from 'armada-ai-client';
import { fetchAllPages, MAX_PAGE_SIZE } from 'armada-ai-client/paging';
import type { Conversation, ConversationFolder, ConversationQuery } from 'armada-ai-client/types/models';
import {
  applyConversation, applyFolderMove, ConversationPart, EMPTY_FOLDER_LIST, findConversation, findFolder, folderChain, FolderList, FolderMove,
  isWithoutFolders, removeConversations, UNFILED,
} from '@dashboard/lib/conversationFolders';
import { t } from '../../i18n';
import { hasStatus } from '../../transport/errors';

/** How many conversations one load lists, and how many more "Load more" adds. */
const PAGE_SIZE = 100;

/** How long to wait for further events before the list is read again. */
const RELOAD_DELAY_MS = 300;

/** The key of the search results in the list's parts; never a folder id. */
export const FOUND = 'search';

export class ConversationsStore implements vscode.Disposable {
  private readonly _IsConnected: () => boolean;
  private readonly _OnDidChange = new vscode.EventEmitter<void>();
  private readonly _OnDidFail = new vscode.EventEmitter<void>();
  private readonly _Names = new Map<string, string>();
  private readonly _Reading = new Map<string, Promise<void>>();
  private _List: FolderList = EMPTY_FOLDER_LIST;
  /** Whether the Admiral has folders; undefined until it was asked. */
  private _HasFolders: boolean | undefined;
  private _Search = '';
  private _IncludeArchived = false;
  private _Loaded = false;
  private _Loading: Promise<void> | undefined;
  private _Again = false;
  private _Error: string | undefined;
  private _Timer: ReturnType<typeof setTimeout> | undefined;
  /** Changes that wait for the Admiral. What is read meanwhile may be the state before them. */
  private _Changes = 0;
  /** Grows with every change, so a read that began before one is not used. */
  private _Version = 0;
  /** The same, for changes to which conversations a part lists. */
  private _MoveVersion = 0;

  /** The rows changed. */
  public readonly onDidChange: vscode.Event<void> = this._OnDidChange.event;
  /** A folder could not be read (see error); the rows are as they were. */
  public readonly onDidFail: vscode.Event<void> = this._OnDidFail.event;

  public constructor(isConnected: () => boolean) {
    this._IsConnected = isConnected;
  }

  public get list(): FolderList {
    return this._List;
  }

  public get hasFolders(): boolean {
    return this._HasFolders === true && this._IsConnected();
  }

  public get connected(): boolean {
    return this._IsConnected();
  }

  public get search(): string {
    return this._Search;
  }

  public get includeArchived(): boolean {
    return this._IncludeArchived;
  }

  public get error(): string | undefined {
    return this._Error;
  }

  /** The conversations at the top: the search results, those outside folders, or all of them without folders. */
  public get top(): ConversationPart {
    return this._List.parts[this._Search ? FOUND : UNFILED] ?? { items: [], next: null };
  }

  /** The executives with folders or listed conversations, by name. */
  public get executives(): Array<{ id: string; name: string }> {
    return executiveIds(this._List).map((id) => ({ id, name: this._Names.get(id) ?? t('Executive') })).sort((a, b) => a.name.localeCompare(b.name));
  }

  public async setSearch(search: string): Promise<void> {
    this._Search = search.trim();
    this._MoveVersion++;
    await this.reload();
  }

  public async setIncludeArchived(value: boolean): Promise<void> {
    this._IncludeArchived = value;
    this._MoveVersion++;
    await this.reload();
  }

  /** Forgets whether the Admiral has folders and reads the list: it may be another Admiral now. */
  public reconnect(): Promise<void> {
    this._HasFolders = undefined;
    this._Version++;
    return this.reload();
  }

  /** Reads the list the first time a row is asked for. */
  public loadOnce(): void {
    if (!this._Loaded && !this._Loading) void this.reload();
  }

  /** Reads the list again. A call during a read makes it read once more. */
  public reload(): Promise<void> {
    if (!this._IsConnected()) {
      this._List = EMPTY_FOLDER_LIST;
      this._Loaded = false;
      this._OnDidChange.fire();
      return Promise.resolve();
    }
    this._Again = true;
    this._Loading ??= this.readUntilCurrent();
    return this._Loading;
  }

  /** Reads the list again soon, once for a burst of events. */
  public reloadSoon(): void {
    this._Timer ??= setTimeout(() => {
      this._Timer = undefined;
      void this.reload();
    }, RELOAD_DELAY_MS);
  }

  /** Reads the conversations of a folder that was opened. */
  public readFolder(folderId: string): Promise<void> {
    let reading = this._Reading.get(folderId);
    if (!reading) {
      reading = this.fill(folderId, PAGE_SIZE).finally(() => this._Reading.delete(folderId));
      this._Reading.set(folderId, reading);
    }
    return reading;
  }

  /** Reads the next page of a folder, or with null of the conversations at the top. */
  public async loadMore(folderId: string | null): Promise<void> {
    const key = folderId ?? (this._Search ? FOUND : UNFILED);
    await this.fill(key, (this._List.parts[key]?.items.length ?? 0) + PAGE_SIZE);
    await this.readNames(this._List);
    this._OnDidChange.fire();
  }

  /** Shows a change of a conversation at once; the counts of the folders follow with the next read. */
  public upsert(thread: Conversation): void {
    if (findConversation(this._List, thread.id)) {
      const parts = this._List.parts;
      this._List = this._Search
        ? { ...this._List, parts: { ...parts, [FOUND]: { ...this.top, items: this.top.items.filter((c) => c.id !== thread.id || !thread.archived || this._IncludeArchived).map((c) => (c.id === thread.id ? { ...c, ...thread } : c)) } } }
        : applyConversation(this._List, thread, { includeArchived: this._IncludeArchived });
      this._OnDidChange.fire();
    }
    this.reloadSoon();
  }

  public remove(ids: string[]): void {
    this._List = removeConversations(this._List, ids);
    this._OnDidChange.fire();
    this.reloadSoon();
  }

  /**
   * Shows a move and asks the Admiral for it.
   * @throws ApiError when it is refused; the list is then back as it was.
   */
  public async move(move: FolderMove): Promise<void> {
    const next = applyFolderMove(this._List, move);
    // A search result stays where it is; only its path changes.
    const found = this._List.parts[FOUND];
    if (found && move.kind === 'conversations') {
      const { conversationIds, folderId } = move.request;
      next.parts[FOUND] = { ...found, items: found.items.map((c) => (conversationIds.includes(c.id) ? { ...c, folderId } : c)) };
    }
    this._MoveVersion++;
    try {
      await this.change(next, () => (move.kind === 'folder' ? updateConversationFolder(move.id, move.request) : moveConversations(move.request)));
    } finally {
      this._MoveVersion++;
    }
  }

  /**
   * Saves that a folder is open or closed. `shown` says that the tree shows it already.
   * @throws ApiError when it is refused; the folder is then back as it was.
   */
  public async setCollapsed(folderId: string, collapsed: boolean, shown = false): Promise<void> {
    if ((findFolder(this._List.folders, folderId)?.collapsed ?? collapsed) === collapsed) return;
    const next = { ...this._List, folders: this._List.folders.map((f) => (f.id === folderId ? { ...f, collapsed } : f)) };
    await this.change(next, () => updateConversationFolder(folderId, { collapsed }), shown);
  }

  public dispose(): void {
    if (this._Timer) clearTimeout(this._Timer);
    this._OnDidChange.dispose();
    this._OnDidFail.dispose();
  }

  private async change(next: FolderList, request: () => Promise<unknown>, shown = false): Promise<void> {
    const before = this._List;
    this._List = next;
    this._Version++;
    this._Changes++;
    if (!shown) this._OnDidChange.fire();
    try {
      await request();
    } catch (e) {
      // With something else changed meanwhile, the read below is what puts it right.
      if (this._List === next) this._List = before;
      this._OnDidChange.fire();
      throw e;
    } finally {
      this._Version++;
      this._Changes--;
      void this.reload();
    }
  }

  private async readUntilCurrent(): Promise<void> {
    while (this._Again && this._IsConnected()) {
      this._Again = false;
      const version = this._Version;
      try {
        const list = await this.read();
        await this.readNames(list);
        if (version !== this._Version) this._Again = true;
        else if (!this._Changes) {
          this._List = list;
          this._Error = undefined;
        }
      } catch (e) {
        this._Error = e instanceof Error ? e.message : String(e);
      }
    }
    this._Loaded = this._IsConnected();
    this._Loading = undefined;
    this._OnDidChange.fire();
  }

  private async read(): Promise<FolderList> {
    const folders = await this.readFolders();
    const old = this._List.parts;
    const top = this._Search ? FOUND : UNFILED;
    const keys = [top];
    if (!this._Search) {
      for (const key of Object.keys(old)) {
        const chain = folderChain(folders, key);
        if (chain.length && chain.every((f) => !f.collapsed)) keys.push(key);
      }
    }
    const read = await Promise.all(keys.map((key) => this.readPart(key, Math.max(PAGE_SIZE, old[key]?.items.length ?? 0)).catch((e: unknown) => {
      // A folder that was deleted since the folders were read.
      if (key !== top && hasStatus(e, 404)) return null;
      throw e;
    })));
    return { folders, parts: Object.fromEntries(keys.flatMap((key, i) => (read[i] ? [[key, read[i]]] : []))) };
  }

  private async readFolders(): Promise<ConversationFolder[]> {
    if (this._HasFolders === false) return [];
    try {
      const folders = (await fetchAllPages((page) => enumerateConversationFolders(page))).objects ?? [];
      this._HasFolders = true;
      return folders;
    } catch (e) {
      if (!isWithoutFolders(e)) throw e;
      this._HasFolders = false;
      return [];
    }
  }

  /** The first `count` conversations of a folder, of the search, or of those at the top. */
  private async readPart(key: string, count: number): Promise<ConversationPart> {
    const where: ConversationQuery = key === FOUND ? { search: this._Search } : key !== UNFILED ? { folderId: key } : this._HasFolders ? { unfiled: true } : {};
    const items = new Map<string, Conversation>();
    let next: string | null = null;
    do {
      const page: Awaited<ReturnType<typeof enumerateConversations>> = await enumerateConversations({
        ...where, includeArchived: this._IncludeArchived, maxResults: Math.min(count - items.size, MAX_PAGE_SIZE), continuationToken: next,
      });
      for (const conversation of page.objects ?? []) items.set(conversation.id, conversation);
      next = page.objects?.length ? page.continuationToken ?? null : null;
    } while (next && items.size < count);
    return { items: [...items.values()], next };
  }

  private async fill(key: string, count: number): Promise<void> {
    try {
      let part: ConversationPart;
      let version: number;
      do {
        version = this._MoveVersion;
        part = await this.readPart(key, count);
      } while (version !== this._MoveVersion);
      this._List = { ...this._List, parts: { ...this._List.parts, [key]: part } };
    } catch (e) {
      this._Error = e instanceof Error ? e.message : String(e);
      this._OnDidFail.fire();
    }
  }

  /** Reads the names of the executives, which are only shown when there are several. */
  private async readNames(list: FolderList): Promise<void> {
    const ids = executiveIds(list);
    if (ids.length < 2) return;
    await Promise.all(ids.filter((id) => !this._Names.has(id)).map(async (id) => {
      try {
        this._Names.set(id, (await getExecutive(id)).name);
      } catch {
        /* it stands there without its name, and is asked for again with the next read */
      }
    }));
  }
}

function executiveIds(list: FolderList): string[] {
  const listed = [...list.folders, ...(list.parts[UNFILED]?.items ?? [])];
  return [...new Set(listed.flatMap((x) => (x.employeeId ? [x.employeeId] : [])))];
}
