import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { clearGuardLimit, configureClient, enumerateGuardEvents, getEffectiveGuards, getGuards, setAuthToken, setGuardLimit, settleFreeze } from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('guards', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string, unknown?][] = [
    ['reads the table', () => getGuards(), 'GET', '/api/v1/guards'],
    ['sets a limit', () => setGuardLimit({ setting: 'lineageWork', limit: 400 }), 'PUT', '/api/v1/guards', { setting: 'lineageWork', limit: 400 }],
    ['clears a team limit', () => clearGuardLimit('lineageWork', 'emp_1'), 'DELETE', '/api/v1/guards/lineageWork?employeeId=emp_1'],
    ['explains one guard', () => getEffectiveGuards({ guard: 'HopLimit', lineageId: 'lin_1' }), 'GET', '/api/v1/guards/effective?guard=HopLimit&lineageId=lin_1'],
    ['explains all', () => getEffectiveGuards(), 'GET', '/api/v1/guards/effective'],
    ['lists trips', () => enumerateGuardEvents({ guard: 'PingPong' }), 'POST', '/api/v1/guards/events/enumerate', { guard: 'PingPong' }],
    ['releases with a higher limit', () => settleFreeze('frz_1', { limit: 500 }), 'POST', '/api/v1/freezes/frz_1/release', { limit: 500 }],
    ['closes the lineage', () => settleFreeze('frz_1', { action: 'CloseLineage' }), 'POST', '/api/v1/freezes/frz_1/release', { action: 'CloseLineage' }],
  ];
  it.each(calls)('%s', async (_name, call, method, path, body) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock) as [string, RequestInit | undefined];
    expect(String(url).endsWith(path)).toBe(true);
    expect(init?.method ?? 'GET').toBe(method);
    if (body) expect(JSON.parse(String(init?.body))).toEqual(body);
  });

  it('reads an explanation', async () => {
    stub(200, { EmployeeId: null, LineageId: 'lin_1', Guards: [{ Guard: 'LineageWork', Limits: [{ Setting: 'lineageWork', Limit: 200, Used: 3, Source: 'Server' }] }] });
    const answer = await getEffectiveGuards({ lineageId: 'lin_1' });
    expect(answer.guards[0].limits[0]).toMatchObject({ setting: 'lineageWork', limit: 200, used: 3, source: 'Server' });
  });

  it('a token is refused with PersonOnly', async () => {
    stub(403, { Error: 'Forbidden', Message: 'Only a signed-in person changes a guard.', Data: { Code: 'PersonOnly' } });
    await expect(setGuardLimit({ setting: 'lineageWork', limit: 4000 })).rejects.toMatchObject({ status: 403 });
  });
});
