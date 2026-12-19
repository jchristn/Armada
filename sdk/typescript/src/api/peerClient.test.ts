import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  acceptAgentCard,
  addRemoteEmployee,
  announceRemoteAgent,
  configureClient,
  enumeratePeers,
  getEmployeeMcpTool,
  getPeer,
  getRemoteEmployee,
  hireRemoteEmployee,
  offerEmployeeMcpTool,
  refreshRemoteAgentCard,
  registerPeer,
  removePeer,
  setAuthToken,
  updatePeer,
  withdrawEmployeeMcpTool,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('peers, remote employees and employee tools', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['registers a peer', () => registerPeer({ name: 'partner', duties: ['Judge'] }), 'POST', '/api/v1/a2a/peers'],
    ['lists peers', () => enumeratePeers({ state: 'Active' }), 'POST', '/api/v1/a2a/peers/enumerate'],
    ['reads a peer', () => getPeer('apr_1'), 'GET', '/api/v1/a2a/peers/apr_1'],
    ['changes a peer', () => updatePeer('apr_1', { tasksPerHour: 10 }), 'PUT', '/api/v1/a2a/peers/apr_1'],
    ['removes a peer', () => removePeer('apr_1'), 'DELETE', '/api/v1/a2a/peers/apr_1'],
    ['adds a remote employee', () => addRemoteEmployee({ protocol: 'A2A', endpoint: 'https://agent.example' }), 'POST', '/api/v1/remote-employees'],
    ['reads a remote employee', () => getRemoteEmployee('emp_1'), 'GET', '/api/v1/remote-employees/emp_1'],
    ['refreshes a card', () => refreshRemoteAgentCard('emp_1'), 'POST', '/api/v1/remote-employees/emp_1/refresh'],
    ['accepts a card', () => acceptAgentCard('emp_1', 'abc'), 'POST', '/api/v1/remote-employees/emp_1/accept-card'],
    ['hires an announced agent', () => hireRemoteEmployee('emp_1', { parentEmployeeId: 'emp_2' }), 'POST', '/api/v1/remote-employees/emp_1/hire'],
    ['announces an agent', () => announceRemoteAgent({ cardUrl: 'https://agent.example', lifetimeSeconds: 600 }), 'POST', '/api/v1/remote-employees/announcements'],
    ['reads an employee tool', () => getEmployeeMcpTool('emp_1'), 'GET', '/api/v1/employees/emp_1/mcp-tool'],
    ['offers an employee tool', () => offerEmployeeMcpTool('emp_1', { toolName: 'employee_reviewer' }), 'PUT', '/api/v1/employees/emp_1/mcp-tool'],
    ['withdraws an employee tool', () => withdrawEmployeeMcpTool('emp_1'), 'DELETE', '/api/v1/employees/emp_1/mcp-tool'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(decodeURIComponent(parsed.pathname + parsed.search)).toBe(decodeURIComponent(path));
    expect((init as RequestInit).method ?? 'GET').toBe(method);
  });

  it('sends the peer state filter in the body', async () => {
    const fetchMock = stub(200, { objects: [] });
    await enumeratePeers({ state: 'Suspended' });
    const [, init] = onlyCallArgs(fetchMock);
    expect(JSON.parse(String((init as RequestInit).body)).State).toBe('Suspended');
  });
});
