import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  configureClient,
  enumerateToolServers,
  getToolServer,
  grantToolServer,
  listEmployeeToolGrants,
  listToolServers,
  probeToolServer,
  registerToolServer,
  removeToolServer,
  revokeToolServerGrant,
  setAuthToken,
  updateToolServer,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('tool servers and their grants', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['enumerates tool servers', () => enumerateToolServers({ maxResults: 5 }), 'POST', '/api/v1/tool-servers/enumerate'],
    ['lists tool servers', () => listToolServers({ maxResults: 5 }), 'GET', '/api/v1/tool-servers?maxResults=5'],
    ['reads one by name', () => getToolServer('docs'), 'GET', '/api/v1/tool-servers/docs'],
    ['registers one', () => registerToolServer({ name: 'docs', transport: 'Stdio', command: 'docs-mcp', effectClass: 'ReadOnly' }), 'POST', '/api/v1/tool-servers'],
    ['changes one', () => updateToolServer('tls_1', { allowedTools: ['search'] }), 'PUT', '/api/v1/tool-servers/tls_1'],
    ['removes one', () => removeToolServer('tls_1'), 'DELETE', '/api/v1/tool-servers/tls_1'],
    ['probes one', () => probeToolServer('tls_1'), 'POST', '/api/v1/tool-servers/tls_1/probe'],
    ['lists the grants of an employee', () => listEmployeeToolGrants('emp_1'), 'GET', '/api/v1/employees/emp_1/tool-grants'],
    ['grants one', () => grantToolServer('emp_1', 'docs'), 'POST', '/api/v1/employees/emp_1/tool-grants'],
    ['revokes one', () => revokeToolServerGrant('emp_1', 'docs'), 'DELETE', '/api/v1/employees/emp_1/tool-grants/docs'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(parsed.pathname + parsed.search).toBe(path);
    expect(init.method).toBe(method);
  });

  it('sends only the fields it was given, and reads the answer in camel case', async () => {
    const fetchMock = stub(200, { Id: 'tls_1', AllowedTools: ['search'], Health: 'Unknown' });
    const server = await updateToolServer('tls_1', { allowedTools: ['search'] });
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ allowedTools: ['search'] });
    expect(server.allowedTools).toEqual(['search']);
  });
});
