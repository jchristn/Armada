import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { configureClient, enumerateAgentTasks, getAgentTask, setAuthToken } from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('agent tasks', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  it('pages tasks with the filters in the body and reads them in camel case', async () => {
    const fetchMock = stub(200, { Objects: [{ Id: 'tsk_1', Kind: 'Mission', State: 'Working', EmployeeId: 'emp_2', CallerEmployeeId: 'emp_1', LineageId: 'lin_1' }], TotalRecords: 1 });
    const page = await enumerateAgentTasks({ status: 'Working', employeeId: 'emp_2', maxResults: 5 });
    const [url, init] = onlyCallArgs(fetchMock);
    expect(new URL(url, 'http://localhost').pathname).toBe('/api/v1/agent-tasks/enumerate');
    expect(init.method).toBe('POST');
    const body = JSON.parse(String(init.body)) as Record<string, unknown>;
    const sent = Object.fromEntries(Object.entries(body).map(([key, value]) => [key.toLowerCase(), value]));
    expect(sent).toMatchObject({ status: 'Working', employeeid: 'emp_2', maxresults: 5 });
    expect(page.objects[0]).toMatchObject({ id: 'tsk_1', kind: 'Mission', state: 'Working', employeeId: 'emp_2', callerEmployeeId: 'emp_1', lineageId: 'lin_1' });
  });

  it('reads one task by id', async () => {
    const fetchMock = stub(200, { Task: { Id: 'tsk_1', State: 'Completed' }, History: [] });
    await getAgentTask('tsk_1');
    const [url, init] = onlyCallArgs(fetchMock);
    expect(new URL(url, 'http://localhost').pathname).toBe('/api/v1/agent-tasks/tsk_1');
    expect(init.method).toBe('GET');
  });
});
