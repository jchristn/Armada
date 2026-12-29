/*
 * Moving rows of the Conversations view: what a selection means when it is dropped somewhere, one request after the other,
 * and what to say when a move is not possible. The rules are the dashboard's (@dashboard/lib/conversationFolders).
 */

import * as vscode from 'vscode';
import { buildFolderRows, DragItem, DropRefusal, DropTarget, filedIn, findConversation, findFolder, FolderList, FolderMove, isWithinFolder, planDrop } from '@dashboard/lib/conversationFolders';
import { keys, t } from '../../i18n';
import { describeError } from '../../transport/errors';
import type { ConversationsNode } from './conversationNodes';
import type { ConversationsStore } from './conversationsStore';

/** Why a move is refused. */
export const REFUSAL_TEXT = keys({
  'own-branch': 'A folder cannot go into itself or into a folder inside it.',
  'too-deep': 'Folders go at most five levels deep.',
  'other-executive': 'These conversations are with another executive.',
});

/** What failed, before the reason. */
export const FAILED = keys({
  folder: 'The folder could not be saved.',
  conversations: 'The conversations could not be moved.',
  delete: 'The folder could not be deleted.',
});

/** Runs work and says why it failed. Resolves false then. */
export async function attempt(label: string, work: () => Promise<unknown>): Promise<boolean> {
  try {
    await work();
    return true;
  } catch (e) {
    void vscode.window.showErrorMessage(`Armada: ${label} ${describeError(e)}`);
    return false;
  }
}

/** Says why a move is refused; nothing when it only would change nothing. */
export function sayRefused(refusals: Iterable<DropRefusal>): void {
  const texts = [...new Set(refusals)].flatMap((refusal) => (refusal === 'nothing' ? [] : [t(REFUSAL_TEXT[refusal])]));
  if (texts.length) void vscode.window.showWarningMessage(`Armada: ${texts.join(' ')}`);
}

/**
 * What to move for a selection, in the order of the screen: each folder on its own, then the conversations together. A row
 * inside a selected folder goes with that folder.
 */
export function dragItems(list: FolderList, nodes: readonly ConversationsNode[]): DragItem[] {
  const folders = nodes.flatMap((node) => (node.kind === 'folder' ? [node.folder.id] : []));
  const inSelected = (folderId: string | null): boolean => folders.some((id) => isWithinFolder(list.folders, folderId, id));
  const order = new Map(buildFolderRows(list).map((row, i) => [row.key, i]));
  const sorted = (ids: string[]): string[] => [...new Set(ids)].sort((a, b) => (order.get(a) ?? order.size) - (order.get(b) ?? order.size));
  const conversations = nodes.flatMap((node) => (node.kind === 'conversation' && !inSelected(node.conversation.folderId ?? null) ? [node.conversation.id] : []));
  return [
    ...sorted(folders.filter((id) => !inSelected(findFolder(list.folders, id)?.parentFolderId ?? null))).map((id): DragItem => ({ kind: 'folder', id })),
    ...(conversations.length ? [{ kind: 'conversations', ids: sorted(conversations) } as DragItem] : []),
  ];
}

/**
 * Where a drop on a row goes: into a folder, in front of a conversation in a folder, else out of all folders. VS Code names
 * the row, never a place between two rows.
 */
export function dropTargetOf(node: ConversationsNode | undefined): DropTarget {
  if (node?.kind === 'folder') return { kind: 'into', folderId: node.folder.id };
  if (node?.kind === 'conversation' && node.folderId) return { kind: 'before-conversation', folderId: node.folderId, conversationId: node.conversation.id };
  if ((node?.kind === 'more' || node?.kind === 'empty') && node.folderId) return { kind: 'into', folderId: node.folderId };
  return { kind: 'unfiled' };
}

/** The executive a drop row stands for, or null when it stands for none. */
export function executiveOf(node: ConversationsNode | undefined): string | null {
  if (node?.kind === 'executive') return node.id;
  if (node?.kind === 'conversation') return node.conversation.employeeId ?? null;
  return node?.kind === 'folder' ? node.folder.employeeId : null;
}

/**
 * Moves items one after the other and says what was refused or failed.
 * @returns True when something moved and nothing failed.
 */
export async function moveItems(store: ConversationsStore, items: DragItem[], target: DropTarget, employeeId: string | null = null): Promise<boolean> {
  const refusals = new Set<DropRefusal>();
  let moved = false;
  // Each folder goes to the top of its new parent, so the last one goes first.
  const folders = items.filter((item) => item.kind === 'folder');
  const ordered = [...(target.kind === 'unfiled' ? folders : folders.reverse()), ...items.filter((item) => item.kind === 'conversations')];
  for (const item of ordered) {
    const plan = planItem(store.list, item, target, employeeId);
    if (plan.refused) {
      refusals.add(plan.refused);
      continue;
    }
    if (!plan.move || !(await sendMove(store, plan.move))) return false;
    moved = true;
  }
  sayRefused(refusals);
  return moved;
}

/** Sends one move and says why it failed. */
export function sendMove(store: ConversationsStore, move: FolderMove): Promise<boolean> {
  return attempt(t(move.kind === 'folder' ? FAILED.folder : FAILED.conversations), () => store.move(move));
}

/** Plans one item. `employeeId` is the executive under whose name it was dropped. */
export function planItem(list: FolderList, item: DragItem, target: DropTarget, employeeId: string | null = null): ReturnType<typeof planDrop> {
  if (employeeId && employeesOf(list, item).some((id) => id !== employeeId)) return { refused: 'other-executive' };
  // Out of all folders has no place, so a folder that stands at the top stays where it is.
  if (target.kind === 'unfiled' && !isNested(list, item)) return { refused: 'nothing' };
  return planDrop(list, item, target);
}

/** Whether an item is in a folder. */
export function isNested(list: FolderList, item: DragItem): boolean {
  if (item.kind === 'folder') return !!findFolder(list.folders, findFolder(list.folders, item.id)?.parentFolderId);
  return item.ids.some((id) => {
    const conversation = findConversation(list, id);
    return !!conversation && !!filedIn(list, conversation);
  });
}

/** The executives of what an item holds. */
export function employeesOf(list: FolderList, item: DragItem): string[] {
  const found = item.kind === 'folder' ? [findFolder(list.folders, item.id)] : item.ids.map((id) => findConversation(list, id));
  return [...new Set(found.flatMap((x) => (x?.employeeId ? [x.employeeId] : [])))];
}
