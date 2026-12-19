import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  ApiError,
  attachArtifact,
  cleanScratchWorkspace,
  configureClient,
  deleteArtifact,
  dispatchMission,
  downloadArtifact,
  enumerateArtifacts,
  enumerateScratchWorkspaces,
  getArtifact,
  getScratchFile,
  getScratchTree,
  getScratchWorkspace,
  listArtifacts,
  listScratchDirectory,
  listScratchWorkspaces,
  saveScratchFile,
  searchScratchWorkspace,
  setAuthToken,
  uploadArtifact,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

const file = (name: string, text: string) => ({ name, arrayBuffer: async () => new TextEncoder().encode(text).buffer as ArrayBuffer });

describe('artifacts and scratch workspaces', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['enumerates artifacts', () => enumerateArtifacts({ maxResults: 5 }), 'POST', '/api/v1/artifacts/enumerate'],
    ['lists the artifacts of a mission', () => listArtifacts({ missionId: 'msn_1' }), 'GET', '/api/v1/artifacts?missionId=msn_1'],
    ['lists the artifacts of a lineage', () => listArtifacts({ lineageId: 'lin_1' }), 'GET', '/api/v1/artifacts?lineageId=lin_1'],
    ['lists the artifacts of a conversation', () => listArtifacts({ conversationId: 'ath_1' }), 'GET', '/api/v1/artifacts?conversationId=ath_1'],
    ['reads an artifact', () => getArtifact('atf_1'), 'GET', '/api/v1/artifacts/atf_1'],
    ['attaches an artifact', () => attachArtifact('atf_1', 'Report', 'rpt_1'), 'POST', '/api/v1/artifacts/atf_1/attachments'],
    ['deletes an artifact', () => deleteArtifact('atf_1'), 'DELETE', '/api/v1/artifacts/atf_1'],
    ['enumerates scratch workspaces', () => enumerateScratchWorkspaces(), 'POST', '/api/v1/scratch-workspaces/enumerate'],
    ['lists scratch workspaces', () => listScratchWorkspaces(), 'GET', '/api/v1/scratch-workspaces'],
    ['reads a scratch workspace', () => getScratchWorkspace('swk_1'), 'GET', '/api/v1/scratch-workspaces/swk_1'],
    ['cleans a scratch workspace', () => cleanScratchWorkspace('swk_1'), 'POST', '/api/v1/scratch-workspaces/swk_1/clean'],
    ['reads a directory', () => getScratchTree('swk_1', 'data/in'), 'GET', '/api/v1/workspace/scratch/swk_1/tree?path=data/in'],
    ['reads a file', () => getScratchFile('swk_1', 'a b.txt'), 'GET', '/api/v1/workspace/scratch/swk_1/file?path=a b.txt'],
    ['saves a file', () => saveScratchFile('swk_1', { path: 'a.txt', content: 'x' }), 'PUT', '/api/v1/workspace/scratch/swk_1/file'],
    ['searches', () => searchScratchWorkspace('swk_1', 'total', 5), 'GET', '/api/v1/workspace/scratch/swk_1/search?q=total&maxResults=5'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(decodeURIComponent(parsed.pathname + parsed.search)).toBe(path);
    expect(init.method).toBe(method);
  });

  it('uploads the file as a form and lets fetch write the content type', async () => {
    const fetchMock = stub(201, { Id: 'atf_1', Name: 'report.csv', SizeBytes: 3 });
    const artifact = await uploadArtifact(file('report.csv', 'a,b'), { missionId: 'msn_1', retentionDays: 7 });
    expect(artifact).toEqual({ id: 'atf_1', name: 'report.csv', sizeBytes: 3 });
    const [, init] = onlyCallArgs(fetchMock);
    const form = init.body as FormData;
    expect([form.get('Name'), form.get('MissionId'), form.get('RetentionDays')]).toEqual(['report.csv', 'msn_1', '7']);
    expect(await (form.get('file') as Blob).text()).toBe('a,b');
    expect(Object.keys(init.headers as Record<string, string>).map((name) => name.toLowerCase())).not.toContain('content-type');
  });

  it('says why an upload is refused', async () => {
    stub(400, { Error: 'SecretInContent', Message: 'The file holds a credential.' });
    const refusal = await uploadArtifact(file('env.txt', 'x')).then(() => null, (error: unknown) => error);
    expect(refusal).toBeInstanceOf(ApiError);
    expect((refusal as ApiError).status).toBe(400);
    expect((refusal as ApiError).message).toContain('The file holds a credential.');
  });

  it('downloads the bytes', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('a,b', { status: 200 })));
    expect(await (await downloadArtifact('atf_1')).text()).toBe('a,b');
  });

  it('dispatches a mission that needs no vessel', async () => {
    const fetchMock = stub(201, {});
    await dispatchMission({ title: 'Summarize', workspaceKind: 'Scratch', workspace: { seedArtifactIds: ['atf_1'] } });
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ title: 'Summarize', workspaceKind: 'Scratch', workspace: { seedArtifactIds: ['atf_1'] } });
  });

  it('reads every page of a scratch directory', async () => {
    const page = (name: string, continuationToken: string | null) => new Response(JSON.stringify({ currentPath: 'out', entries: [{ name }], continuationToken }), { status: 200, headers: { 'Content-Type': 'application/json' } });
    const fetchMock = vi.fn().mockResolvedValueOnce(page('a.md', 'next')).mockResolvedValueOnce(page('b.md', null));
    vi.stubGlobal('fetch', fetchMock);
    const tree = await listScratchDirectory('scw_1', 'out');
    expect(tree.entries.map((entry) => entry.name)).toEqual(['a.md', 'b.md']);
    expect(tree.continuationToken).toBeNull();
    expect(String(fetchMock.mock.calls[1][0])).toContain('continuationToken=next');
  });

  it('filters artifacts by lineage or conversation', async () => {
    const fetchMock = stub(200, { success: true, totalRecords: 0, totalMs: 0, objects: [] });
    await enumerateArtifacts({ lineageId: 'lin_1', conversationId: 'cnv_1' });
    const call = fetchMock.mock.calls[0];
    const sent = `${String(call[0])} ${String((call[1] as RequestInit | undefined)?.body ?? '')}`;
    expect(sent).toContain('lin_1');
    expect(sent).toContain('cnv_1');
  });
});
