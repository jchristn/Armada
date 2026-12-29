/*
 * The rows of the Conversations view: conversations, folders, one row per executive when several have conversations or
 * folders, and the rows for "more" and "nothing here".
 */

import * as vscode from 'vscode';
import type { Conversation, ConversationFolder } from 'armada-ai-client/types/models';
import { MAX_FOLDER_DEPTH } from '@dashboard/lib/conversationFolders';
import { t, tf } from '../../i18n';
import { formatAge } from '../../util/format';

/** A row of the Conversations view. */
export type ConversationsNode =
  | { kind: 'executive'; id: string; name: string; unread: number }
  | { kind: 'folder'; folder: ConversationFolder }
  | { kind: 'conversation'; conversation: Conversation; folderId: string | null }
  /** Reads the next page of a folder, or of the conversations outside folders. */
  | { kind: 'more'; folderId: string | null }
  | { kind: 'empty'; folderId: string };

/** The rows among a command's arguments: the selection when there is one, else the row it ran on. */
export function nodesOf(item: unknown, selected?: unknown): ConversationsNode[] {
  return (Array.isArray(selected) && selected.length ? selected : [item]).filter(isNode);
}

function isNode(value: unknown): value is ConversationsNode {
  return !!value && typeof value === 'object' && typeof (value as ConversationsNode).kind === 'string';
}

/** The conversations among rows; folders and executives are left out. */
export function conversationsOf(nodes: readonly ConversationsNode[]): Conversation[] {
  return nodes.flatMap((node) => (node.kind === 'conversation' ? [node.conversation] : []));
}

/** The folders among rows. */
export function foldersOf(nodes: readonly ConversationsNode[]): ConversationFolder[] {
  return nodes.flatMap((node) => (node.kind === 'folder' ? [node.folder] : []));
}

/** The tree item for a conversation. `path` is the folder it is in, shown in search results. */
export function conversationItem(thread: Conversation, openId: string | null, now: Date = new Date(), filed = false, path = ''): vscode.TreeItem {
  const item = new vscode.TreeItem(thread.title || t('Conversation'), vscode.TreeItemCollapsibleState.None);
  item.id = `conversation:${thread.id}`;
  const open = thread.id === openId;
  item.iconPath = new vscode.ThemeIcon(open ? 'comment-draft' : thread.pinned ? 'pinned' : thread.archived ? 'archive' : 'comment-discussion');
  const unread = thread.unreadCount ?? 0;
  item.description = [path, unreadText(unread), open ? t('in the chat') : '', t(formatAge(thread.lastMessageUtc ?? thread.createdUtc, now))].filter(Boolean).join(' · ');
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
    ...(filed ? ['armadaConversation.filed'] : []),
  ].join(' ');
  return item;
}

/**
 * The tree item for a folder, with the conversations and unread messages of its whole branch. VS Code keeps the open or closed
 * state of an id it knows, so `generation` makes a new id when the state changed somewhere else.
 */
export function folderItem(folder: ConversationFolder, generation: number, holdsOpen = false): vscode.TreeItem {
  const item = new vscode.TreeItem(folder.name, folder.collapsed ? vscode.TreeItemCollapsibleState.Collapsed : vscode.TreeItemCollapsibleState.Expanded);
  item.id = `folder:${folder.id}:${generation}`;
  item.iconPath = new vscode.ThemeIcon('folder');
  const unread = unreadText(folder.totalUnread);
  item.description = [String(folder.totalConversations), unread, holdsOpen ? t('in the chat') : ''].filter(Boolean).join(' · ');
  item.tooltip = folder.name;
  item.accessibilityInformation = { label: [tf('Folder {{name}}, {{count}} conversations', { name: folder.name, count: folder.totalConversations }), unread].filter(Boolean).join(', ') };
  item.contextValue = ['armadaFolder', ...(folder.parentFolderId ? ['armadaFolder.nested'] : []), ...(folder.depth < MAX_FOLDER_DEPTH ? ['armadaFolder.nestable'] : [])].join(' ');
  return item;
}

/** The tree item for the other kinds of row. */
export function plainItem(node: Extract<ConversationsNode, { kind: 'executive' | 'more' | 'empty' }>): vscode.TreeItem {
  if (node.kind === 'executive') {
    const item = new vscode.TreeItem(node.name, vscode.TreeItemCollapsibleState.Expanded);
    item.id = `executive:${node.id}`;
    item.iconPath = new vscode.ThemeIcon('account');
    item.description = unreadText(node.unread);
    item.contextValue = 'armadaConversationExecutive';
    return item;
  }
  const more = node.kind === 'more';
  const item = new vscode.TreeItem(t(more ? 'Load more' : 'This folder is empty.'), vscode.TreeItemCollapsibleState.None);
  item.id = `${node.kind}:${node.folderId ?? ''}`;
  if (more) {
    item.iconPath = new vscode.ThemeIcon('ellipsis');
    item.command = { command: 'armada.conversations.loadMore', title: t('Load more'), arguments: [node] };
  }
  return item;
}

function unreadText(count: number): string {
  return count ? tf('{{count}} unread', { count }) : '';
}

function escapeMarkdown(text: string): string {
  return text.replace(/[\\`*_{}[\]()#+\-.!|<>]/g, (c) => `\\${c}`);
}
