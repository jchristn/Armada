/*
 * The folder commands of the Conversations view: create, rename and delete folders, start a conversation in one, and move
 * rows without dragging.
 */

import * as vscode from 'vscode';
import { createConversation, createConversationFolder, getConversation, updateConversationFolder } from 'armada-ai-client';
import { DragItem, folderChoices, folderPath, MAX_FOLDER_NAME, planStep } from '@dashboard/lib/conversationFolders';
import type { ConversationFolder } from 'armada-ai-client/types/models';
import { t, tf } from '../../i18n';
import { hasStatus } from '../../transport/errors';
import { attempt, dragItems, employeesOf, FAILED, isNested, moveItems, planItem, REFUSAL_TEXT, sendMove } from './conversationMoves';
import { ConversationsNode, foldersOf, nodesOf } from './conversationNodes';
import type { ConversationsStore } from './conversationsStore';
import type { ConversationsChat } from './conversationsTree';
import { deleteFolder } from './folderDelete';

/** How long the status bar says where something went. */
const MOVED_MS = 5000;

type Choice = vscode.QuickPickItem & { to: 'none' | 'new' | 'folder'; folderId?: string };

/** Asks for the name of a folder. Undefined when the person closed the box. */
async function askName(title: string, value = ''): Promise<string | undefined> {
  const name = await vscode.window.showInputBox({
    title,
    prompt: t('Folder name'),
    value,
    validateInput: (v) => (!v.trim() ? t('Enter a name.') : v.trim().length > MAX_FOLDER_NAME ? tf('The name can be at most {{count}} characters.', { count: MAX_FOLDER_NAME }) : undefined),
  });
  return name?.trim() || undefined;
}

/** Registers the folder commands. `selection` gives the selected rows, for a command that ran without a row. */
export function registerFolderCommands(store: ConversationsStore, chat: ConversationsChat, selection: () => readonly ConversationsNode[]): vscode.Disposable[] {
  const rowsOf = (item: unknown, selected?: unknown): readonly ConversationsNode[] => {
    const nodes = nodesOf(item, selected);
    return nodes.length ? nodes : selection();
  };
  const folderOf = (item: unknown): ConversationFolder | undefined => foldersOf(rowsOf(item))[0];

  /** Creates a folder and reads the list, so it can be moved into. */
  const create = async (name: string, employeeId: string | null, parentFolderId: string | null): Promise<ConversationFolder | undefined> => {
    let created: ConversationFolder | undefined;
    await attempt(t(FAILED.folder), async () => {
      created = await createConversationFolder({ name, employeeId, parentFolderId });
      await store.reload();
    });
    return created;
  };

  const newFolder = async (item: unknown): Promise<void> => {
    const node = nodesOf(item)[0];
    let employeeId = node?.kind === 'executive' ? node.id : null;
    const executives = store.executives;
    if (!employeeId && executives.length > 1) {
      const picked = await vscode.window.showQuickPick(executives.map(({ id, name }) => ({ label: name, id })), { title: t('Choose an executive') });
      if (!picked) return;
      employeeId = picked.id;
    }
    const name = await askName(t('New folder'));
    if (name) await create(name, employeeId ?? executives[0]?.id ?? null, null);
  };

  const newFolderHere = async (item: unknown): Promise<void> => {
    const parent = folderOf(item);
    if (!parent) return;
    const name = await askName(t('New folder here'));
    if (name && (await create(name, parent.employeeId, parent.id))) await attempt(t(FAILED.folder), () => store.setCollapsed(parent.id, false));
  };

  const rename = async (item: unknown): Promise<void> => {
    const folder = folderOf(item);
    if (!folder) return;
    const name = await askName(t('Rename'), folder.name);
    if (!name || name === folder.name) return;
    await attempt(t(FAILED.folder), async () => {
      await updateConversationFolder(folder.id, { name });
      await store.reload();
    });
  };

  const newConversationHere = async (item: unknown): Promise<void> => {
    const folder = folderOf(item);
    if (!folder) return;
    await attempt(t('The conversation could not be started.'), async () => {
      const created = await createConversation({ folderId: folder.id });
      await store.setCollapsed(folder.id, false);
      await store.reload();
      await chat.openConversation(created.id);
    });
  };

  const moved = (path: string): void => {
    vscode.window.setStatusBarMessage(path ? tf('Moved to {{path}}.', { path }) : t('Taken out of the folder.'), MOVED_MS);
  };

  const moveToFolder = async (item: unknown, selected: unknown): Promise<void> => {
    const items = dragItems(store.list, rowsOf(item, selected));
    if (!items.length) return;
    const employees = [...new Set(items.flatMap((x) => employeesOf(store.list, x)))];
    if (employees.length > 1) {
      void vscode.window.showWarningMessage(`Armada: ${t(REFUSAL_TEXT['other-executive'])}`);
      return;
    }
    const title = t('Move to folder...');
    const choices: Choice[] = [
      ...(items.some((x) => isNested(store.list, x)) ? [{ label: `$(close) ${t('No folder')}`, to: 'none' } as Choice] : []),
      { label: `$(new-folder) ${t('New folder')}`, to: 'new' },
      ...pathChoices(store, items),
    ];
    const picked = await vscode.window.showQuickPick(choices, { title });
    if (!picked) return;
    if (picked.to === 'none') {
      if (await moveItems(store, items, { kind: 'unfiled' })) moved('');
      return;
    }
    let folderId = picked.folderId;
    if (picked.to === 'new') {
      if (!fitsNewFolder(store, items, employees[0] ?? '')) return;
      const name = await askName(t('New folder'));
      if (!name) return;
      folderId = (await create(name, employees[0] ?? null, null))?.id;
    }
    if (folderId && (await moveItems(store, items, { kind: 'into', folderId }))) moved(folderPath(store.list.folders, folderId));
  };

  const step = async (item: unknown, direction: 'up' | 'down'): Promise<void> => {
    const node = rowsOf(item)[0];
    if (node?.kind !== 'folder' && node?.kind !== 'conversation') return;
    const row = { kind: node.kind, id: node.kind === 'folder' ? node.folder.id : node.conversation.id };
    let move = planStep(store.list, row, direction);
    if (!move && direction === 'down' && node.kind === 'conversation' && node.folderId && store.list.parts[node.folderId]?.next) {
      // The next place is on a page that is not read yet.
      await store.loadMore(node.folderId);
      move = planStep(store.list, row, direction);
    }
    if (move) await sendMove(store, move);
  };

  const takeOut = async (item: unknown, selected: unknown): Promise<void> => {
    if (await moveItems(store, dragItems(store.list, rowsOf(item, selected)), { kind: 'unfiled' })) moved('');
  };

  const remove = async (item: unknown, selected: unknown): Promise<void> => {
    const items = dragItems(store.list, foldersOf(rowsOf(item, selected)).map((folder) => ({ kind: 'folder', folder })));
    for (const x of items) {
      const gone = x.kind === 'folder' && (await deleteFolder(store, x.id));
      // Also when the folder is still there: part of what was in it may have gone.
      await closeDeleted(chat);
      if (!gone) return;
    }
  };

  const handlers: Record<string, (item: unknown, selected: unknown) => unknown> = {
    'armada.conversations.newFolder': newFolder,
    'armada.conversations.newFolderHere': newFolderHere,
    'armada.conversations.newHere': newConversationHere,
    'armada.conversations.renameFolder': rename,
    'armada.conversations.moveToFolder': moveToFolder,
    'armada.conversations.moveUp': (item) => step(item, 'up'),
    'armada.conversations.moveDown': (item) => step(item, 'down'),
    'armada.conversations.takeOut': takeOut,
    'armada.conversations.deleteFolder': remove,
    'armada.conversations.loadMore': (item) => {
      const node = nodesOf(item)[0];
      return node?.kind === 'more' ? store.loadMore(node.folderId) : undefined;
    },
  };
  return Object.entries(handlers).map(([id, handler]) => vscode.commands.registerCommand(id, handler));
}

/** The folders that can take every item, by path. One that already has them all is left out. */
function pathChoices(store: ConversationsStore, items: DragItem[]): Choice[] {
  const plans = items.map((item) => new Map(folderChoices(store.list, item).map((choice) => [choice.folder.id, choice.refused])));
  return folderChoices(store.list, items[0]).flatMap(({ folder, path }): Choice[] => {
    const refused = plans.map((plan) => plan.get(folder.id) ?? null);
    const possible = refused.every((r) => r === null || r === 'nothing') && refused.includes(null);
    return possible ? [{ label: `$(folder) ${path}`, to: 'folder', folderId: folder.id }] : [];
  });
}

/** Whether a new folder at the top can take the items, before one is made for nothing. Says so when not. */
function fitsNewFolder(store: ConversationsStore, items: DragItem[], employeeId: string): boolean {
  const id = 'new';
  const folder = { id, employeeId, parentFolderId: null, name: '', position: -1, depth: 1 } as ConversationFolder;
  const list = { ...store.list, folders: [folder, ...store.list.folders] };
  if (!items.some((item) => planItem(list, item, { kind: 'into', folderId: id }).refused === 'too-deep')) return true;
  void vscode.window.showWarningMessage(`Armada: ${t(REFUSAL_TEXT['too-deep'])}`);
  return false;
}

/** Empties the chat when the conversation it shows went with a folder. */
async function closeDeleted(chat: ConversationsChat): Promise<void> {
  const id = chat.conversationId;
  if (!id) return;
  try {
    await getConversation(id);
  } catch (e) {
    if (hasStatus(e, 404)) await chat.threadsDeleted([id]);
  }
}
