import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { clearBudget, configureClient, enumerateBudgets, getBudget, getLineageRetrospective, setAuthToken, setBudget } from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('budgets and retrospectives', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['sets a budget', () => setBudget({ scope: 'Tenant', measure: 'Tokens', period: 'Month', limit: 5, action: 'Warn' }), 'POST', '/api/v1/budgets'],
    ['lists budgets', () => enumerateBudgets(), 'POST', '/api/v1/budgets/enumerate'],
    ['reads a budget', () => getBudget('bdg_1'), 'GET', '/api/v1/budgets/bdg_1'],
    ['clears a budget', () => clearBudget('bdg_1'), 'DELETE', '/api/v1/budgets/bdg_1'],
    ['reads a retrospective', () => getLineageRetrospective('lin_1'), 'GET', '/api/v1/lineages/lin_1/retrospective'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    expect(new URL(url, 'http://localhost').pathname).toBe(path);
    expect(init.method).toBe(method);
  });

  it('reads how much is used in camel case', async () => {
    stub(200, { Objects: [{ Id: 'bdg_1', Scope: 'Tenant', Measure: 'Cost', Limit: 20, Status: { Used: 4.5, Limit: 20, Estimated: true, Reached: false, FreezeId: null } }], TotalRecords: 1 });
    const page = await enumerateBudgets({ scope: 'Tenant' });
    expect(page.objects[0]).toMatchObject({ id: 'bdg_1', measure: 'Cost', status: { used: 4.5, estimated: true, freezeId: null } });
  });

  it('reads the findings of a retrospective', async () => {
    stub(200, { Id: 'rtp_1', LineageId: 'lin_1', Final: true, Missions: 3, Findings: { Recorded: true, Total: 2, Upheld: 1 }, EmployeeIds: ['emp_1'] });
    expect(await getLineageRetrospective('lin_1')).toMatchObject({ id: 'rtp_1', final: true, missions: 3, findings: { recorded: true, upheld: 1 }, employeeIds: ['emp_1'] });
  });
});
