import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { configureClient, createStandingApproval, enumerateStandingApprovals, revokeStandingApproval, setAuthToken } from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('standing approvals (auto-approve)', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['lists them', () => enumerateStandingApprovals(), 'POST', '/api/v1/standing-approvals/enumerate'],
    ['turns one on', () => createStandingApproval({ scope: 'Tenant', acts: ['CheckCommand'] }), 'POST', '/api/v1/standing-approvals'],
    ['revokes one', () => revokeStandingApproval('sap_1'), 'DELETE', '/api/v1/standing-approvals/sap_1'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    expect(new URL(url, 'http://localhost').pathname).toBe(path);
    expect(init.method).toBe(method);
  });

  it('sends the request in the server casing and reads the answer in camel case', async () => {
    const fetchMock = stub(200, { Id: 'sap_1', Scope: 'Employee', EmployeeId: 'emp_1', Acts: ['StoreCommand'], UseCount: 2, Active: true });
    const created = await createStandingApproval({ scope: 'Employee', employeeId: 'emp_1', acts: ['StoreCommand'], reason: 'why' });
    const [, init] = onlyCallArgs(fetchMock);
    expect(JSON.parse(String(init.body))).toEqual({ Scope: 'Employee', EmployeeId: 'emp_1', Acts: ['StoreCommand'], Reason: 'why' });
    expect(created).toMatchObject({ id: 'sap_1', employeeId: 'emp_1', acts: ['StoreCommand'], useCount: 2, active: true });
  });
});
