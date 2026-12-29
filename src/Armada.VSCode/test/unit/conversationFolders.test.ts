import * as assert from 'assert';
import { afterEach, beforeEach, describe, it } from 'node:test';
import type { ConversationsNode } from '../../src/surfaces/ask/conversationNodes';
import { deleteDetail } from '../../src/surfaces/ask/folderDelete';
import { Folder, FolderServer, Thread, until } from '../fakes/folderServer';
import { fake, TreeItem } from '../fakes/vscode';

const FOLDERS: Folder[] = [
  { id: 'cfl_a', name: 'Release', totalFolders: 1, totalConversations: 3, totalUnread: 2 },
  { id: 'cfl_b', name: 'Docs', parentFolderId: 'cfl_a', depth: 2, totalConversations: 1 },
  { id: 'cfl_c', name: 'Hiring', collapsed: true },
];
const THREADS: Thread[] = [
  { id: 'a1', folderId: 'cfl_a' }, { id: 'a2', folderId: 'cfl_a' }, { id: 'b1', folderId: 'cfl_b' },
  { id: 'u1', lastMessageUtc: '2026-11-20T10:00:00Z' }, { id: 'u2', lastMessageUtc: '2026-11-19T10:00:00Z' },
];
const TREE = ['Release', '  Docs', '    b1', '  a1', '  a2', 'Hiring', 'u1', 'u2'];

describe('conversation folders', () => {
  let server: FolderServer;
  const start = async (folders = FOLDERS, threads = THREADS): Promise<FolderServer> => {
    server = await new FolderServer(folders, threads).open();
    return server;
  };
  const item = (node: ConversationsNode): TreeItem => server.tree.getTreeItem(node) as unknown as TreeItem;

  beforeEach(() => fake.reset());
  afterEach(() => server.close());

  it('shows folders above conversations, with counts and unread totals, and no executive when there is one', async () => {
    await start();
    assert.deepStrictEqual(await server.rows(), TREE);
    const folder = item(await server.node('cfl_a'));
    assert.strictEqual(folder.description, '3 · 2 unread');
    assert.strictEqual(folder.contextValue, 'armadaFolder armadaFolder.nestable');
    assert.strictEqual(folder.accessibilityInformation?.label, 'Folder Release, 3 conversations, 2 unread');
    assert.match(String(item(await server.node('cfl_b')).contextValue), /armadaFolder\.nested/);
    assert.match(String(item(await server.node('a1')).contextValue), /armadaConversation\.filed/);
    assert.doesNotMatch(String(item(await server.node('u1')).contextValue), /filed/);
    assert.strictEqual(fake.contextKeys().get('armada.conversations.folders'), true);
  });

  it('reads a folder only when it is opened, and says when it is empty', async () => {
    await start();
    const reads = (): unknown[] => server.mock.calls('POST', '/api/v1/conversations/enumerate').map((r) => r.body.FolderId ?? (r.body.Unfiled ? 'unfiled' : 'all'));
    assert.deepStrictEqual(reads(), ['unfiled']);
    await server.rows();
    assert.deepStrictEqual(reads(), ['unfiled', 'cfl_a', 'cfl_b']);
    const hiring = (await server.tree.getChildren()).find((n) => n.kind === 'folder' && n.folder.id === 'cfl_c');
    assert.deepStrictEqual((await server.tree.getChildren(hiring)).map((n) => item(n).label), ['This folder is empty.']);
  });

  it('gives each executive a row when several have conversations or folders', async () => {
    await start(FOLDERS, [...THREADS, { id: 'z1', employeeId: 'emp_z', unreadCount: 4 }]);
    assert.deepStrictEqual(await server.rows(), ['Name of emp_a', ...TREE.map((line) => `  ${line}`), 'Name of emp_z', '  z1']);
    assert.strictEqual(item(await server.node('emp_z')).description, '4 unread');
    await server.drop(['z1'], 'cfl_a');
    await server.drop(['a1'], 'emp_z');
    assert.deepStrictEqual(server.changes(), []);
    assert.deepStrictEqual(fake.messages.map((m) => m.text), Array(2).fill('Armada: These conversations are with another executive.'));
    await server.drop(['a1'], 'emp_a');
    assert.deepStrictEqual(server.changes(), ['POST move {"ConversationIds":["a1"],"FolderId":null}']);
  });

  it('loads more of a folder on request', async () => {
    await start([{ id: 'cfl_a', name: 'Release' }], Array.from({ length: 130 }, (_, i) => ({ id: `c${i}`, folderId: 'cfl_a' })));
    let rows = await server.rows();
    assert.deepStrictEqual([rows.length, rows[101]], [102, '  Load more']);
    await server.run('loadMore', 'more');
    rows = await server.rows();
    assert.deepStrictEqual([rows.length, rows[130]], [131, '  c129']);
  });

  it('drops into a folder, in front of a conversation, and out of all folders', async () => {
    await start();
    await server.drop(['b1'], 'u1');
    await server.drop(['u2', 'u1'], 'cfl_a');
    await server.drop(['a2'], 'a1');
    await server.drop(['a2'], undefined);
    await server.drop(['b1'], undefined);
    assert.deepStrictEqual(server.changes(), [
      'POST move {"ConversationIds":["b1"],"FolderId":null}',
      'POST move {"ConversationIds":["u1","u2"],"FolderId":"cfl_a"}',
      'POST move {"ConversationIds":["a2"],"FolderId":"cfl_a","BeforeConversationId":"a1"}',
      'POST move {"ConversationIds":["a2"],"FolderId":null}',
    ], 'the last drop changes nothing');
    assert.deepStrictEqual(fake.messages, []);
  });

  it('nests a folder, moves what is in a selected folder with it, and refuses its own branch', async () => {
    await start();
    await server.drop(['cfl_a'], 'cfl_b');
    assert.deepStrictEqual(server.changes(), []);
    assert.deepStrictEqual(fake.messages.map((m) => m.text), ['Armada: A folder cannot go into itself or into a folder inside it.']);
    await server.drop(['cfl_a', 'cfl_b', 'a1', 'u1'], 'cfl_c');
    assert.deepStrictEqual(server.changes(), ['PUT cfl_a {"ParentFolderId":"cfl_c","BeforeFolderId":""}', 'POST move {"ConversationIds":["u1"],"FolderId":"cfl_c"}']);
  });

  it('puts the list back and says why when a move is refused', async () => {
    await start();
    await server.rows();
    server.refuse = 1;
    await server.drop(['u1'], 'cfl_a');
    assert.strictEqual(server.changes().length, 1);
    assert.deepStrictEqual(await server.rows(), TREE);
    assert.match(fake.messages[0].text, /^Armada: The conversations could not be moved\. .*the folder is full/);
  });

  it('shows a move before the Admiral answers', async () => {
    await start();
    await server.rows();
    const target = await server.node('cfl_a');
    const node = await server.node('u1');
    const { dragAndDropController: controller } = fake.treeView.options;
    const items = new Map<string, unknown>();
    controller.handleDrag([node], items);
    const move = controller.handleDrop(target, items);
    assert.deepStrictEqual((await server.tree.getChildren(target)).map((n) => item(n).label), ['Docs', 'u1', 'a1', 'a2']);
    await move;
  });

  it('saves opening and closing, and gives the row a new id only for a change from elsewhere', async () => {
    await start();
    const id = async (): Promise<string | undefined> => item(await server.node('cfl_a')).id;
    assert.strictEqual(await id(), 'folder:cfl_a:0');
    fake.treeView.collapse(await server.node('cfl_a'));
    await until(() => server.folders[0].collapsed, 'the state is saved');
    assert.deepStrictEqual(server.changes(), ['PUT cfl_a {"Collapsed":true}']);
    await fake.registered.get('armada.conversations.refresh')?.();
    assert.strictEqual(await id(), 'folder:cfl_a:0');
    server.folders[0].collapsed = false;
    server.event(null, '');
    await until(() => server.mock.calls('POST', '/api/v1/conversation-folders/enumerate').length >= 4, 'the event reads the list');
    await new Promise((resolve) => setTimeout(resolve, 30));
    assert.strictEqual(await id(), 'folder:cfl_a:1');
    fake.treeView.expand(await server.node('cfl_a'));
    assert.strictEqual(server.changes().length, 1, 'a state that is saved already is not sent');
  });

  it('reads the list once for a burst of events', async () => {
    await start();
    const reads = (): number => server.mock.calls('POST', '/api/v1/conversation-folders/enumerate').length;
    const before = reads();
    for (let i = 0; i < 5; i++) server.event(null, 'u1');
    assert.strictEqual(reads(), before);
    await until(() => reads() > before, 'the list is read');
    await new Promise((resolve) => setTimeout(resolve, 350));
    assert.strictEqual(reads(), before + 1);
  });

  it('the conversation commands skip folders and executives', async () => {
    await start(FOLDERS, [...THREADS, { id: 'z1', employeeId: 'emp_z' }]);
    await server.run('pin', 'u1', ['cfl_a', 'u1', 'emp_z', 'u2']);
    assert.deepStrictEqual(server.changes(), ['PUT u1 {"Pinned":true}', 'PUT u2 {"Pinned":true}']);
    await server.run('markRead', 'cfl_a');
    await server.run('delete', 'cfl_a', ['cfl_a', 'emp_z']);
    await server.run('rename', 'emp_z');
    assert.strictEqual(server.changes().length, 2);
    assert.deepStrictEqual(fake.messages, []);
  });

  it('creates, nests and renames folders, and checks the name', async () => {
    await start();
    let check: ((v: string) => string | undefined) | undefined;
    fake.inputBox = [(o: { validateInput: typeof check }) => { check = o.validateInput; return ' Plans '; }, 'Inside', 'People'];
    await server.run('newFolder');
    assert.strictEqual(check?.(' '), 'Enter a name.');
    assert.strictEqual(check?.('x'.repeat(101)), 'The name can be at most 100 characters.');
    assert.strictEqual(check?.('Plans'), undefined);
    server.folders.pop();
    await server.run('newFolderHere', 'cfl_c');
    await server.run('renameFolder', 'cfl_c');
    assert.deepStrictEqual(server.changes(), [
      'POST conversation-folders {"Name":"Plans","EmployeeId":"emp_a"}',
      'POST conversation-folders {"Name":"Inside","EmployeeId":"emp_a","ParentFolderId":"cfl_c"}',
      'PUT cfl_c {"Collapsed":false}',
      'PUT cfl_c {"Name":"People"}',
    ]);
  });

  it('starts a conversation in a folder and opens it', async () => {
    await start();
    await server.run('newHere', 'cfl_a');
    assert.deepStrictEqual(server.changes(), ['POST conversations {"FolderId":"cfl_a"}']);
    assert.deepStrictEqual(server.chat.opened, ['ath_new']);
  });

  it('moves to a folder chosen by path, to a new one, and out', async () => {
    await start();
    const labels: string[][] = [];
    const pick = (label: string) => (choices: Array<{ label: string }>) => { labels.push(choices.map((c) => c.label)); return choices.find((c) => c.label.endsWith(label)); };
    fake.quickPick = [pick('Release / Docs'), pick('New folder'), pick('No folder')];
    fake.inputBox = ['Plans'];
    await server.run('moveToFolder', 'u1');
    await server.run('moveToFolder', 'cfl_b');
    await server.run('moveToFolder', 'a1');
    assert.deepStrictEqual(labels[0], ['$(new-folder) New folder', '$(folder) Release', '$(folder) Release / Docs', '$(folder) Hiring']);
    assert.deepStrictEqual(labels[1], ['$(close) No folder', '$(new-folder) New folder', '$(folder) Hiring']);
    assert.deepStrictEqual(server.changes(), [
      'POST move {"ConversationIds":["u1"],"FolderId":"cfl_b"}',
      'POST conversation-folders {"Name":"Plans","EmployeeId":"emp_a"}',
      'PUT cfl_b {"ParentFolderId":"cfl_new","BeforeFolderId":""}',
      'POST move {"ConversationIds":["a1"],"FolderId":null}',
    ]);
    assert.deepStrictEqual(fake.statusMessages, ['Moved to Release / Docs.', 'Moved to Plans.', 'Taken out of the folder.']);
  });

  it('moves rows one place up and down, and takes them out', async () => {
    await start();
    await server.rows();
    await server.run('moveUp', 'a1');
    await server.run('moveDown', 'a1');
    await server.run('moveUp', 'cfl_c');
    await server.run('takeOut', 'cfl_b');
    assert.deepStrictEqual(server.changes(), [
      'POST move {"ConversationIds":["a1"],"FolderId":"cfl_a","BeforeConversationId":""}',
      'PUT cfl_c {"ParentFolderId":"","BeforeFolderId":"cfl_a"}',
      'PUT cfl_b {"ParentFolderId":"","BeforeFolderId":""}',
    ]);
  });

  it('asks before deleting a folder, with both choices and what is in it', async () => {
    await start();
    server.chat.conversationId = 'b1';
    await server.run('deleteFolder', 'cfl_a');
    const [question] = fake.messages;
    assert.strictEqual(question.text, 'Delete the folder "Release"?');
    assert.deepStrictEqual(question.items, ['Delete everything', 'Keep the conversations']);
    assert.deepStrictEqual(server.changes(), []);
    assert.strictEqual(deleteDetail({ ...server.folders[0], totalArchived: 2, totalPinned: 1 }), 'This deletes 5 conversations and 1 subfolders in it. 2 of the conversations are archived. 1 of the conversations are pinned. There is no undo. Keep the conversations to move everything in the folder up one level instead.');
    fake.warning = ['Keep the conversations', 'Delete'];
    server.deletes = [{ json: { Complete: true, DeletedFolders: 1, DeletedConversations: 0, RemainingConversations: 0 } }];
    await server.run('deleteFolder', 'cfl_a');
    assert.strictEqual(server.mock.requests.filter((r) => r.method === 'DELETE')[0].query.get('keepConversations'), 'true');
    assert.deepStrictEqual(server.chat.deleted, []);
    await server.run('deleteFolder', 'cfl_c');
    assert.deepStrictEqual(fake.messages[2].items, ['Delete'], 'an empty folder has nothing to keep');
  });

  it('repeats a large delete with progress, and says what is left', async () => {
    await start();
    server.chat.conversationId = 'gone';
    const answer = (Complete: boolean, DeletedConversations: number, RemainingConversations: number) => ({ json: { Complete, DeletedFolders: Complete ? 2 : 0, DeletedConversations, RemainingConversations, Skipped: [] } });
    server.deletes = [answer(false, 1000, 500), answer(false, 497, 3), answer(false, 0, 3)];
    fake.warning = ['Delete everything'];
    await server.run('deleteFolder', 'cfl_a');
    assert.deepStrictEqual(fake.progress, [{ message: 'Deleted 1000 conversations, 500 left.' }, { message: 'Deleted 1497 conversations, 3 left.' }]);
    assert.strictEqual(fake.messages[1].text, 'Armada: Not everything went: 3 conversations could not be deleted, so the folder is still there.');
    assert.deepStrictEqual(server.chat.deleted, ['gone'], 'the chat lets go of a conversation that went, also when the folder stays');
  });

  it('searches as one flat list with paths, without dragging', async () => {
    await start();
    fake.inputBox = ['1'];
    await server.run('search');
    assert.deepStrictEqual(await server.rows(), ['a1', 'b1', 'u1']);
    assert.match(String(item(await server.node('b1')).description), /^Release \/ Docs/);
    await server.drop(['u1'], 'a1');
    assert.deepStrictEqual(server.changes(), []);
    fake.quickPick = [(choices: Array<{ label: string }>) => choices.find((c) => c.label.endsWith('Hiring'))];
    await server.run('moveToFolder', 'b1');
    assert.deepStrictEqual(server.changes(), ['POST move {"ConversationIds":["b1"],"FolderId":"cfl_c"}']);
    assert.match(String(item(await server.node('b1')).description), /^Hiring/);
  });

  it('shows the flat list of an Admiral without folders, and asks it once', async () => {
    server = new FolderServer(FOLDERS, [...THREADS, { id: 'z1', employeeId: 'emp_z' }]);
    server.hasFolders = false;
    await server.open();
    assert.deepStrictEqual(await server.rows(), ['a1', 'a2', 'b1', 'u1', 'u2', 'z1']);
    assert.strictEqual(fake.contextKeys().get('armada.conversations.folders'), false);
    await server.run('refresh');
    assert.strictEqual(server.mock.calls('POST', '/api/v1/conversation-folders/enumerate').length, 1);
    assert.ok(server.mock.calls('POST', '/api/v1/conversations/enumerate').every((r) => !r.body.Unfiled && !r.body.FolderId));
    await server.drop(['u1'], 'u2');
    assert.deepStrictEqual(server.changes(), []);
  });
});
