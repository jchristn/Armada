import { describe, expect, it } from 'vitest';
import { observedFirstResponseHint, stageTimeFormError, stageTimeFormFrom, stageTimePayload, emptyStageTimeForm } from './stageTime';
import { buildPipelineStagesPayload, emptyStageForm, pipelineStagesError, stageFormFromStage } from './pipelineStageTargets';
import { buildCaptainCreatePayload, buildCaptainPayload, captainFormError, captainFormFromCaptain } from './captainForm';
import type { Captain, PipelineStage } from 'armada-ai-client/types/models';

describe('stage time form', () => {
  it('reads stored values as seconds and minutes and writes them back as milliseconds', () => {
    const form = stageTimeFormFrom({ firstResponseTimeoutMs: 300000, stageBudgetMinutes: 20, overrunAction: 'WarnOnly' });
    expect(form).toEqual({ firstResponseSeconds: '300', stageBudgetMinutes: '20', overrunAction: 'WarnOnly' });
    expect(stageTimePayload(form)).toEqual({ firstResponseTimeoutMs: 300000, stageBudgetMinutes: 20, overrunAction: 'WarnOnly' });
  });

  it('sends blank fields as null so they inherit', () => {
    expect(stageTimePayload(emptyStageTimeForm())).toEqual({ firstResponseTimeoutMs: null, stageBudgetMinutes: null, overrunAction: null });
    expect(stageTimeFormError(emptyStageTimeForm())).toBeNull();
  });

  it('rejects out-of-range and non-whole values', () => {
    expect(stageTimeFormError({ ...emptyStageTimeForm(), firstResponseSeconds: '0' })).toMatch(/1 to 1800/);
    expect(stageTimeFormError({ ...emptyStageTimeForm(), firstResponseSeconds: '1801' })).toMatch(/1 to 1800/);
    expect(stageTimeFormError({ ...emptyStageTimeForm(), firstResponseSeconds: '2.5' })).toMatch(/1 to 1800/);
    expect(stageTimeFormError({ ...emptyStageTimeForm(), stageBudgetMinutes: '1441' })).toMatch(/1 to 1440/);
    expect(stageTimeFormError({ ...emptyStageTimeForm(), stageBudgetMinutes: '1440', firstResponseSeconds: '1800' })).toBeNull();
  });

  it('shows the observed hint only when there are samples', () => {
    expect(observedFirstResponseHint(null)).toBeNull();
    expect(observedFirstResponseHint({ subjectId: 'cpt_1', subjectKind: 'captain', window: 50, samples: 0, p50Ms: null, p95Ms: null, maxMs: null, computedUtc: '' })).toBeNull();
    expect(observedFirstResponseHint({ subjectId: 'cpt_1', subjectKind: 'captain', window: 50, samples: 12, p50Ms: 8400, p95Ms: 41200, maxMs: 60000, computedUtc: '' }))
      .toEqual({ p50Seconds: 8, p95Seconds: 41, samples: 12 });
  });
});

describe('stage time on pipeline stages', () => {
  const stage = (extra: Partial<PipelineStage> = {}): PipelineStage => ({ id: 's1', pipelineId: 'ppl_1', order: 1, employeeName: 'Worker', isOptional: false, description: null, requiresReview: false, reviewDenyAction: 'RetryStage', ...extra });

  it('round-trips a stage budget through the form and payload', () => {
    const payload = buildPipelineStagesPayload([stageFormFromStage(stage({ stageBudgetMinutes: 30, overrunAction: 'Fail' }))]);
    expect(payload[0]).toMatchObject({ stageBudgetMinutes: 30, overrunAction: 'Fail', firstResponseTimeoutMs: null });
  });

  it('names the stage whose stage time is invalid', () => {
    const bad = { ...emptyStageForm(), employeeName: 'Judge', stageTime: { ...emptyStageTimeForm(), stageBudgetMinutes: '0' } };
    expect(pipelineStagesError([emptyStageForm(), bad])).toEqual({ index: 2, message: expect.stringMatching(/1 to 1440/) });
  });
});

describe('stage time on the captain form', () => {
  const captain = { id: 'cpt_1', name: 'c1', runtime: 'ClaudeCode', firstResponseTimeoutMs: 120000, stageBudgetMinutes: null, overrunAction: null } as unknown as Captain;

  it('sends the stage time fields only when the form has them', () => {
    const withTime = buildCaptainPayload(captainFormFromCaptain(captain, { withStageTime: true }));
    expect(withTime).toMatchObject({ firstResponseTimeoutMs: 120000, stageBudgetMinutes: null, overrunAction: null });
    expect(withTime).not.toHaveProperty('stageTime');
    const without = buildCaptainPayload(captainFormFromCaptain(captain));
    expect(without).not.toHaveProperty('firstResponseTimeoutMs');
  });

  it('leaves unset fields out of a create body and refuses an invalid value', () => {
    const form = captainFormFromCaptain(captain, { withStageTime: true });
    const created = buildCaptainCreatePayload(form);
    expect(created).toHaveProperty('firstResponseTimeoutMs', 120000);
    expect(created).not.toHaveProperty('stageBudgetMinutes');
    expect(captainFormError({ ...form, stageTime: { ...form.stageTime!, firstResponseSeconds: '9999' } })).toBe('stageTimeInvalid');
  });
});
