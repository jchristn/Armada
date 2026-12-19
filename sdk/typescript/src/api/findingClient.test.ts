import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { configureClient, disposeFinding, enumerateFindings, getFinding, reopenFinding, setAuthToken, verifyFinding } from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function sent(init: RequestInit): Record<string, unknown> {
  const body = JSON.parse(String(init.body)) as Record<string, unknown>;
  return Object.fromEntries(Object.entries(body).map(([key, value]) => [key.toLowerCase(), value]));
}

describe('findings', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  it('pages findings with the filters in the body', async () => {
    const fetchMock = stub(200, { Objects: [{ Id: 'fnd_1', State: 'Open', Severity: 'Blocking', AddresseeEmployeeId: 'emp_2' }], TotalRecords: 1 });
    const page = await enumerateFindings({ unsettledOnly: true, employeeId: 'emp_2', subjectKind: 'Plan' });
    const [url, init] = onlyCallArgs(fetchMock);
    expect(new URL(url, 'http://localhost').pathname).toBe('/api/v1/findings/enumerate');
    expect(sent(init)).toMatchObject({ unsettledonly: true, employeeid: 'emp_2', subjectkind: 'Plan' });
    expect(page.objects[0]).toMatchObject({ id: 'fnd_1', state: 'Open', severity: 'Blocking', addresseeEmployeeId: 'emp_2' });
  });

  it('reads a finding and its history', async () => {
    const fetchMock = stub(200, { Finding: { Id: 'fnd_1' }, Events: [{ Id: 'fne_1', Act: 'Filed', State: 'Open' }] });
    const detail = await getFinding('fnd_1');
    expect(new URL(onlyCallArgs(fetchMock)[0], 'http://localhost').pathname).toBe('/api/v1/findings/fnd_1');
    expect(detail.events[0]).toMatchObject({ act: 'Filed', state: 'Open' });
  });

  it.each([
    ['dispose', () => disposeFinding('fnd_1', { disposition: 'Fixed', commitHash: 'abc1234' }), { disposition: 'Fixed', commithash: 'abc1234' }],
    ['verify', () => verifyFinding('fnd_1'), {}],
    ['reopen', () => reopenFinding('fnd_1', { evidence: 'Still wrong.' }), { evidence: 'Still wrong.' }],
  ])('posts to %s', async (act, call, body) => {
    const fetchMock = stub(200, { Id: 'fnd_1', State: 'Answered' });
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    expect(new URL(url, 'http://localhost').pathname).toBe(`/api/v1/findings/fnd_1/${act}`);
    expect(init.method).toBe('POST');
    expect(sent(init)).toEqual(body);
  });
});
