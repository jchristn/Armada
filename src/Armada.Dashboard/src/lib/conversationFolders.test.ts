import { describe, expect, it } from 'vitest';
import type { Conversation, ConversationFolder } from 'armada-ai-client/types/models';
import {
  applyConversation, applyFolderMove, buildFolderRows, deleteWholeFolder, folderChoices, folderPath, isWithoutFolders, parseFoldersChanged,
  planDrop, planStep, removeConversations, treeOrder, UNFILED, visibleFolderOf, type DragItem, type DropTarget, type FolderList,
} from './conversationFolders';

function folder(id: string, parentFolderId: string | null = null, position = 0, extra: Partial<ConversationFolder> = {}): ConversationFolder {
  return {
    id, employeeId: 'emp_1', parentFolderId, name: id.toUpperCase(), position, collapsed: false, depth: 1,
    conversationCount: 0, totalFolders: 0, totalConversations: 0, totalUnread: 0, totalArchived: 0, totalPinned: 0, ...extra,
  };
}

function talk(id: string, folderId: string | null = null, folderPosition = 0, extra: Partial<Conversation> = {}): Conversation {
  return { id, title: id, captainId: null, pinned: false, archived: false, employeeId: 'emp_1', folderId, folderPosition, unreadCount: 0, ...extra };
}

/** a > (a1, a2), b; a holds x y z, a1 holds p, and u v stand outside. */
function sample(): FolderList {
  return {
    folders: treeOrder([folder('a', null, 0, { totalConversations: 4, conversationCount: 3 }), folder('b', null, 1), folder('a1', 'a', 0, { totalConversations: 1, conversationCount: 1 }), folder('a2', 'a', 1)]),
    parts: {
      [UNFILED]: { items: [talk('u', null, 0, { lastMessageUtc: '2026-12-20T00:00:00Z' }), talk('v', null, 0, { lastMessageUtc: '2026-12-10T00:00:00Z' })], next: null },
      a: { items: [talk('x', 'a', 0), talk('y', 'a', 1), talk('z', 'a', 2)], next: null },
      a1: { items: [talk('p', 'a1', 0)], next: null },
    },
  };
}

const talks = (...ids: string[]): DragItem => ({ kind: 'conversations', ids });
const dir = (id: string): DragItem => ({ kind: 'folder', id });
const ids = (list: FolderList, key: string) => list.parts[key].items.map((c) => c.id).join(' ');
const names = (list: FolderList) => list.folders.map((f) => `${f.id}${f.depth}`).join(' ');

function drop(list: FolderList, item: DragItem, target: DropTarget): FolderList {
  const plan = planDrop(list, item, target);
  if (!plan.move) throw new Error(`refused: ${plan.refused}`);
  return applyFolderMove(list, plan.move);
}

describe('rows', () => {
  it('puts subfolders above conversations, and folders above what is outside them', () => {
    const rows = buildFolderRows(sample());
    expect(rows.map((r) => `${r.key}@${r.depth}`)).toEqual(['a@1', 'a1@2', 'p@3', 'a2@2', 'loading:a2@3', 'x@2', 'y@2', 'z@2', 'b@1', 'loading:b@2', 'u@1', 'v@1']);
  });

  it('hides what is in a closed folder, unless it is open for now', () => {
    const list = sample();
    list.folders = list.folders.map((f) => (f.id === 'a' ? { ...f, collapsed: true } : f));
    expect(buildFolderRows(list).map((r) => r.key)).toEqual(['a', 'b', 'loading:b', 'u', 'v']);
    expect(buildFolderRows(list, new Set(['a'])).map((r) => r.key)).toContain('x');
    expect(visibleFolderOf(list.folders, 'a1')?.id).toBe('a');
    expect(visibleFolderOf(sample().folders, 'a1')).toBeNull();
  });

  it('says when a folder is empty and when there is more of it', () => {
    const list = sample();
    list.parts.b = { items: [], next: null };
    list.parts.a.next = 'token';
    const keys = buildFolderRows(list).map((r) => r.key);
    expect(keys).toContain('empty:b');
    expect(keys.indexOf('more:a')).toBe(keys.indexOf('z') + 1);
  });

  it('shows a folder whose parent is not there at the top', () => {
    expect(treeOrder([folder('lost', 'gone'), folder('a', null, 1)]).map((f) => f.id)).toEqual(['lost', 'a']);
  });
});

describe('dropping conversations', () => {
  it('goes to the top of a folder', () => {
    const list = drop(sample(), talks('v'), { kind: 'into', folderId: 'a' });
    expect(ids(list, 'a')).toBe('v x y z');
    expect(ids(list, UNFILED)).toBe('u');
    expect(list.folders.find((f) => f.id === 'a')?.totalConversations).toBe(5);
  });

  it('goes exactly in front of a row, also when several move', () => {
    expect(planDrop(sample(), talks('u', 'v'), { kind: 'before-conversation', folderId: 'a', conversationId: 'z' }).move)
      .toEqual({ kind: 'conversations', request: { conversationIds: ['u', 'v'], folderId: 'a', beforeConversationId: 'z' } });
    expect(ids(drop(sample(), talks('z'), { kind: 'before-conversation', folderId: 'a', conversationId: 'x' }), 'a')).toBe('z x y');
    expect(ids(drop(sample(), talks('y', 'x'), { kind: 'before-conversation', folderId: 'a', conversationId: 'y' }), 'a')).toBe('y x z');
    expect(ids(drop(sample(), talks('x'), { kind: 'end-of-folder', folderId: 'a' }), 'a')).toBe('y z x');
  });

  it('leaves its folder, and takes its place by date', () => {
    const list = sample();
    list.parts.a.items[0] = { ...list.parts.a.items[0], lastMessageUtc: '2026-12-15T00:00:00Z' };
    const after = drop(list, talks('x'), { kind: 'unfiled' });
    expect(ids(after, UNFILED)).toBe('u x v');
    expect(planDrop(list, talks('x'), { kind: 'unfiled' }).move).toEqual({ kind: 'conversations', request: { conversationIds: ['x'], folderId: null } });
  });

  it('is not accepted where nothing would change, or with another executive', () => {
    expect(planDrop(sample(), talks('x'), { kind: 'before-conversation', folderId: 'a', conversationId: 'y' }).refused).toBe('nothing');
    expect(planDrop(sample(), talks('x'), { kind: 'before-conversation', folderId: 'a', conversationId: 'x' }).refused).toBe('nothing');
    expect(planDrop(sample(), talks('u'), { kind: 'unfiled' }).refused).toBe('nothing');
    expect(planDrop(sample(), talks('u'), { kind: 'before-folder', folderId: 'a' }).refused).toBe('nothing');
    expect(planDrop(sample(), talks('found-by-search'), { kind: 'into', folderId: 'a' }).move).toBeDefined();
    const list = sample();
    list.folders.push(folder('other', null, 9, { employeeId: 'emp_2' }));
    expect(planDrop(list, talks('u'), { kind: 'into', folderId: 'other' }).refused).toBe('other-executive');
  });

  it('keeps the counts of the branch right', () => {
    const list = sample();
    list.parts[UNFILED].items[0] = { ...list.parts[UNFILED].items[0], unreadCount: 4, pinned: true };
    const after = drop(list, talks('u'), { kind: 'into', folderId: 'a1' });
    const [a, a1] = after.folders;
    expect([a.conversationCount, a.totalConversations, a.totalUnread, a.totalPinned]).toEqual([3, 5, 4, 1]);
    expect([a1.conversationCount, a1.totalConversations, a1.totalUnread]).toEqual([2, 2, 4]);
  });
});

describe('dropping folders', () => {
  it('becomes the first subfolder of a folder', () => {
    const plan = planDrop(sample(), dir('b'), { kind: 'into', folderId: 'a' });
    expect(plan.move).toEqual({ kind: 'folder', id: 'b', request: { parentFolderId: 'a', beforeFolderId: 'a1' } });
    expect(names(drop(sample(), dir('b'), { kind: 'into', folderId: 'a' }))).toBe('a1 b2 a12 a22');
  });

  it('goes between two folders, at their level, or out of all folders', () => {
    expect(names(drop(sample(), dir('b'), { kind: 'before-folder', folderId: 'a2' }))).toBe('a1 a12 b2 a22');
    expect(names(drop(sample(), dir('a2'), { kind: 'before-folder', folderId: 'a' }))).toBe('a21 a1 a12 b1');
    expect(names(drop(sample(), dir('a1'), { kind: 'unfiled' }))).toBe('a1 a22 b1 a11');
    expect(names(drop(sample(), dir('a'), { kind: 'last-folder', parentId: null }))).toBe('b1 a1 a12 a22');
  });

  it('is not accepted in itself, in its branch, where it stands, or too deep', () => {
    expect(planDrop(sample(), dir('a'), { kind: 'into', folderId: 'a' }).refused).toBe('own-branch');
    expect(planDrop(sample(), dir('a'), { kind: 'before-folder', folderId: 'a1' }).refused).toBe('own-branch');
    expect(planDrop(sample(), dir('a'), { kind: 'before-folder', folderId: 'b' }).refused).toBe('nothing');
    const list = sample();
    list.folders = treeOrder([...list.folders, folder('c', 'b'), folder('d', 'c'), folder('e', 'd')]);
    expect(planDrop(list, dir('a'), { kind: 'into', folderId: 'd' }).move).toBeDefined();
    expect(planDrop(list, dir('a'), { kind: 'into', folderId: 'e' }).refused).toBe('too-deep');
    expect(folderChoices(list, dir('a')).filter((c) => !c.refused).map((c) => c.path)).toEqual(['B', 'B / C', 'B / C / D']);
  });
});

describe('one step', () => {
  it('moves within the folder and stops at its ends', () => {
    const list = sample();
    const up = planStep(list, { kind: 'conversation', id: 'z' }, 'up')!;
    expect(ids(applyFolderMove(list, up), 'a')).toBe('x z y');
    expect(ids(applyFolderMove(list, planStep(list, { kind: 'conversation', id: 'x' }, 'down')!), 'a')).toBe('y x z');
    expect(planStep(list, { kind: 'conversation', id: 'x' }, 'up')).toBeNull();
    expect(planStep(list, { kind: 'conversation', id: 'z' }, 'down')).toBeNull();
    expect(planStep(list, { kind: 'conversation', id: 'u' }, 'down')).toBeNull();
    expect(names(applyFolderMove(list, planStep(list, { kind: 'folder', id: 'a' }, 'down')!))).toBe('b1 a1 a12 a22');
    expect(planStep(list, { kind: 'folder', id: 'a2' }, 'down')).toBeNull();
  });

  it('does not call the last row that is read the end of the folder', () => {
    const list = sample();
    list.parts.a.next = 'token';
    expect(planStep(list, { kind: 'conversation', id: 'y' }, 'down')).toBeNull();
    expect(planStep(list, { kind: 'conversation', id: 'x' }, 'down')).not.toBeNull();
  });
});

describe('live changes', () => {
  it('moves a changed conversation to its folder and its place', () => {
    const list = applyConversation(sample(), talk('u', 'a', 1), { includeArchived: false });
    expect(ids(list, UNFILED)).toBe('v');
    expect(ids(list, 'a')).toBe('x y u z');
  });

  it('drops an archived one, ignores another executive, and leaves an unread folder alone', () => {
    expect(ids(applyConversation(sample(), talk('x', 'a', 0, { archived: true }), { includeArchived: false }), 'a')).toBe('y z');
    const list = sample();
    expect(applyConversation(list, talk('new', null, 0, { employeeId: 'emp_2' }), { includeArchived: false, employeeId: 'emp_1' })).toBe(list);
    expect(applyConversation(list, talk('new', 'b'), { includeArchived: false }).parts.b).toBeUndefined();
    expect(ids(removeConversations(list, ['x', 'u']), 'a')).toBe('y z');
  });

  it('keeps a conversation whose folder is gone, outside folders', () => {
    expect(ids(applyConversation(sample(), talk('q', 'gone'), { includeArchived: false }), UNFILED)).toContain('q');
  });

  it('reads the event, and an Admiral without folders', () => {
    expect(parseFoldersChanged({ type: 'conversation.folders.changed', data: { EmployeeId: 'emp_1' } })).toBe('emp_1');
    expect(parseFoldersChanged({ type: 'conversation.changed', data: { employeeId: 'emp_1' } })).toBeNull();
    expect(isWithoutFolders({ status: 404 })).toBe(true);
    expect(isWithoutFolders(new Error('offline'))).toBe(false);
  });
});

describe('names and deleting', () => {
  it('tells the path of a folder', () => {
    expect(folderPath(sample().folders, 'a1')).toBe('A / A1');
    expect(folderPath(sample().folders, null)).toBe('');
  });

  it('repeats a delete until the folder is gone, and stops when nothing more goes', async () => {
    const answers = [
      { complete: false, deletedFolders: 1, deletedConversations: 1000, remainingConversations: 5, skipped: [] },
      { complete: true, deletedFolders: 1, deletedConversations: 5, remainingConversations: 0, skipped: [] },
    ];
    const seen: string[] = [];
    const done = await deleteWholeFolder(async () => answers.shift()!, (deleted, left) => seen.push(`${deleted}/${left}`));
    expect(done).toMatchObject({ complete: true, deletedFolders: 2, deletedConversations: 1005 });
    expect(seen).toEqual(['1000/5']);
    let calls = 0;
    const stuck = await deleteWholeFolder(async () => { calls += 1; return { complete: false, deletedFolders: 0, deletedConversations: 0, remainingConversations: 1, skipped: [{ id: 'ath_1', reason: 'Could not be deleted' }] }; });
    expect(calls).toBe(1);
    expect(stuck.complete).toBe(false);
  });
});
