import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError, configureClient, previewVesselScaffold, scaffoldVessel } from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

const REQUEST = { name: 'billing', account: 'acme', fleetId: 'flt_1', visibility: 'Private' as const };

describe('new repositories', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
  });

  it('scaffolds a vessel', async () => {
    const fetchMock = stub(201, { Outcome: 'Registered', Vessel: { Id: 'vsl_1', Name: 'billing' }, Problems: [], Message: 'Created' });
    const result = await scaffoldVessel(REQUEST);
    expect(result.outcome).toBe('Registered');
    expect(result.vessel?.id).toBe('vsl_1');
    const [url, init] = onlyCallArgs(fetchMock);
    expect(String(url)).toContain('/api/v1/vessels/scaffold');
    expect((init as RequestInit).method).toBe('POST');
  });

  it('previews without creating', async () => {
    const fetchMock = stub(200, { Outcome: 'Proposed', Host: 'GitHub', Problems: [], Message: 'A person decides.' });
    expect((await previewVesselScaffold(REQUEST)).host).toBe('GitHub');
    expect(String(onlyCallArgs(fetchMock)[0])).toContain('/api/v1/vessels/scaffold/preview');
  });

  it('a refusal is an API error', async () => {
    stub(400, { Error: 'BadRequest', Message: 'Refused: name must be' });
    await expect(scaffoldVessel({ ...REQUEST, name: '../x' })).rejects.toBeInstanceOf(ApiError);
  });
});
