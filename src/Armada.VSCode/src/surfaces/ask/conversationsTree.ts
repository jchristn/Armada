/*
 * The Conversations view: your conversations with executives, as on the dashboard's executive page. Folders come first, then
 * the conversations outside them: pinned, then the most recent. With conversations or folders of several executives, each
 * executive has a row of its own. Rows open in the chat on click; their menus rename, pin, archive, mark read or unread,
 * summarize and delete (several at once with multi-select). The title bar starts a new conversation, searches, and shows or
 * hides archived conversations. The folder commands are in folderCommands.ts, dragging in conversationsDrag.ts.
 */

import * as vscode from 'vscode';
import {
  deleteConversations,
  markConversationRead,
  markConversationUnread,
  summarizeConversation,
  updateConversation,
} from 'armada-ai-client';
import type { Conversation, ConversationFolder } from 'armada-ai-client/types/models';
import { childFolders, filedIn, findConversation, folderPath, visibleFolderOf } from '@dashboard/lib/conversationFolders';
import { t, tf } from '../../i18n';
import { titleView } from '../nav/viewTitles';
import { attempt, FAILED } from './conversationMoves';
import { conversationItem, conversationsOf, ConversationsNode, folderItem, nodesOf, plainItem } from './conversationNodes';
import { ConversationsDragController } from './conversationsDrag';
import { ConversationsStore } from './conversationsStore';
import { registerFolderCommands } from './folderCommands';

/** View id (package.json contributes.views.armada). */
export const CONVERSATIONS_VIEW_ID = 'armadaConversations';

/** What the view needs from the chat. */
export interface ConversationsChat {
  readonly conversationId: string | null;
  readonly onDidChangeThread: vscode.Event<string | null>;
  /** `questionSetId`: show the card of these questions. */
  openConversation(conversationId: string, questionSetId?: string | null): Promise<void>;
  newConversation(): Promise<void>;
  threadUpdated(thread: Conversation): void;
  threadsDeleted(ids: string[]): Promise<void>;
}

/** The Conversations tree: the rows of what the store has read. */
export class ConversationsTreeProvider implements vscode.TreeDataProvider<ConversationsNode>, vscode.Disposable {
  private readonly _Chat: ConversationsChat;
  private readonly _Store: ConversationsStore;
  private readonly _OnDidChange = new vscode.EventEmitter<ConversationsNode | undefined>();
  private readonly _Subscriptions: vscode.Disposable[] = [];
  /** The open or closed state VS Code shows for each folder, and how often another one replaced it. */
  private readonly _Shown = new Map<string, { collapsed: boolean; generation: number }>();

  public readonly onDidChangeTreeData: vscode.Event<ConversationsNode | undefined> = this._OnDidChange.event;

  /**
   * @throws Error when chat or store is missing.
   */
  public constructor(chat: ConversationsChat, store: ConversationsStore) {
    if (!chat) throw new Error('chat is required');
    if (!store) throw new Error('store is required');
    this._Chat = chat;
    this._Store = store;
    this._Subscriptions.push(chat.onDidChangeThread(() => this._OnDidChange.fire(undefined)), store.onDidChange(() => this._OnDidChange.fire(undefined)));
  }

  /** Saves that the person opened or closed a folder in the tree. */
  public async toggled(node: ConversationsNode, collapsed: boolean): Promise<void> {
    if (node.kind !== 'folder') return;
    const shown = this._Shown.get(node.folder.id);
    if (shown) shown.collapsed = collapsed;
    await attempt(t(FAILED.folder), () => this._Store.setCollapsed(node.folder.id, collapsed, true));
  }

  public async getChildren(element?: ConversationsNode): Promise<ConversationsNode[]> {
    const store = this._Store;
    if (!store.connected) return [];
    if (!element) {
      store.loadOnce();
      const executives = store.hasFolders && !store.search ? store.executives : [];
      if (executives.length < 2) return this.rows(null, null);
      const more: ConversationsNode[] = store.top.next ? [{ kind: 'more', folderId: null }] : [];
      return [...executives.map(({ id, name }): ConversationsNode => ({ kind: 'executive', id, name, unread: this.unread(id) })), ...more];
    }
    if (element.kind === 'executive') return this.rows(null, element.id);
    if (element.kind !== 'folder') return [];
    if (!store.list.parts[element.folder.id]) await store.readFolder(element.folder.id);
    return this.rows(element.folder.id, null);
  }

  public getTreeItem(node: ConversationsNode): vscode.TreeItem {
    const { list, search } = this._Store;
    if (node.kind === 'conversation') return conversationItem(node.conversation, this._Chat.conversationId, undefined, !!node.folderId, search ? folderPath(list.folders, node.folderId) : '');
    if (node.kind !== 'folder') return plainItem(node);
    const { id, collapsed } = node.folder;
    const shown = this._Shown.get(id) ?? { collapsed, generation: 0 };
    if (shown.collapsed !== collapsed) shown.generation++;
    shown.collapsed = collapsed;
    this._Shown.set(id, shown);
    const open = this._Chat.conversationId ? findConversation(list, this._Chat.conversationId) : null;
    return folderItem(node.folder, shown.generation, visibleFolderOf(list.folders, open?.folderId)?.id === id);
  }

  public dispose(): void {
    for (const s of this._Subscriptions) s.dispose();
    this._OnDidChange.dispose();
  }

  /** The folders and conversations directly in a folder, or at the top; `employeeId` narrows the top to one executive. */
  private rows(folderId: string | null, employeeId: string | null): ConversationsNode[] {
    const store = this._Store;
    const mine = (x: Conversation | ConversationFolder): boolean => !employeeId || x.employeeId === employeeId;
    const folders = store.search ? [] : childFolders(store.list.folders, folderId).filter(mine);
    const part = folderId ? store.list.parts[folderId] : store.top;
    const conversations = (part?.items ?? []).filter(mine);
    const rows: ConversationsNode[] = [
      ...folders.map((folder): ConversationsNode => ({ kind: 'folder', folder })),
      ...conversations.map((conversation): ConversationsNode => ({ kind: 'conversation', conversation, folderId: filedIn(store.list, conversation) })),
    ];
    // Several executives share one "Load more" below them; without folders the view says how many it shows.
    if (part?.next && !employeeId && store.hasFolders) rows.push({ kind: 'more', folderId });
    if (folderId && part && !rows.length) rows.push({ kind: 'empty', folderId });
    return rows;
  }

  private unread(employeeId: string): number {
    const { list, top } = this._Store;
    return childFolders(list.folders, null).filter((f) => f.employeeId === employeeId).reduce((sum, f) => sum + f.totalUnread, 0)
      + top.items.filter((c) => c.employeeId === employeeId).reduce((sum, c) => sum + (c.unreadCount ?? 0), 0);
  }
}

/** The view, its title-bar state and the conversation commands. onMissedEvents says that events may have been missed, so the list is read again. */
export function registerConversations(chat: ConversationsChat, isConnected: () => boolean, onConnectionChange: vscode.Event<unknown>, onThreadEvent: (listener: (thread: Conversation | null, conversationId: string) => void) => vscode.Disposable, onMissedEvents: (listener: () => void) => vscode.Disposable): vscode.Disposable[] {
  const store = new ConversationsStore(isConnected);
  const tree = new ConversationsTreeProvider(chat, store);
  const view = titleView(CONVERSATIONS_VIEW_ID, vscode.window.createTreeView(CONVERSATIONS_VIEW_ID, { treeDataProvider: tree, canSelectMany: true, dragAndDropController: new ConversationsDragController(store) }));
  const updateView = (): void => {
    const { search, top } = store;
    view.description = search ? `"${search}"` : store.includeArchived ? t('with archived') : undefined;
    view.message = store.error
      ? tf('Could not load conversations: {{error}}', { error: store.error })
      : top.next && !store.hasFolders ? tf('Showing the {{count}} most recent. Search to find older conversations.', { count: top.items.length }) : search && !top.items.length ? tf('No conversations match "{{search}}".', { search }) : undefined;
    void vscode.commands.executeCommand('setContext', 'armada.conversations.filtered', !!search);
    void vscode.commands.executeCommand('setContext', 'armada.conversations.archived', store.includeArchived);
    void vscode.commands.executeCommand('setContext', 'armada.conversations.folders', store.hasFolders);
  };
  const disposables: vscode.Disposable[] = [
    store, tree, view, store.onDidChange(updateView), store.onDidFail(updateView), onMissedEvents(() => store.reload()),
    view.onDidExpandElement((e) => tree.toggled(e.element, false)), view.onDidCollapseElement((e) => tree.toggled(e.element, true)),
  ];
  updateView();

  // The selected rows when a menu command runs on a multi-selection, else the row it ran on. Only conversations count.
  const targets = (item: unknown, selected: unknown): Conversation[] => {
    const nodes = nodesOf(item, selected);
    return conversationsOf(nodes.length ? nodes : view.selection);
  };
  const update = async (thread: Conversation, patch: Parameters<typeof updateConversation>[1]): Promise<void> => {
    const updated = { ...thread, ...patch, ...(await updateConversation(thread.id, patch)) } as Conversation;
    store.upsert(updated);
    chat.threadUpdated(updated);
  };
  const register = (id: string, handler: (...args: unknown[]) => unknown): void => {
    disposables.push(vscode.commands.registerCommand(id, handler));
  };

  register('armada.conversations.open', async (arg, question) => {
    const id = typeof arg === 'string' ? arg : conversationsOf(nodesOf(arg))[0]?.id;
    if (!id) return;
    await chat.openConversation(id, typeof arg === 'string' && typeof question === 'string' ? question : null);
    const thread = findConversation(store.list, id);
    if (thread?.unreadCount) store.upsert({ ...thread, unreadCount: 0 });
  });
  register('armada.conversations.new', () => chat.newConversation());
  register('armada.conversations.refresh', () => store.reload());
  register('armada.conversations.search', async () => {
    const search = await vscode.window.showInputBox({ title: t('Search conversations'), prompt: t('Titles, summaries and messages (empty lists every conversation)'), value: store.search });
    if (search !== undefined) await store.setSearch(search);
  });
  register('armada.conversations.clearSearch', () => store.setSearch(''));
  register('armada.conversations.showArchived', () => store.setIncludeArchived(true));
  register('armada.conversations.hideArchived', () => store.setIncludeArchived(false));
  register('armada.conversations.rename', (item) => attempt(t('The conversation could not be renamed.'), async () => {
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
    register(id, (item, selected) => attempt(t('The conversation could not be changed.'), async () => {
      for (const thread of targets(item, selected)) await update(thread, patch);
    }));
  }
  register('armada.conversations.markRead', (item, selected) => attempt(t('The conversation could not be marked as read.'), async () => {
    for (const thread of targets(item, selected)) {
      await markConversationRead(thread.id);
      store.upsert({ ...thread, unreadCount: 0 });
    }
  }));
  register('armada.conversations.markUnread', (item, selected) => attempt(t('The conversation could not be marked as unread.'), async () => {
    for (const thread of targets(item, selected)) store.upsert({ ...thread, ...(await markConversationUnread(thread.id)) });
  }));
  register('armada.conversations.summarize', (item) => attempt(t('The conversation could not be summarized.'), async () => {
    const thread = targets(item, undefined)[0];
    if (!thread) return;
    await summarizeConversation(thread.id);
    void vscode.window.showInformationMessage(`Armada: ${tf('Summarizing "{{title}}". Hover over it in Conversations to read the summary.', { title: thread.title || t('Conversation') })}`);
  }));
  register('armada.conversations.delete', (item, selected) => attempt(t('The conversation could not be deleted.'), async () => {
    const threads = targets(item, selected);
    if (!threads.length) return;
    const question = threads.length === 1
      ? tf('Delete the conversation "{{title}}"? This cannot be undone.', { title: threads[0].title || t('Conversation') })
      : tf('Delete {{count}} conversations? This cannot be undone.', { count: threads.length });
    const button = t('Delete');
    if ((await vscode.window.showWarningMessage(question, { modal: true }, button)) !== button) return;
    const ids = threads.map((thread) => thread.id);
    await deleteConversations(ids);
    store.remove(ids);
    await chat.threadsDeleted(ids);
  }));

  disposables.push(...registerFolderCommands(store, chat, () => view.selection));

  disposables.push(onConnectionChange(() => void store.reconnect()));
  // A finished turn changes the conversation's last message, unread count and order, and a change of the folders shifts rows
  // that no event names: the list is read again, once for a burst of events.
  disposables.push(onThreadEvent((thread) => (thread ? store.upsert(thread) : store.reloadSoon())));
  return disposables;
}
