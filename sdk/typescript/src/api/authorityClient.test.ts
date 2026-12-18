import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  ApiError,
  configureClient,
  ElevationRequiredError,
  enroll,
  enumerateAccountNotices,
  enumerateAgentActs,
  enumerateAuthority,
  exportAgentActs,
  getAgentAct,
  grantAuthority,
  markAccountNoticeSent,
  revokeAuthority,
  setAuthToken,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown, type = 'application/json') {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(typeof body === 'string' ? body : JSON.stringify(body), { status, headers: { 'Content-Type': type } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

const ITEM = { Id: 'aut_1', EmployeeId: 'emp_1', Kind: 'Dispatch', Scopes: [{ Kind: 'Vessel', Value: 'vsl_1' }], Delegable: true, State: 'Active', CreatedUtc: '2030-01-01T00:00:00Z' };

describe('authority, agent audit, account notices and enrollment', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ askPassword: null, checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['lists authority', () => enumerateAuthority('emp_1'), 'POST', '/api/v1/employees/emp_1/authority/enumerate'],
    ['revokes', () => revokeAuthority('emp_1', 'aut_1'), 'DELETE', '/api/v1/employees/emp_1/authority/aut_1'],
    ['lists the audit', () => enumerateAgentActs({ employeeId: 'emp_1' }), 'POST', '/api/v1/audit/agents/enumerate'],
    ['reads one act', () => getAgentAct('act_1'), 'GET', '/api/v1/audit/agents/act_1'],
    ['lists notices', () => enumerateAccountNotices(), 'POST', '/api/v1/account-notices/enumerate'],
    ['marks a notice sent', () => markAccountNoticeSent('ntc_1'), 'POST', '/api/v1/account-notices/ntc_1/sent'],
    ['enrolls', () => enroll({ code: 'abc' }), 'POST', '/api/v1/credentials/enroll'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, ITEM);
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(parsed.pathname + parsed.search).toBe(path);
    expect(init.method).toBe(method);
  });

  it('grants with PascalCase names and reads the item back in camel case', async () => {
    configureClient({ checkContract: false });
    const fetchMock = stub(201, ITEM);
    const item = await grantAuthority('emp_1', { kind: 'Dispatch', scopes: [{ kind: 'Vessel', value: 'vsl_1' }], delegable: true, reason: 'Ships' });
    const [, init] = onlyCallArgs(fetchMock);
    expect(JSON.parse(String(init.body))).toMatchObject({ Kind: 'Dispatch', Scopes: [{ Kind: 'Vessel', Value: 'vsl_1' }], Delegable: true, Reason: 'Ships' });
    expect(item).toMatchObject({ id: 'aut_1', kind: 'Dispatch', state: 'Active' });
  });

  it('sends the audit filters in the body and exports them as a query', async () => {
    let fetchMock = stub(200, { Objects: [], TotalRecords: 0 });
    await enumerateAgentActs({ employeeId: 'emp_1', decision: 'Refused', includeReads: true, maxResults: 5 });
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ MaxResults: 5, EmployeeId: 'emp_1', Decision: 'Refused', IncludeReads: true });
    vi.unstubAllGlobals();
    fetchMock = stub(200, 'Id,Tool\nact_1,dispatch\n', 'text/csv');
    const csv = await exportAgentActs({ employeeId: 'emp_1', tool: 'dispatch' });
    expect(csv).toContain('act_1,dispatch');
    expect(new URL(onlyCallArgs(fetchMock)[0], 'http://localhost').search).toBe('?employeeId=emp_1&tool=dispatch');
  });

  it('raises ElevationRequired as its own error, which is still an ApiError', async () => {
    configureClient({ checkContract: false, askPassword: null });
    stub(403, { Error: 'Forbidden', Message: 'Enter your password again', Data: { Code: 'ElevationRequired' } });
    const error = await grantAuthority('emp_1', { kind: 'Dispatch' }).catch((e: unknown) => e);
    expect(error).toBeInstanceOf(ElevationRequiredError);
    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).status).toBe(403);
    vi.unstubAllGlobals();
    stub(403, { Error: 'Forbidden', Message: 'No', Data: { Code: 'PersonOnly' } });
    const other = await revokeAuthority('emp_1', 'aut_1').catch((e: unknown) => e);
    expect(other).not.toBeInstanceOf(ElevationRequiredError);
  });
});
