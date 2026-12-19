import { afterEach, describe, expect, it, vi } from 'vitest';
import {
  createEmployee,
  enumerateEmployeeRevisions,
  enumerateEmployees,
  getEmployee,
  getEmployeeByName,
  getEmployeeDuties,
  getEmployeeTrackRecord,
  getEmployeeRevision,
  getOrganizationSubtree,
  getOrganizationTree,
  previewEmployeePriorities,
  retireEmployee,
  rollbackEmployee,
  runReviewerBattery,
  setAuthToken,
  updateEmployee,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockResolvedValue(
    new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }),
  );
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

const EMPLOYEE = { Id: 'emp_1', Name: 'Builder', Status: 'Active', Duties: ['Build'], ParentEmployeeId: null };

describe('employee client', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['reads by id', () => getEmployee('emp_1'), 'GET', '/api/v1/employees/emp_1'],
    ['escapes a name', () => getEmployeeByName('Head of R&D'), 'GET', '/api/v1/employees/by-name/Head%20of%20R%26D'],
    ['retires', () => retireEmployee('emp_1'), 'DELETE', '/api/v1/employees/emp_1'],
    ['names a successor', () => retireEmployee('emp_1', 'emp_2'), 'DELETE', '/api/v1/employees/emp_1?successorId=emp_2'],
    ['reads duties', () => getEmployeeDuties('emp_1'), 'GET', '/api/v1/employees/emp_1/duties'],
    ['reads the track record', () => getEmployeeTrackRecord('emp_1'), 'GET', '/api/v1/employees/emp_1/track-record'],
    ['previews a reviewer battery', () => runReviewerBattery({ employees: ['emp_1'], runCount: 3, preview: true }), 'POST', '/api/v1/battery/reviewer-runs'],
    ['starts a reviewer battery', () => runReviewerBattery(), 'POST', '/api/v1/battery/reviewer-runs'],
    ['lists revisions', () => enumerateEmployeeRevisions('emp_1'), 'POST', '/api/v1/employees/emp_1/revisions/enumerate'],
    ['reads a revision', () => getEmployeeRevision('emp_1', 3), 'GET', '/api/v1/employees/emp_1/revisions/3'],
    ['rolls back', () => rollbackEmployee('emp_1', 3), 'POST', '/api/v1/employees/emp_1/revisions/3/rollback'],
    ['reads every tree', () => getOrganizationTree(), 'GET', '/api/v1/organization/tree'],
    ['pages trees', () => getOrganizationTree({ maxResults: 5, skip: 5, includeRetired: true }), 'GET', '/api/v1/organization/tree?maxResults=5&skip=5&includeRetired=true'],
    ['reads one tree', () => getOrganizationSubtree('emp_1'), 'GET', '/api/v1/organization/tree/emp_1'],
    ['previews priorities', () => previewEmployeePriorities({ employee: 'Builder' }), 'POST', '/api/v1/captain-selection/employee-priorities/preview'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, EMPLOYEE);
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(parsed.pathname + parsed.search).toBe(path);
    expect(init.method).toBe(method);
  });

  it('sends an explicit null, so a manager can be cleared, and the reason', async () => {
    const fetchMock = stub(200, EMPLOYEE);
    await updateEmployee('emp_1', { parentEmployeeId: null, reason: 'Now a root' });
    const [, init] = onlyCallArgs(fetchMock);
    expect(init.method).toBe('PUT');
    expect(JSON.parse(String(init.body))).toEqual({ parentEmployeeId: null, reason: 'Now a root' });
  });

  it('creates an employee and reads the reply with camel-case names', async () => {
    stub(201, EMPLOYEE);
    const created = await createEmployee({ name: 'Builder', duties: ['Build'] });
    expect(created).toMatchObject({ id: 'emp_1', duties: ['Build'], parentEmployeeId: null });
  });

  it('sends the filters in the body', async () => {
    const fetchMock = stub(200, { TotalRecords: 1, Objects: [EMPLOYEE] });
    const page = await enumerateEmployees({ maxResults: 5, duty: 'Build', excludeRetired: true });
    const [, init] = onlyCallArgs(fetchMock);
    expect(JSON.parse(String(init.body))).toEqual({ maxResults: 5, duty: 'Build', excludeRetired: true });
    expect(page.objects[0].name).toBe('Builder');
  });
});
