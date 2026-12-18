import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  configureClient,
  connectTeams,
  disconnectTeams,
  enumerateTeamConnections,
  findEmployees,
  getAgentCard,
  getEmployeeSkills,
  getTeamConnection,
  lintAgentCard,
  setAuthToken,
  setEmployeeSkills,
  updateAgentCard,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('directory, Agent Cards, employee skills and team connections', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['searches the directory', () => findEmployees({ duty: 'Judge', skill: 'Security review', maxResults: 5 }), 'GET', '/api/v1/directory?duty=Judge&skill=Security%20review&maxResults=5'],
    ['reads a card', () => getAgentCard('emp_1'), 'GET', '/api/v1/employees/emp_1/agent-card'],
    ['overrides a card', () => updateAgentCard('emp_1', { description: 'Reviews payments' }), 'PUT', '/api/v1/employees/emp_1/agent-card'],
    ['lints a card', () => lintAgentCard('emp_1'), 'GET', '/api/v1/employees/emp_1/agent-card/lint'],
    ['reads employee skills', () => getEmployeeSkills('emp_1'), 'GET', '/api/v1/employees/emp_1/skills'],
    ['sets employee skills', () => setEmployeeSkills('emp_1', ['skl_1']), 'PUT', '/api/v1/employees/emp_1/skills'],
    ['connects teams', () => connectTeams({ firstEmployeeId: 'emp_1', secondEmployeeId: 'emp_2' }), 'POST', '/api/v1/team-connections'],
    ['lists connections', () => enumerateTeamConnections({ employeeId: 'emp_1' }), 'POST', '/api/v1/team-connections/enumerate'],
    ['reads a connection', () => getTeamConnection('tcn_1'), 'GET', '/api/v1/team-connections/tcn_1'],
    ['disconnects teams', () => disconnectTeams('tcn_1'), 'DELETE', '/api/v1/team-connections/tcn_1'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(decodeURIComponent(parsed.pathname + parsed.search)).toBe(decodeURIComponent(path));
    expect(init.method).toBe(method);
  });

  it('sends the connection filter in the body and reads entries in camel case', async () => {
    let fetchMock = stub(200, { Objects: [], TotalRecords: 0 });
    await enumerateTeamConnections({ employeeId: 'emp_1', maxResults: 5 });
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ MaxResults: 5, EmployeeId: 'emp_1' });
    vi.unstubAllGlobals();
    fetchMock = stub(200, { Objects: [{ EmployeeId: 'emp_2', Name: 'Ada', Reach: { Kind: 'ThroughManager', ViaEmployeeName: 'Grace', Text: 'Ask Grace' } }], TotalRecords: 1 });
    const page = await findEmployees({ text: 'payments' });
    expect(page.objects[0]).toMatchObject({ employeeId: 'emp_2', name: 'Ada', reach: { kind: 'ThroughManager', viaEmployeeName: 'Grace' } });
  });

  it('sends the skill list as Skills', async () => {
    const fetchMock = stub(200, { EmployeeId: 'emp_1', Attached: [], Reaching: [] });
    await setEmployeeSkills('emp_1', ['skl_1', 'Security review']);
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toMatchObject({ skills: ['skl_1', 'Security review'] });
  });
});
