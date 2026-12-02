import { describe, expect, it } from 'vitest';
import { buildTargetPreviewRequest, previewBlockAdvice, summarizePreview } from './captainTargetPreview';
import { buildPipelineStagesPayload, emptyStageForm, stageFormFromStage, stagesWithTarget } from './pipelineStageTargets';
import { emptyTargetDraft } from './captainTarget';
import type { Captain, CaptainSelectionPreview, PipelineStage, RuntimeLogin } from '../types/models';

const captains = [
  { id: 'cpt_a', name: 'claude-1', runtime: 'ClaudeCode', loginId: 'rlg_p', login: null },
  { id: 'cpt_b', name: 'claude-2', runtime: 'ClaudeCode', loginId: null, login: { id: 'rlg_w', name: 'Work', runtime: 'ClaudeCode', hostName: 'Admiral', mode: 'ConfigDirectory', accountEmail: 'work@example.net', status: 'SignedIn', active: true } },
] as unknown as Captain[];
const logins = [{ id: 'rlg_p', name: 'Personal', accountEmail: 'personal@example.com' }] as RuntimeLogin[];

function preview(extra: Partial<CaptainSelectionPreview>): CaptainSelectionPreview {
  return { missionId: '', mode: 'Enforce', strategy: 'FirstAvailable', evaluatedUtc: '', reasonCode: 'SelectedByRouting', candidates: { success: true, pageNumber: 1, pageSize: 5, totalPages: 1, totalRecords: 0, totalMs: 0, objects: [] }, ...extra };
}

describe('target preview request', () => {
  it('is null for an incomplete draft and drops the wildcard persona', () => {
    expect(buildTargetPreviewRequest(emptyTargetDraft('login'))).toBeNull();
    expect(buildTargetPreviewRequest({ ...emptyTargetDraft('login'), loginId: 'rlg_p' }, { persona: '*' })).toEqual({ target: { kind: 'Login', loginId: 'rlg_p', strict: true }, pageSize: 5 });
    expect(buildTargetPreviewRequest(emptyTargetDraft('auto'), { persona: 'Judge', vesselId: 'vsl_1' })).toEqual({ target: null, pageSize: 5, persona: 'Judge', vesselId: 'vsl_1' });
  });
});

describe('preview summary', () => {
  it('names the captain, login, allowance and runner-up', () => {
    const s = summarizePreview(preview({ actualCaptainId: 'cpt_a', runnerUpCaptainId: 'cpt_b', selectedBand: 'Constrained', selectedAvailablePercent: 12 }), captains, logins);
    expect(s).toMatchObject({ kind: 'selected', captainName: 'claude-1', loginText: 'personal@example.com', runtime: 'Claude Code', band: 'Constrained', availablePercent: 12, runnerUpName: 'claude-2' });
  });

  it('uses the captain login summary and candidate rows when the preview omits fields', () => {
    const s = summarizePreview(preview({ hypotheticalCaptainId: 'cpt_b', candidates: { success: true, pageNumber: 1, pageSize: 5, totalPages: 1, totalRecords: 1, totalMs: 0, objects: [
      { captainId: 'cpt_b', captainName: 'claude-2', captainAvailable: true, band: 'Comfortable', reasonCode: '', canSelect: true, availablePercent: 80, rank: 1, actualSelection: false, hypotheticalSelection: true },
    ] } }), captains, logins);
    expect(s).toMatchObject({ kind: 'selected', loginText: 'work@example.net', band: 'Comfortable', availablePercent: 80, runnerUpName: null });
  });

  it('is blocked without a captain', () => {
    expect(summarizePreview(preview({ reasonCode: 'NoEligibleCaptain' }), captains, logins)).toMatchObject({ kind: 'blocked', captainName: null, reasonCode: 'NoEligibleCaptain' });
  });

  it('gives a fix for each blocking reason', () => {
    expect(previewBlockAdvice('LoginSignedOut').fixTo).toBe('/captains?tab=logins');
    expect(previewBlockAdvice('LoginCooldown').text).toMatch(/cooling down/);
    expect(previewBlockAdvice('LoginMismatch').fixTo).toBe('/captains');
    expect(previewBlockAdvice('CaptainConcurrencyLimit').fixTo).toBeNull();
    expect(previewBlockAdvice('Other').text).toMatch(/No matching captain/);
  });
});

describe('pipeline stage targets', () => {
  const stage = (id: string, order: number, extra: Partial<PipelineStage> = {}): PipelineStage => ({ id, pipelineId: 'ppl_1', order, personaName: order === 1 ? 'Worker' : 'Judge', isOptional: false, description: null, requiresReview: false, reviewDenyAction: 'RetryStage', ...extra });

  it('round-trips a stage target through the form and payload', () => {
    const target = { kind: 'Runtime' as const, runtime: 'Codex', strategy: 'MostRemainingAllowance' as const, strict: true };
    expect(stageFormFromStage(stage('s1', 1, { captainTarget: target })).captainTarget).toEqual(target);
    expect(buildPipelineStagesPayload([{ ...emptyStageForm(), personaName: ' Judge ', captainTarget: target }, emptyStageForm()]))
      .toEqual([{ personaName: 'Judge', isOptional: false, description: null, requiresReview: false, reviewDenyAction: 'RetryStage', order: 1, captainTarget: target, firstResponseTimeoutMs: null, stageBudgetMinutes: null, overrunAction: null }]);
  });

  it('replaces only one stage target and keeps the order', () => {
    const target = { kind: 'Login' as const, loginId: 'rlg_p', strict: true };
    const payload = stagesWithTarget([stage('s2', 2), stage('s1', 1)], 's2', target);
    expect(payload.map((p) => [p.personaName, p.order, p.captainTarget])).toEqual([['Worker', 1, null], ['Judge', 2, target]]);
  });
});
