import { camelizeKeys } from 'armada-ai-client';
import type {
  Conversation,
  ConversationFolder,
  ConversationFolderDeleteResult,
  ConversationFolderUpdateRequest,
  ConversationMoveRequest,
  WebSocketMessage,
} from 'armada-ai-client/types/models';
import { sortThreads } from './askThreads';

/**
 * Folders of conversations, without any screen: the rows of the list, which moves are allowed, what to send for one, and the
 * list as it is after it. The dashboard, the mobile app and the VS Code extension use it; the terminal has a C# copy.
 */

/** Most levels of folders; the server refuses more. */
export const MAX_FOLDER_DEPTH = 5;

/** Most characters in a folder name. */
export const MAX_FOLDER_NAME = 100;

/** The key of the conversations outside folders in {@link FolderList.parts}. */
export const UNFILED = '';

/** What has been read of the conversations of one folder, or of those outside folders. */
export interface ConversationPart {
  items: Conversation[];
  /** Where the next page starts, or null when all of them are read. */
  next: string | null;
}

export interface FolderList {
  /** In tree order, as the server gives them: each folder is followed by what is below it. */
  folders: ConversationFolder[];
  /** By folder id, and {@link UNFILED}. A folder that was never opened has no entry. */
  parts: Record<string, ConversationPart>;
}

export const EMPTY_FOLDER_LIST: FolderList = { folders: [], parts: {} };

export type FolderListRow =
  | { kind: 'folder'; key: string; folder: ConversationFolder; depth: number; expanded: boolean }
  | { kind: 'conversation'; key: string; conversation: Conversation; depth: number; folderId: string | null }
  /** The folder is open and holds nothing. */
  | { kind: 'empty'; key: string; depth: number; folderId: string }
  /** The folder is open and its conversations are not read yet. */
  | { kind: 'loading'; key: string; depth: number; folderId: string }
  | { kind: 'more'; key: string; depth: number; folderId: string | null };

/** The rows on screen, top to bottom. In a folder, subfolders stand above conversations. `opened` are open for now only. */
export function buildFolderRows(list: FolderList, opened?: ReadonlySet<string>): FolderListRow[] {
  const rows: FolderListRow[] = [];
  const add = (parentId: string | null, depth: number) => {
    for (const folder of childFolders(list.folders, parentId)) {
      const expanded = !folder.collapsed || !!opened?.has(folder.id);
      rows.push({ kind: 'folder', key: folder.id, folder, depth, expanded });
      if (expanded) add(folder.id, depth + 1);
    }
    const part = list.parts[parentId ?? UNFILED];
    if (!part) {
      if (parentId) rows.push({ kind: 'loading', key: `loading:${parentId}`, depth, folderId: parentId });
      return;
    }
    for (const conversation of part.items) rows.push({ kind: 'conversation', key: conversation.id, conversation, depth, folderId: parentId });
    if (part.next) rows.push({ kind: 'more', key: `more:${parentId ?? UNFILED}`, depth, folderId: parentId });
    else if (parentId && part.items.length === 0 && childFolders(list.folders, parentId).length === 0) rows.push({ kind: 'empty', key: `empty:${parentId}`, depth, folderId: parentId });
  };
  add(null, 1);
  return rows;
}

/** The folders directly in a parent, in order. One whose parent is not in the list stands at the top. */
export function childFolders(folders: ConversationFolder[], parentId: string | null): ConversationFolder[] {
  return folders
    .filter((f) => (f.parentFolderId && folders.some((p) => p.id === f.parentFolderId) ? f.parentFolderId : null) === parentId)
    .sort((a, b) => a.position - b.position);
}

export function findFolder(folders: ConversationFolder[], id: string | null | undefined): ConversationFolder | null {
  return (id && folders.find((f) => f.id === id)) || null;
}

/** A folder and the ones around it, the top one first. */
export function folderChain(folders: ConversationFolder[], id: string | null | undefined): ConversationFolder[] {
  const chain: ConversationFolder[] = [];
  for (let at = findFolder(folders, id); at && !chain.includes(at); at = findFolder(folders, at.parentFolderId)) chain.unshift(at);
  return chain;
}

/** The path of a folder, such as "Release 2.1 / Docs", or an empty string. */
export function folderPath(folders: ConversationFolder[], id: string | null | undefined): string {
  return folderChain(folders, id).map((f) => f.name).join(' / ');
}

export function isWithinFolder(folders: ConversationFolder[], id: string | null, branchId: string): boolean {
  return folderChain(folders, id).some((f) => f.id === branchId);
}

/** The folder to highlight for the open conversation: the outermost closed one around it, or null when its row is on screen. */
export function visibleFolderOf(folders: ConversationFolder[], folderId: string | null | undefined): ConversationFolder | null {
  return folderChain(folders, folderId).find((f) => f.collapsed) ?? null;
}

/** The levels a folder and everything below it take. */
function branchHeight(folders: ConversationFolder[], id: string): number {
  return 1 + Math.max(0, ...childFolders(folders, id).map((f) => branchHeight(folders, f.id)));
}

export type DragItem = { kind: 'folder'; id: string } | { kind: 'conversations'; ids: string[] };

export type DropTarget =
  /** The middle of a folder row. */
  | { kind: 'into'; folderId: string }
  /** The upper edge of a conversation in a folder. */
  | { kind: 'before-conversation'; folderId: string; conversationId: string }
  /** Below the last conversation of a folder. */
  | { kind: 'end-of-folder'; folderId: string }
  /** The conversations outside folders. */
  | { kind: 'unfiled' }
  /** The upper edge of a folder row. */
  | { kind: 'before-folder'; folderId: string }
  /** Below the last folder of a parent. */
  | { kind: 'last-folder'; parentId: string | null };

export type FolderMove =
  | { kind: 'conversations'; request: ConversationMoveRequest }
  | { kind: 'folder'; id: string; request: ConversationFolderUpdateRequest & { parentFolderId: string | null; beforeFolderId: string } };

/** Why a drop is not accepted. `nothing` means it would change nothing. */
export type DropRefusal = 'nothing' | 'own-branch' | 'too-deep' | 'other-executive';

export type DropPlan = { move: FolderMove; refused?: undefined } | { move?: undefined; refused: DropRefusal };

/** What a drop does, or why it is not accepted. The server checks the same again. */
export function planDrop(list: FolderList, item: DragItem, target: DropTarget): DropPlan {
  return item.kind === 'folder' ? planFolderDrop(list, item.id, target) : planConversationDrop(list, item.ids, target);
}

function planConversationDrop(list: FolderList, ids: string[], target: DropTarget): DropPlan {
  if (ids.length === 0) return { refused: 'nothing' };
  if (target.kind === 'before-folder' || target.kind === 'last-folder') return { refused: 'nothing' };
  const known = ids.map((id) => findConversation(list, id));
  if (target.kind === 'unfiled') {
    if (known.every((c) => c && !filedIn(list, c))) return { refused: 'nothing' };
    return { move: { kind: 'conversations', request: { conversationIds: ids, folderId: null } } };
  }
  const folder = findFolder(list.folders, target.folderId);
  if (!folder) return { refused: 'nothing' };
  if (known.some((c) => c?.employeeId && c.employeeId !== folder.employeeId)) return { refused: 'other-executive' };
  const request: ConversationMoveRequest = { conversationIds: ids, folderId: folder.id };
  const items = list.parts[folder.id]?.items ?? [];
  if (target.kind === 'end-of-folder') request.beforeConversationId = '';
  if (target.kind === 'before-conversation') {
    // The row it was dropped on may be one of those that move: the place is then in front of the next one that stays.
    const from = items.findIndex((c) => c.id === target.conversationId);
    if (from < 0) return { refused: 'nothing' };
    const next = items.slice(from).find((c) => !ids.includes(c.id));
    if (!next && list.parts[folder.id]?.next) return { refused: 'nothing' };
    request.beforeConversationId = next?.id ?? '';
  }
  const move: FolderMove = { kind: 'conversations', request };
  const after = applyFolderMove(list, move).parts[folder.id]?.items ?? [];
  // One that is not in the list, such as a search result, is not in the list after the move either.
  if (known.every((c) => c) && items.length > 0 && after.length === items.length && after.every((c, i) => c.id === items[i].id)) return { refused: 'nothing' };
  return { move };
}

function planFolderDrop(list: FolderList, id: string, target: DropTarget): DropPlan {
  const folder = findFolder(list.folders, id);
  if (!folder) return { refused: 'nothing' };
  let parentId: string | null;
  let beforeId = '';
  if (target.kind === 'before-folder') {
    const next = findFolder(list.folders, target.folderId);
    if (!next) return { refused: 'nothing' };
    if (next.employeeId !== folder.employeeId) return { refused: 'other-executive' };
    if (next.id === id) return { refused: 'nothing' };
    parentId = findFolder(list.folders, next.parentFolderId)?.id ?? null;
    beforeId = next.id;
  } else if (target.kind === 'last-folder') {
    parentId = target.parentId;
  } else if (target.kind === 'unfiled') {
    parentId = null;
  } else {
    parentId = target.folderId;
    beforeId = childFolders(list.folders, parentId).find((f) => f.id !== id)?.id ?? '';
  }

  const parent = findFolder(list.folders, parentId);
  if (parent && parent.employeeId !== folder.employeeId) return { refused: 'other-executive' };
  if (parentId && isWithinFolder(list.folders, parentId, id)) return { refused: 'own-branch' };
  if (folderChain(list.folders, parentId).length + branchHeight(list.folders, id) > MAX_FOLDER_DEPTH) return { refused: 'too-deep' };
  const current = findFolder(list.folders, folder.parentFolderId)?.id ?? null;
  const siblings = childFolders(list.folders, current);
  const nextNow = siblings[siblings.indexOf(folder) + 1]?.id ?? '';
  if (current === parentId && nextNow === beforeId) return { refused: 'nothing' };
  return { move: { kind: 'folder', id, request: { parentFolderId: parentId, beforeFolderId: beforeId } } };
}

/** The move that takes a row one place up or down among its siblings, or null when there is no place to go. */
export function planStep(list: FolderList, item: { kind: 'folder' | 'conversation'; id: string }, direction: 'up' | 'down'): FolderMove | null {
  if (item.kind === 'folder') {
    const folder = findFolder(list.folders, item.id);
    if (!folder) return null;
    const parentId = findFolder(list.folders, folder.parentFolderId)?.id ?? null;
    const before = beforeAfterStep(childFolders(list.folders, parentId).filter((f) => f.employeeId === folder.employeeId).map((f) => f.id), item.id, direction);
    return before === null ? null : { kind: 'folder', id: item.id, request: { parentFolderId: parentId, beforeFolderId: before } };
  }
  const conversation = findConversation(list, item.id);
  const folderId = conversation ? filedIn(list, conversation) : null;
  if (!folderId) return null;
  const part = list.parts[folderId];
  const ids = part?.items.map((c) => c.id) ?? [];
  // The last row that is read is not the last of the folder while there are more.
  if (direction === 'down' && part?.next && ids.indexOf(item.id) >= ids.length - 2) return null;
  const before = beforeAfterStep(ids, item.id, direction);
  return before === null ? null : { kind: 'conversations', request: { conversationIds: [item.id], folderId, beforeConversationId: before } };
}

function beforeAfterStep(ids: string[], id: string, direction: 'up' | 'down'): string | null {
  const at = ids.indexOf(id);
  if (at < 0) return null;
  if (direction === 'up') return at === 0 ? null : ids[at - 1];
  return at === ids.length - 1 ? null : ids[at + 2] ?? '';
}

export interface FolderChoice {
  folder: ConversationFolder;
  path: string;
  /** Why it cannot be chosen, or null. */
  refused: DropRefusal | null;
}

/** Every folder for the "move to" picker, in tree order. */
export function folderChoices(list: FolderList, item: DragItem): FolderChoice[] {
  return list.folders.map((folder) => {
    const plan = planDrop(list, item, { kind: 'into', folderId: folder.id });
    return { folder, path: folderPath(list.folders, folder.id), refused: plan.refused ?? null };
  });
}

/** The list as it will be after a move, to show at once. Read the folders again when the server has answered. */
export function applyFolderMove(list: FolderList, move: FolderMove): FolderList {
  return move.kind === 'folder' ? applyFolderPlace(list, move) : applyConversationMove(list, move.request);
}

function applyFolderPlace(list: FolderList, move: Extract<FolderMove, { kind: 'folder' }>): FolderList {
  const folder = findFolder(list.folders, move.id);
  if (!folder) return list;
  const { parentFolderId, beforeFolderId } = move.request;
  const siblings = childFolders(list.folders, parentFolderId).filter((f) => f.id !== folder.id);
  const at = siblings.findIndex((f) => f.id === beforeFolderId);
  siblings.splice(at < 0 ? siblings.length : at, 0, folder);
  const places = new Map(siblings.map((f, i) => [f.id, i]));
  return {
    ...list,
    folders: treeOrder(list.folders.map((f) => (places.has(f.id) ? { ...f, position: places.get(f.id)!, parentFolderId: f.id === folder.id ? parentFolderId : f.parentFolderId } : f))),
  };
}

function applyConversationMove(list: FolderList, request: ConversationMoveRequest): FolderList {
  const { conversationIds: ids, folderId, beforeConversationId } = request;
  const moved = ids.map((id) => findConversation(list, id)).filter((c): c is Conversation => !!c);
  const parts: Record<string, ConversationPart> = {};
  for (const [key, part] of Object.entries(list.parts)) parts[key] = { ...part, items: part.items.filter((c) => !ids.includes(c.id)) };
  const target = parts[folderId ?? UNFILED];
  const filed = moved.map((c) => ({ ...c, folderId }));
  if (target && !folderId) target.items = sortThreads([...target.items, ...filed]);
  if (target && folderId) {
    const at = beforeConversationId ? target.items.findIndex((c) => c.id === beforeConversationId) : beforeConversationId === undefined ? 0 : target.items.length;
    // The end of a folder that is not read to its end is not on screen.
    if (beforeConversationId !== '' || !target.next) target.items.splice(at < 0 ? 0 : at, 0, ...filed);
    target.items = target.items.map((c, i) => ({ ...c, folderPosition: i }));
  }
  let folders = list.folders;
  for (const conversation of moved) {
    folders = count(folders, filedIn(list, conversation), conversation, -1);
    folders = count(folders, folderId, conversation, 1);
  }
  return { folders, parts };
}

function count(folders: ConversationFolder[], folderId: string | null, conversation: Conversation, by: 1 | -1): ConversationFolder[] {
  const chain = new Set(folderChain(folders, folderId).map((f) => f.id));
  if (chain.size === 0) return folders;
  const open = conversation.archived ? 0 : by;
  return folders.map((f) => (chain.has(f.id)
    ? {
      ...f,
      conversationCount: f.conversationCount + (f.id === folderId ? open : 0),
      totalConversations: f.totalConversations + open,
      totalUnread: f.totalUnread + open * (conversation.unreadCount ?? 0),
      totalArchived: f.totalArchived + (conversation.archived ? by : 0),
      totalPinned: f.totalPinned + (conversation.pinned ? by : 0),
    }
    : f));
}

/** Sort folders into tree order and set their levels and the number of folders below them. */
export function treeOrder(folders: ConversationFolder[]): ConversationFolder[] {
  const ordered: ConversationFolder[] = [];
  const add = (parentId: string | null, depth: number) => {
    for (const folder of childFolders(folders, parentId)) {
      const at = ordered.length;
      ordered.push(folder);
      add(folder.id, depth + 1);
      ordered[at] = { ...folder, depth, totalFolders: ordered.length - at - 1 };
    }
  };
  add(null, 1);
  return ordered;
}

export function findConversation(list: FolderList, id: string): Conversation | null {
  for (const part of Object.values(list.parts)) {
    const found = part.items.find((c) => c.id === id);
    if (found) return found;
  }
  return null;
}

/** The folder a conversation is in; one whose folder no longer exists counts as outside folders. */
export function filedIn(list: FolderList, conversation: Conversation): string | null {
  return findFolder(list.folders, conversation.folderId)?.id ?? null;
}

/**
 * Fold a changed conversation (`conversation.changed`) into the list: it stands in the part of its folder, in the order of
 * that folder, or by date outside folders. An archived one leaves unless archived ones are shown. The counts of folders come
 * from the server: read the folders again when the conversation is in one.
 */
export function applyConversation(list: FolderList, changed: Conversation, options: { includeArchived: boolean; openId?: string | null; employeeId?: string | null }): FolderList {
  if (options.employeeId && changed.employeeId && changed.employeeId !== options.employeeId) return list;
  const before = findConversation(list, changed.id);
  const conversation: Conversation = { ...before, ...changed, folderId: changed.folderId ?? null, ...(changed.id === options.openId ? { unreadCount: 0 } : {}) };
  const key = filedIn(list, conversation) ?? UNFILED;
  const parts: Record<string, ConversationPart> = {};
  for (const [name, part] of Object.entries(list.parts)) {
    parts[name] = part.items.some((c) => c.id === conversation.id) ? { ...part, items: part.items.filter((c) => c.id !== conversation.id) } : part;
  }
  const part = parts[key];
  if (!part || (conversation.archived && !options.includeArchived)) return { ...list, parts };
  if (key === UNFILED) {
    parts[key] = { ...part, items: sortThreads([...part.items, conversation]) };
  } else {
    const at = part.items.findIndex((c) => (c.folderPosition ?? 0) > (conversation.folderPosition ?? 0));
    // Past what has been read, it comes with its page.
    if (at < 0 && part.next && !before) return { ...list, parts };
    const items = [...part.items];
    items.splice(at < 0 ? items.length : at, 0, conversation);
    parts[key] = { ...part, items };
  }
  return { ...list, parts };
}

/** Take conversations out of the list after a delete. */
export function removeConversations(list: FolderList, ids: string[]): FolderList {
  const gone = new Set(ids);
  return { ...list, parts: Object.fromEntries(Object.entries(list.parts).map(([key, part]) => [key, { ...part, items: part.items.filter((c) => !gone.has(c.id)) }])) };
}

/** The executive whose folders changed, from a `conversation.folders.changed` event, or null for any other message. */
export function parseFoldersChanged(msg: WebSocketMessage | null | undefined): string | null {
  if (msg?.type !== 'conversation.folders.changed') return null;
  const data = camelizeKeys(msg.data ?? null) as { employeeId?: unknown } | null;
  return typeof data?.employeeId === 'string' ? data.employeeId : null;
}

/** Whether an error of the folder list says that the Admiral is older than folders. */
export function isWithoutFolders(error: unknown): boolean {
  return (error as { status?: unknown } | null)?.status === 404;
}

/**
 * Delete a folder and everything in it, one request at a time. Stops when it is gone, or when a request deletes nothing more;
 * `onProgress` gets the conversations deleted so far and those left.
 */
export async function deleteWholeFolder(
  request: () => Promise<ConversationFolderDeleteResult>,
  onProgress?: (deleted: number, remaining: number) => void,
): Promise<ConversationFolderDeleteResult> {
  let deletedFolders = 0;
  let deletedConversations = 0;
  for (;;) {
    const part = await request();
    deletedFolders += part.deletedFolders;
    deletedConversations += part.deletedConversations;
    if (part.complete || part.deletedFolders + part.deletedConversations === 0) return { ...part, deletedFolders, deletedConversations };
    onProgress?.(deletedConversations, part.remainingConversations);
  }
}
