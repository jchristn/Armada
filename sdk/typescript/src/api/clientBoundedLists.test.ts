import { getInbox, getVesselBranches, listCliPermissionRequests, listCliPermissionRules, listHarbors, listModelEndpoints, setAuthToken } from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function page(objects: unknown[], totalRecords: number, extra: Record<string, unknown> = {}) {
  return new Response(JSON.stringify({
    Success: true, TotalRecords: totalRecords, Objects: objects, ...extra,
  }), { status: 200, headers: { 'Content-Type': 'application/json' } });
}

describe('list helpers', () => {
  beforeEach(() => setAuthToken('tok'));
  afterEach(() => vi.unstubAllGlobals());

  it('the array-returning helpers follow the continuation token to the end, since they have no total to say what is missing', async () => {
    for (const call of [listHarbors, listModelEndpoints, getInbox, () => listCliPermissionRules()]) {
      const bodies: Array<Record<string, unknown>> = [];
      vi.stubGlobal('fetch', vi.fn().mockImplementation(async (_url: string, init: RequestInit) => {
        const body = JSON.parse(String(init.body)) as Record<string, unknown>;
        bodies.push(body);
        return body.ContinuationToken === 'next'
          ? page([{ Id: 'row_1000' }], 1001)
          : page(Array.from({ length: 1000 }, (_, i) => ({ Id: `row_${i}` })), 1001, { ContinuationToken: 'next' });
      }));
      expect(await call()).toHaveLength(1001);
      expect(bodies).toHaveLength(2);
      expect(bodies[0]).toMatchObject({ MaxResults: 1000 });
    }
  });

  it('getVesselBranches reads one page and reports the true branch count', async () => {
    const fetchMock = vi.fn().mockImplementation(async () => page(Array.from({ length: 1000 }, (_, i) => ({ Name: `b${i}` })), 1500, { VesselId: 'vsl_1', DefaultBranch: 'main' }));
    vi.stubGlobal('fetch', fetchMock);
    const result = await getVesselBranches('vsl_1');
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(result.branches).toHaveLength(1000);
    expect(result.branchCount).toBe(1500);
    expect(result.defaultBranch).toBe('main');
  });

  it('listCliPermissionRequests posts one page to the enumerate route with the size asked for', async () => {
    const fetchMock = vi.fn().mockResolvedValue(page([{ Id: 'cpr_1' }], 1));
    vi.stubGlobal('fetch', fetchMock);
    const { objects: rows } = await listCliPermissionRequests({ status: 'Pending', conversationId: 'ath_1', maxResults: 200 });
    expect(rows).toHaveLength(1);
    const [url, init] = onlyCallArgs(fetchMock) as [string, RequestInit];
    expect(url).toContain('/api/v1/cli-permissions/requests/enumerate');
    expect(init.method).toBe('POST');
    expect(JSON.parse(String(init.body))).toMatchObject({ Status: 'Pending', ConversationId: 'ath_1', MaxResults: 200 });
  });
});
