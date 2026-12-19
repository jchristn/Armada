import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  configureClient,
  getOutwardPost,
  getPropagation,
  getReleaseAudit,
  getReleaseWorkflow,
  getVesselRemoteProtection,
  listFleetDependencies,
  listOutwardPosts,
  listPropagations,
  listToolchains,
  openDependentUpdates,
  postOutward,
  probeToolchains,
  scanFleetDependencies,
  setAuthToken,
  settlePropagation,
  startReleaseWorkflow,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

const page = { Objects: [], TotalRecords: 0 };

describe('dependent updates, outward posts, toolchains and release records', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  it.each([
    ['dependencies', () => listFleetDependencies('flt_1', { maxResults: 5 }), 'POST', '/api/v1/fleets/flt_1/dependencies/enumerate'],
    ['scan', () => scanFleetDependencies('flt_1'), 'POST', '/api/v1/fleets/flt_1/dependencies/scan'],
    ['propagations', () => listPropagations({}, 'rel_1'), 'POST', '/api/v1/propagations/enumerate?releaseId=rel_1'],
    ['every propagation', () => listPropagations(), 'POST', '/api/v1/propagations/enumerate'],
    ['a propagation', () => getPropagation('pgn_1'), 'GET', '/api/v1/propagations/pgn_1'],
    ['settle a propagation', () => settlePropagation('pgn_1'), 'POST', '/api/v1/propagations/pgn_1/settle'],
    ['posts', () => listOutwardPosts({}, 'rel_1'), 'POST', '/api/v1/outward-posts/enumerate?releaseId=rel_1'],
    ['a post', () => getOutwardPost('otp_1'), 'GET', '/api/v1/outward-posts/otp_1'],
    ['toolchains', () => listToolchains({}, 'admiral'), 'POST', '/api/v1/toolchains/enumerate?hostId=admiral'],
    ['probe', () => probeToolchains(), 'POST', '/api/v1/toolchains/probe'],
    ['protection', () => getVesselRemoteProtection('vsl_1'), 'GET', '/api/v1/vessels/vsl_1/remote-protection'],
    ['workflow', () => getReleaseWorkflow('rel_1'), 'GET', '/api/v1/releases/rel_1/workflow'],
    ['start', () => startReleaseWorkflow('rel_1'), 'POST', '/api/v1/releases/rel_1/workflow'],
    ['audit', () => getReleaseAudit('rel_1'), 'GET', '/api/v1/releases/rel_1/audit'],
  ])('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, page);
    await call();
    const [url, init] = onlyCallArgs(fetchMock) as [string, RequestInit];
    expect(String(url).endsWith(path)).toBe(true);
    expect(init.method ?? 'GET').toBe(method);
  });

  it('sends what to post and what to update', async () => {
    const posted = stub(201, { Id: 'otp_1', State: 'Unconfirmed' });
    const post = await postOutward({ kind: 'IssueComment', vesselId: 'vsl_1', target: '42', text: 'Fixed' });
    expect(post.state).toBe('Unconfirmed');
    expect(JSON.stringify(JSON.parse(String((onlyCallArgs(posted) as [string, RequestInit])[1].body))).toLowerCase()).toContain('"target":"42"');
    const opened = stub(201, { Id: 'pgn_1', Targets: [] });
    await openDependentUpdates({ releaseId: 'rel_1', packages: [] });
    expect(String((onlyCallArgs(opened) as [string, RequestInit])[1].body)).toContain('rel_1');
  });
});
