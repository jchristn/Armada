import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  approveEvaluationSet,
  configureClient,
  enumerateTrials,
  getEmployeeLocks,
  getTrial,
  listEvaluationSets,
  lockEmployee,
  moveEmployee,
  previewMove,
  previewRetire,
  previewRetune,
  restoreEmployee,
  retireEmployeeWithReason,
  retuneEmployee,
  setAuthToken,
  startTrial,
  stopTrial,
  unlockEmployee,
  withdrawEvaluationSet,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(status === 204 ? null : JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

const TRIAL = { Id: 'trl_1', EmployeeId: 'emp_1', Kind: 'Trial', State: 'Running', RevisionNumber: 4, CandidateRuns: 0, CreatedUtc: '2030-01-01T00:00:00Z' };

describe('tree operations, retunes, trials and evaluation sets', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['previews a move', () => previewMove('emp_1', { managerId: 'emp_2' }), 'POST', '/api/v1/employees/emp_1/move/preview'],
    ['moves', () => moveEmployee('emp_1', { managerId: 'emp_2' }), 'POST', '/api/v1/employees/emp_1/move'],
    ['previews a retirement', () => previewRetire('emp_1'), 'POST', '/api/v1/employees/emp_1/retire/preview'],
    ['retires', () => retireEmployeeWithReason('emp_1', { reason: 'Merged' }), 'POST', '/api/v1/employees/emp_1/retire'],
    ['restores', () => restoreEmployee('emp_1'), 'POST', '/api/v1/employees/emp_1/restore'],
    ['previews a retune', () => previewRetune('emp_1', { duties: ['Build'] }), 'POST', '/api/v1/employees/emp_1/retune/preview'],
    ['reads locks', () => getEmployeeLocks('emp_1'), 'GET', '/api/v1/employees/emp_1/locks'],
    ['locks', () => lockEmployee('emp_1', ['Ladder']), 'PUT', '/api/v1/employees/emp_1/locks'],
    ['unlocks some', () => unlockEmployee('emp_1', ['Ladder', 'Duties']), 'DELETE', '/api/v1/employees/emp_1/locks?fields=Ladder%2CDuties'],
    ['unlocks all', () => unlockEmployee('emp_1'), 'DELETE', '/api/v1/employees/emp_1/locks'],
    ['starts a trial', () => startTrial('emp_1', { revisionNumber: 4 }), 'POST', '/api/v1/employees/emp_1/trials'],
    ['lists trials', () => enumerateTrials({ employeeId: 'emp_1' }), 'POST', '/api/v1/trials/enumerate'],
    ['reads a trial', () => getTrial('trl_1'), 'GET', '/api/v1/trials/trl_1'],
    ['stops a trial', () => stopTrial('trl_1', 'Wrong idea'), 'POST', '/api/v1/trials/trl_1/stop'],
    ['lists evaluation sets', () => listEvaluationSets(), 'GET', '/api/v1/evaluation-sets'],
    ['approves an evaluation set', () => approveEvaluationSet('pack one'), 'PUT', '/api/v1/evaluation-sets/pack%20one'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, TRIAL);
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(parsed.pathname + parsed.search).toBe(path);
    expect(init.method).toBe(method);
  });

  it('retunes with a trial and sends camel case, which the server reads case-insensitively, and reads the result in camel case', async () => {
    const fetchMock = stub(200, { Preview: { Effect: 'StartsTrial', Refusals: [] }, Trial: TRIAL });
    const result = await retuneEmployee('emp_1', { instructions: 'Run the tests', trial: { kind: 'Trial', sharePercent: 50 } });
    const [, init] = onlyCallArgs(fetchMock);
    expect(JSON.parse(String(init.body))).toMatchObject({ instructions: 'Run the tests', trial: { kind: 'Trial', sharePercent: 50 } });
    expect(result.preview.effect).toBe('StartsTrial');
    expect(result.trial?.id).toBe('trl_1');
  });

  it('withdraws an evaluation set with no body back', async () => {
    const fetchMock = stub(204, null);
    await withdrawEvaluationSet('pack-one');
    const [url, init] = onlyCallArgs(fetchMock);
    expect(new URL(url, 'http://localhost').pathname).toBe('/api/v1/evaluation-sets/pack-one');
    expect(init.method).toBe('DELETE');
  });
});
