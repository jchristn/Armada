import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  configureClient, createConversation, createConversationFolder, deleteConversationFolder, enumerateConversationFolders, enumerateConversations,
  getConversationFolder, moveConversations, updateConversationFolder,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function sent(fetchMock: ReturnType<typeof stub>) {
  const [url, init] = onlyCallArgs(fetchMock);
  return { path: String(url).replace(/^.*(?=\/api\/)/, ''), method: init?.method, body: init?.body ? JSON.parse(String(init.body)) : undefined };
}

describe('conversation folders', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => { vi.unstubAllGlobals(); });

  it('reads the folders of one executive', async () => {
    const fetchMock = stub({ Objects: [{ Id: 'cfl_1', Name: 'Docs', ParentFolderId: null, TotalUnread: 2 }] });
    expect((await enumerateConversationFolders({ employeeId: 'emp_1' })).objects?.[0]).toMatchObject({ id: 'cfl_1', totalUnread: 2 });
    expect(sent(fetchMock)).toMatchObject({ path: '/api/v1/conversation-folders/enumerate', method: 'POST', body: { EmployeeId: 'emp_1' } });
  });

  it('reads, creates and deletes one', async () => {
    let fetchMock = stub({ Id: 'cfl_1' });
    await getConversationFolder('cfl_1');
    expect(sent(fetchMock)).toMatchObject({ path: '/api/v1/conversation-folders/cfl_1' });
    fetchMock = stub({ Id: 'cfl_2' });
    await createConversationFolder({ name: 'Docs', parentFolderId: 'cfl_1' });
    expect(sent(fetchMock)).toEqual({ path: '/api/v1/conversation-folders', method: 'POST', body: { Name: 'Docs', ParentFolderId: 'cfl_1' } });
    fetchMock = stub({ Complete: true, DeletedFolders: 1 });
    expect((await deleteConversationFolder('cfl_2')).complete).toBe(true);
    expect(sent(fetchMock)).toMatchObject({ path: '/api/v1/conversation-folders/cfl_2', method: 'DELETE' });
    fetchMock = stub({ Complete: true });
    await deleteConversationFolder('cfl_2', true);
    expect(sent(fetchMock).path).toBe('/api/v1/conversation-folders/cfl_2?keepConversations=true');
  });

  it('sends only the fields to change, and an empty parent for the top level', async () => {
    let fetchMock = stub({});
    await updateConversationFolder('cfl_1', { collapsed: true });
    expect(sent(fetchMock)).toEqual({ path: '/api/v1/conversation-folders/cfl_1', method: 'PUT', body: { Collapsed: true } });
    fetchMock = stub({});
    await updateConversationFolder('cfl_1', { parentFolderId: null, beforeFolderId: '' });
    expect(sent(fetchMock).body).toEqual({ ParentFolderId: '', BeforeFolderId: '' });
  });

  it('always names the folder of a move, and the place only when it was given', async () => {
    let fetchMock = stub({ FolderId: null, Moved: 1 });
    expect((await moveConversations({ conversationIds: ['ath_1'], folderId: null })).moved).toBe(1);
    expect(sent(fetchMock)).toEqual({ path: '/api/v1/conversations/move', method: 'POST', body: { ConversationIds: ['ath_1'], FolderId: null } });
    fetchMock = stub({});
    await moveConversations({ conversationIds: ['ath_1'], folderId: 'cfl_1', beforeConversationId: '' });
    expect(sent(fetchMock).body).toEqual({ ConversationIds: ['ath_1'], FolderId: 'cfl_1', BeforeConversationId: '' });
  });

  it('starts and lists conversations in a folder', async () => {
    let fetchMock = stub({ Id: 'ath_1' });
    await createConversation({ folderId: 'cfl_1' });
    expect(sent(fetchMock).body).toEqual({ FolderId: 'cfl_1' });
    fetchMock = stub({ Objects: [] });
    await enumerateConversations({ folderId: 'cfl_1' });
    expect(sent(fetchMock).body).toMatchObject({ FolderId: 'cfl_1' });
    fetchMock = stub({ Objects: [] });
    await enumerateConversations({ unfiled: true });
    expect(sent(fetchMock).body).toMatchObject({ Unfiled: true });
  });
});
