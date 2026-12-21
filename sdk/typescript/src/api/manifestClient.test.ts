import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  adoptCompanyStructure,
  ApiError,
  applyManifest,
  composePipeline,
  configureClient,
  enumerateManifestApplies,
  enumerateOrganizationAdvice,
  explainAssignment,
  exportManifest,
  getManifestApply,
  getOrganizationAdvice,
  previewCompanyStructure,
  previewManifest,
  previewStageResolution,
  revertManifest,
  suggestPipelines,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

const MANIFEST = 'apiVersion: armada.organization/v1\nkind: Organization\nemployees:\n  - name: Builder\n    duties: [Build]\n';
const APPLY = {
  Id: 'mfa_1', TenantId: 'ten_1', ApiVersion: 'armada.organization/v1', ManifestHash: 'abc', Status: 'Applied', CreatedUtc: '2030-01-01T00:00:00Z',
  Steps: [{ Order: 1, Kind: 'Create', EmployeeName: 'Builder', EmployeeId: 'emp_1', Line: 4, Changes: [{ Field: 'duties', After: 'Build' }], Outcome: 'Applied' }],
  Checklist: [{ Order: 1, Kind: 'Captain', Text: 'Add a captain named fast.', Employees: ['Builder'], Command: 'armada captain add fast' }],
};

describe('organization manifests, advice and stage resolution', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['exports everything', () => exportManifest(), 'GET', '/api/v1/organization/manifest'],
    ['exports a subtree', () => exportManifest({ employeeId: 'emp_1', name: 'Platform' }), 'GET', '/api/v1/organization/manifest?employeeId=emp_1&name=Platform'],
    ['previews', () => previewManifest({ manifest: MANIFEST }), 'POST', '/api/v1/organization/manifest/apply/preview'],
    ['applies', () => applyManifest({ manifest: MANIFEST }), 'POST', '/api/v1/organization/manifest/apply'],
    ['lists applies', () => enumerateManifestApplies(), 'POST', '/api/v1/organization/manifest/applies/enumerate'],
    ['reads an apply', () => getManifestApply('mfa_1'), 'GET', '/api/v1/organization/manifest/applies/mfa_1'],
    ['reverts', () => revertManifest('mfa_1', 'wrong file'), 'POST', '/api/v1/organization/manifest/applies/mfa_1/revert'],
    ['previews the company structure', () => previewCompanyStructure(), 'GET', '/api/v1/organization/company-structure'],
    ['adopts the company structure', () => adoptCompanyStructure({ dryRun: true }), 'POST', '/api/v1/organization/company-structure/adopt'],
    ['reads advice', () => getOrganizationAdvice({ kind: 'Idle', maxResults: 10 }), 'GET', '/api/v1/organization/advice?maxResults=10&kind=Idle'],
    ['lists advice', () => enumerateOrganizationAdvice({ kind: 'NoCaptain' }), 'POST', '/api/v1/organization/advice/enumerate'],
    ['previews stage resolution', () => previewStageResolution('Full Review', { dispatchingEmployee: 'Head of Platform' }), 'POST', '/api/v1/pipelines/Full%20Review/resolution/preview'],
    ['composes a pipeline', () => composePipeline({ stages: [{ duty: 'Build' }, { duty: 'Judge' }] }), 'POST', '/api/v1/pipelines/compose'],
    ['previews a composition', () => composePipeline({ stages: [{ duty: 'Build' }] }, true), 'POST', '/api/v1/pipelines/compose?preview=true'],
    ['suggests pipelines', () => suggestPipelines({ title: 'Parser' }), 'POST', '/api/v1/pipelines/suggest'],
    ['explains an assignment', () => explainAssignment('msn_1'), 'GET', '/api/v1/missions/msn_1/assignment'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, APPLY);
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(parsed.pathname + parsed.search).toBe(path);
    expect(init.method).toBe(method);
  });

  it('applies with the request names and reads the apply back in camel case', async () => {
    const fetchMock = stub(201, APPLY);
    const apply = await applyManifest({ manifest: MANIFEST, reason: 'New team', grantAuthority: true, only: ['Builder'] });
    const [, init] = onlyCallArgs(fetchMock);
    expect(JSON.parse(String(init.body))).toMatchObject({ manifest: MANIFEST, reason: 'New team', grantAuthority: true, only: ['Builder'] });
    expect(apply).toMatchObject({ id: 'mfa_1', status: 'Applied', steps: [{ kind: 'Create', line: 4, outcome: 'Applied' }], checklist: [{ kind: 'Captain', command: 'armada captain add fast' }] });
  });

  it('surfaces ManifestInvalid with the lines', async () => {
    stub(400, { Error: 'BadRequest', Message: 'The manifest does not validate:\nline 3: Unknown field naem.', Data: { Code: 'ManifestInvalid', Errors: [{ Line: 3, Column: 5, Path: 'employees[0]', Message: 'Unknown field naem.' }] } });
    const error = await applyManifest({ manifest: 'apiVersion: armada.organization/v1\nemployees:\n  - naem: x\n' }).catch((e: unknown) => e);
    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).status).toBe(400);
    expect((error as ApiError).message).toContain('line 3');
  });
});
