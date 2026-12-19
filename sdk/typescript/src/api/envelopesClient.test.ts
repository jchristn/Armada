import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { configureClient, getEmployeeEnvelopes, getPlanFit, previewPlanFit, setAuthToken, setEmployeeEnvelope, setSliceTarget } from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

const REPORT = {
  PlanId: null,
  ContractVersion: 5,
  Fits: false,
  Result: 'TooLarge',
  Slices: [{ Slice: 1, Result: 'TooLarge', Estimate: { files: 9 }, Reasons: ['Estimated 9 files, over the limit of 3.'] }],
  Findings: [{ Slice: 1, Field: 'missions[1].estimate', Code: 'TooLarge', Message: 'too large' }],
  ContractErrors: [],
  Summary: '0 of 1 slice(s) fit, 1 too large, 1 finding(s).',
};

describe('envelopes and the fit check', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  it('reads the configured and measured envelopes', async () => {
    const fetchMock = stub(200, { EmployeeId: 'emp_1', EmployeeName: 'Engineer', Configured: [{ Duty: 'Build', Tier: 'Economy', MaxFiles: 3 }], Measured: [{ SizeBand: 'Small', SampleCount: 10 }] });
    const view = await getEmployeeEnvelopes('emp_1');
    expect(view.configured[0]?.maxFiles).toBe(3);
    expect(view.measured[0]?.sampleCount).toBe(10);
    expect(String(onlyCallArgs(fetchMock)[0])).toContain('/api/v1/employees/emp_1/envelopes');
  });

  it('sets an envelope for one scope', async () => {
    const fetchMock = stub(200, { EmployeeId: 'emp_1', EmployeeName: 'Engineer', Configured: [], Measured: [] });
    await setEmployeeEnvelope('emp_1', { duty: 'Build', tier: 'Economy', maxFiles: 3 });
    const [, init] = onlyCallArgs(fetchMock);
    expect(init.method).toBe('PUT');
    expect(JSON.parse(String(init.body))).toEqual({ duty: 'Build', tier: 'Economy', maxFiles: 3 });
  });

  it('previews the fit of a plan, with the finding naming the slice and the field', async () => {
    const fetchMock = stub(200, REPORT);
    const report = await previewPlanFit({ plan: { contractVersion: 5, missions: [{ title: 'A', description: 'd', estimate: { files: 9 } }] }, vesselId: 'vsl_1' });
    expect(report.fits).toBe(false);
    expect(report.findings[0]?.field).toBe('missions[1].estimate');
    expect(report.slices[0]?.estimate?.files).toBe(9);
    expect(String(onlyCallArgs(fetchMock)[0])).toContain('/api/v1/plans/fit/preview');
  });

  it('reads the fit of a waiting plan', async () => {
    const fetchMock = stub(200, REPORT);
    expect((await getPlanFit('msn_1')).slices).toHaveLength(1);
    expect(String(onlyCallArgs(fetchMock)[0])).toContain('/api/v1/plans/msn_1/fit');
  });

  it('changes the target of a slice', async () => {
    const fetchMock = stub(200, REPORT);
    await setSliceTarget('msn_1', 2, { tier: 'Premium', reason: 'Hard part' });
    const [url, init] = onlyCallArgs(fetchMock);
    expect(String(url)).toContain('/api/v1/plans/msn_1/slices/2/target');
    expect(init.method).toBe('PUT');
  });
});
