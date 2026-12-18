import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  approveHireRequest,
  configureClient,
  createEmployeeTemplate,
  deleteEmployeeTemplate,
  denyHireRequest,
  enumerateEmployeeTemplateLibrary,
  enumerateEmployeeTemplates,
  enumerateHireRequests,
  getEmployeeTemplate,
  getEmployeeTemplateLibraryEntry,
  getHireRequest,
  hireEmployee,
  importEmployeeTemplate,
  previewHire,
  setAuthToken,
  updateEmployeeTemplate,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

const HIRED = { Outcome: 'Hired', Employee: { Id: 'emp_1', Name: 'Analyst' }, Authority: [], Message: 'Hired Analyst (emp_1).' };

describe('hiring and employee templates', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['previews a hire', () => previewHire({ name: 'A' }), 'POST', '/api/v1/employees/hire/preview'],
    ['lists hire requests', () => enumerateHireRequests({ status: 'Pending' }), 'POST', '/api/v1/hire-requests/enumerate'],
    ['reads a hire request', () => getHireRequest('aap_1'), 'GET', '/api/v1/hire-requests/aap_1'],
    ['approves a hire request', () => approveHireRequest('aap_1', { reason: 'ok' }), 'POST', '/api/v1/hire-requests/aap_1/approve'],
    ['denies a hire request', () => denyHireRequest('aap_1', 'no'), 'POST', '/api/v1/hire-requests/aap_1/deny'],
    ['creates a template', () => createEmployeeTemplate({ name: 't', title: 'T', duties: ['Build'] }), 'POST', '/api/v1/employee-templates'],
    ['lists templates', () => enumerateEmployeeTemplates({ source: 'Library' }), 'POST', '/api/v1/employee-templates/enumerate'],
    ['reads a template', () => getEmployeeTemplate('etp_1'), 'GET', '/api/v1/employee-templates/etp_1'],
    ['changes a template', () => updateEmployeeTemplate('etp_1', { title: 'T2' }), 'PUT', '/api/v1/employee-templates/etp_1'],
    ['removes a template', () => deleteEmployeeTemplate('etp_1'), 'DELETE', '/api/v1/employee-templates/etp_1'],
    ['imports from the library', () => importEmployeeTemplate({ libraryName: 'qa-engineer' }), 'POST', '/api/v1/employee-templates/import'],
    ['lists the library', () => enumerateEmployeeTemplateLibrary(), 'POST', '/api/v1/employee-templates/library/enumerate'],
    ['reads a library role', () => getEmployeeTemplateLibraryEntry('qa-engineer'), 'GET', '/api/v1/employee-templates/library/qa-engineer'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(parsed.pathname + parsed.search).toBe(path);
    expect(init.method).toBe(method);
  });

  it('sends the hire as written and reads the result back in camel case', async () => {
    const fetchMock = stub(201, HIRED);
    const result = await hireEmployee({ name: 'Analyst', templateId: 'etp_1', authority: [{ kind: 'Dispatch', scopes: [{ kind: 'Vessel', value: 'vsl_1' }] }] });
    const [, init] = onlyCallArgs(fetchMock);
    expect(JSON.parse(String(init.body))).toMatchObject({ name: 'Analyst', templateId: 'etp_1', authority: [{ kind: 'Dispatch', scopes: [{ kind: 'Vessel', value: 'vsl_1' }] }] });
    expect(result).toMatchObject({ outcome: 'Hired', employee: { id: 'emp_1' } });
  });
});
