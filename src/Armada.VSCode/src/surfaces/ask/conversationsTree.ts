/*
 * The Conversations view: your conversations with executives, as on the dashboard's executive page. Pinned conversations come
 * first, then the most recent; each row shows its unread count and age, its summary on hover, and the one open in the
 * chat is marked. Rows open in the chat on click; their menus rename, pin, archive, mark read or unread, summarize
 * and delete (several at once with multi-select). The title bar starts a new conversation, searches, and shows or
 * hides archived conversations.
 */

import * as vscode from 'vscode';
import {
  deleteConversations,
  enumerateConversations,
  markConversationRead,
  markConversationUnread,
  summarizeConversation,
  updateConversation,
} from 'armada-ai-client';
import type { Conversation } from 'armada-ai-client/types/models';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';
import { formatAge } from '../../util/format';
import { titleView } from '../nav/viewTitles';

/** View id (package.json contributes.views.armada). */
export const CONVERSATIONS_VIEW_ID = 'armadaConversations';

/** How many conversations one load lists. */
const PAGE_SIZE = 100;

/** What the view needs from the chat. */
export interface ConversationsChat {
  readonly conversationId: string | null;
  readonly onDidChangeThread: vscode.Event<string | null>;
  openConversation(conversationId: string): Promise<void>;
  newConversation(): Promise<void>;
  threadUpdated(thread: Conversation): void;
  threadsDeleted(ids: string[]): Promise<void>;
}

/** The tree item for a conversation (pure, for tests). */
export function conversationItem(thread: Conversation, openId: string | null, now: Date = new Date()): vscode.TreeItem {
  const item = new vscode.TreeItem(thread.title || t('Conversation'), vscode.TreeItemCollapsibleState.None);
  item.id = `conversation:${thread.id}`;
  const open = thread.id === openId;
  item.iconPath = new vscode.ThemeIcon(open ? 'comment-draft' : thread.pinned ? 'pinned' : thread.archived ? 'archive' : 'comment-discussion');
  const unread = thread.unreadCount ?? 0;
  item.description = [unread ? tf('{{count}} unread', { count: unread }) : '', open ? t('in the chat') : '', t(formatAge(thread.lastMessageUtc ?? thread.createdUtc, now))].filter(Boolean).join(' · ');
  const tooltip = new vscode.MarkdownString(undefined, true);
  tooltip.appendMarkdown(`**${escapeMarkdown(thread.title || t('Conversation'))}**\n\n`);
  if (thread.summaryText) tooltip.appendMarkdown(`${escapeMarkdown(thread.summaryText)}\n\n`);
  tooltip.appendMarkdown([tf('{count, plural, one {# message} other {# messages}}', { count: thread.messageCount ?? 0 }), thread.pinned ? t('pinned') : '', thread.archived ? t('archived') : ''].filter(Boolean).join(' · '));
  item.tooltip = tooltip;
  item.command = { command: 'armada.conversations.open', title: t('Open|verb'), arguments: [thread.id] };
  item.contextValue = [
    'armadaConversation',
    thread.pinned ? 'armadaConversation.pinned' : 'armadaConversation.unpinned',
    thread.archived ? 'armadaConversation.archived' : 'armadaConversation.active',
    unread ? 'armadaConversation.unread' : 'armadaConversation.read',
  ].join(' ');
  return item;
}

function escapeMarkdown(text: string): string {
  return text.replace(/[\\`*_{}[\]()#+\-.!|<>]/g, (c) => `\\${c}`);
}

/** The Conversations tree. */
export class ConversationsTreeProvider implements vscode.TreeDataProvider<Conversation>, vscode.Disposable {
  private readonly _Chat: ConversationsChat;
  private readonly _IsConnected: () => boolean;
  private readonly _OnDidChange = new vscode.EventEmitter<Conversation | undefined>();
  private readonly _Subscriptions: vscode.Disposable[] = [];
  private _Threads: Conversation[] = [];
  private _HasMore = false;
  private _Loading: Promise<void> | undefined;
  private _Loaded = false;
  private _Error: string | undefined;
  private _Search = '';
  private _IncludeArchived = false;

  public readonly onDidChangeTreeData: vscode.Event<Conversation | undefined> = this._OnDidChange.event;

  /**
   * @throws Error when chat is missing.
   */
  public constructor(chat: ConversationsChat, isConnected: () => boolean) {
    if (!chat) throw new Error('chat is required');
    this._Chat = chat;
    this._IsConnected = isConnected;
    this._Subscriptions.push(chat.onDidChangeThread(() => this._OnDidChange.fire(undefined)));
  }

  /** The search text, or empty. */
  public get search(): string {
    return this._Search;
  }

  /** Whether archived conversations are listed. */
  public get includeArchived(): boolean {
    return this._IncludeArchived;
  }

  /** Whether more conversations exist than are listed. */
  public get hasMore(): boolean {
    return this._HasMore;
  }

  /** The last load error, if any. */
  public get error(): string | undefined {
    return this._Error;
  }

  /** The listed conversations. */
  public get threads(): Conversation[] {
    return this._Threads;
  }

  /** Lists conversations matching this text (empty lists all). */
  public async setSearch(search: string): Promise<void> {
    this._Search = search.trim();
    await this.reload();
  }

  /** Lists or hides archived conversations. */
  public async setIncludeArchived(value: boolean): Promise<void> {
    this._IncludeArchived = value;
    await this.reload();
  }

  /** Reloads the list from the Admiral. */
  public reload(): Promise<void> {
    if (!this._IsConnected()) {
      this._Threads = [];
      this._Loaded = false;
      this._OnDidChange.fire(undefined);
      return Promise.resolve();
    }
    if (this._Loading) return this._Loading;
    this._Loading = (async () => {
      try {
        const page = await enumerateConversations({ maxResults: PAGE_SIZE, search: this._Search || undefined, includeArchived: this._IncludeArchived });
        this._Threads = page.objects ?? [];
        this._HasMore = (page.totalRecords ?? this._Threads.length) > this._Threads.length;
        this._Error = undefined;
      } catch (e) {
        this._Error = e instanceof Error ? e.message : String(e);
      } finally {
        this._Loaded = true;
        this._Loading = undefined;
        this._OnDidChange.fire(undefined);
      }
    })();
    return this._Loading;
  }

  /** Replaces one conversation in the list (a live ask.thread event or an edit made here). */
  public upsert(thread: Conversation): void {
    const index = this._Threads.findIndex((t) => t.id === thread.id);
    const hidden = thread.archived && !this._IncludeArchived;
    if (index < 0) {
      if (!hidden) void this.reload();
      return;
    }
    if (hidden) this._Threads.splice(index, 1);
    else this._Threads[index] = { ...this._Threads[index], ...thread };
    this._OnDidChange.fire(undefined);
  }

  /** Removes conversations from the list. */
  public remove(ids: string[]): void {
    this._Threads = this._Threads.filter((t) => !ids.includes(t.id));
    this._OnDidChange.fire(undefined);
  }

  public getChildren(element?: Conversation): Conversation[] {
    if (element || !this._IsConnected()) return [];
    if (!this._Loaded) void this.reload();
    return this._Threads;
  }

  public getTreeItem(thread: Conversation): vscode.TreeItem {
    return conversationItem(thread, this._Chat.conversationId);
  }

  public dispose(): void {
    for (const s of this._Subscriptions) s.dispose();
    this._OnDidChange.dispose();
  }
}

/** The view, its title-bar state and the conversation commands. onMissedEvents says that events may have been missed, so the list is read again. */
export function registerConversations(chat: ConversationsChat, isConnected: () => boolean, onConnectionChange: vscode.Event<unknown>, onThreadEvent: (listener: (thread: Conversation | null, conversationId: string) => void) => vscode.Disposable, onMissedEvents: (listener: () => void) => vscode.Disposable): vscode.Disposable[] {
  const tree = new ConversationsTreeProvider(chat, isConnected);
  const view = titleView(CONVERSATIONS_VIEW_ID, vscode.window.createTreeView(CONVERSATIONS_VIEW_ID, { treeDataProvider: tree, canSelectMany: true }));
  const updateView = (): void => {
    view.description = tree.search ? `"${tree.search}"` : tree.includeArchived ? t('with archived') : undefined;
    view.message = tree.error
      ? tf('Could not load conversations: {{error}}', { error: tree.error })
      : tree.hasMore ? tf('Showing the {{count}} most recent. Search to find older conversations.', { count: tree.threads.length }) : tree.search && !tree.threads.length ? tf('No conversations match "{{search}}".', { search: tree.search }) : undefined;
    void vscode.commands.executeCommand('setContext', 'armada.conversations.filtered', !!tree.search);
    void vscode.commands.executeCommand('setContext', 'armada.conversations.archived', tree.includeArchived);
  };
  const disposables: vscode.Disposable[] = [tree, view, tree.onDidChangeTreeData(updateView), onMissedEvents(() => tree.reload())];
  updateView();

  // The selected rows when a menu command runs on a multi-selection, else the row it ran on.
  const targets = (item: unknown, selected: unknown): Conversation[] => {
    if (Array.isArray(selected) && selected.length) return selected as Conversation[];
    if (item && typeof item === 'object' && typeof (item as Conversation).id === 'string') return [item as Conversation];
    return view.selection.length ? [...view.selection] : [];
  };
  const run = async (label: string, work: () => Promise<void>): Promise<void> => {
    try {
      await work();
    } catch (e) {
      void vscode.window.showErrorMessage(`Armada: ${label} ${describeError(e)}`);
    }
  };
  const update = async (thread: Conversation, patch: Parameters<typeof updateConversation>[1]): Promise<void> => {
    const updated = { ...thread, ...patch, ...(await updateConversation(thread.id, patch)) } as Conversation;
    tree.upsert(updated);
    chat.threadUpdated(updated);
  };
  const register = (id: string, handler: (...args: unknown[]) => unknown): void => {
    disposables.push(vscode.commands.registerCommand(id, handler));
  };

  register('armada.conversations.open', async (arg) => {
    const id = typeof arg === 'string' ? arg : (arg as Conversation | undefined)?.id;
    if (!id) return;
    await chat.openConversation(id);
    const thread = tree.threads.find((t) => t.id === id);
    if (thread?.unreadCount) tree.upsert({ ...thread, unreadCount: 0 });
  });
  register('armada.conversations.new', () => chat.newConversation());
  register('armada.conversations.refresh', () => tree.reload());
  register('armada.conversations.search', async () => {
    const search = await vscode.window.showInputBox({ title: t('Search conversations'), prompt: t('Titles, summaries and messages (empty lists every conversation)'), value: tree.search });
    if (search !== undefined) await tree.setSearch(search);
  });
  register('armada.conversations.clearSearch', () => tree.setSearch(''));
  register('armada.conversations.showArchived', () => tree.setIncludeArchived(true));
  register('armada.conversations.hideArchived', () => tree.setIncludeArchived(false));
  register('armada.conversations.rename', (item) => run(t('The conversation could not be renamed.'), async () => {
    const thread = targets(item, undefined)[0];
    if (!thread) return;
    const title = await vscode.window.showInputBox({ title: t('Rename conversation'), value: thread.title || '', validateInput: (v) => (v.trim() ? undefined : t('Enter a title')) });
    if (title !== undefined) await update(thread, { title: title.trim() });
  }));
  for (const [id, patch] of [
    ['armada.conversations.pin', { pinned: true }],
    ['armada.conversations.unpin', { pinned: false }],
    ['armada.conversations.archive', { archived: true }],
    ['armada.conversations.unarchive', { archived: false }],
  ] as Array<[string, Parameters<typeof updateConversation>[1]]>) {
    register(id, (item, selected) => run(t('The conversation could not be changed.'), async () => {
      for (const thread of targets(item, selected)) await update(thread, patch);
    }));
  }
  register('armada.conversations.markRead', (item, selected) => run(t('The conversation could not be marked as read.'), async () => {
    for (const thread of targets(item, selected)) {
      await markConversationRead(thread.id);
      tree.upsert({ ...thread, unreadCount: 0 });
    }
  }));
  register('armada.conversations.markUnread', (item, selected) => run(t('The conversation could not be marked as unread.'), async () => {
    for (const thread of targets(item, selected)) tree.upsert({ ...thread, ...(await markConversationUnread(thread.id)) });
  }));
  register('armada.conversations.summarize', (item) => run(t('The conversation could not be summarized.'), async () => {
    const thread = targets(item, undefined)[0];
    if (!thread) return;
    await summarizeConversation(thread.id);
    void vscode.window.showInformationMessage(`Armada: ${tf('Summarizing "{{title}}". Hover over it in Conversations to read the summary.', { title: thread.title || t('Conversation') })}`);
  }));
  register('armada.conversations.delete', (item, selected) => run(t('The conversation could not be deleted.'), async () => {
    const threads = targets(item, selected);
    if (!threads.length) return;
    const question = threads.length === 1
      ? tf('Delete the conversation "{{title}}"? This cannot be undone.', { title: threads[0].title || t('Conversation') })
      : tf('Delete {{count}} conversations? This cannot be undone.', { count: threads.length });
    const button = t('Delete');
    if ((await vscode.window.showWarningMessage(question, { modal: true }, button)) !== button) return;
    const ids = threads.map((thread) => thread.id);
    await deleteConversations(ids);
    tree.remove(ids);
    await chat.threadsDeleted(ids);
  }));

  disposables.push(onConnectionChange(() => void tree.reload()));
  // A finished turn changes the conversation's last message, unread count and order: reload, at most twice a second.
  let reloadTimer: ReturnType<typeof setTimeout> | undefined;
  disposables.push({ dispose: () => reloadTimer && clearTimeout(reloadTimer) });
  disposables.push(onThreadEvent((thread) => {
    if (thread) {
      tree.upsert(thread);
      return;
    }
    if (reloadTimer) return;
    reloadTimer = setTimeout(() => {
      reloadTimer = undefined;
      void tree.reload();
    }, 500);
  }));
  return disposables;
}
