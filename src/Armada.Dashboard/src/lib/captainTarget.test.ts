import { describe, expect, it } from 'vitest';
import {
  buildCaptainTarget, changeTargetMode, defaultStrict, describeCaptainTarget, emptyTargetDraft, targetDraftError,
  targetDraftFromTarget, targetToAssignment,
} from './captainTarget';

const t = (s: string, p?: Record<string, string | number | null | undefined>) => s.replace(/\{\{(\w+)\}\}/g, (_, k) => String(p?.[k] ?? ''));

describe('captain target drafts', () => {
  it('defaults Strict on for the login and runtime modes and off for a single captain and automatic', () => {
    expect(defaultStrict('login')).toBe(true);
    expect(defaultStrict('runtime')).toBe(true);
    expect(defaultStrict('lowestUsage')).toBe(true);
    expect(defaultStrict('captain')).toBe(false);
    expect(defaultStrict('auto')).toBe(false);
    expect(emptyTargetDraft('runtime').strict).toBe(true);
  });

  it('resets Strict to the new mode default when the mode changes, and keeps shared fields', () => {
    const draft = { ...emptyTargetDraft('runtime'), runtime: 'ClaudeCode', strict: false };
    const next = changeTargetMode(draft, 'lowestUsage');
    expect(next.strict).toBe(true);
    expect(next.runtime).toBe('ClaudeCode');
    expect(changeTargetMode(next, 'lowestUsage')).toBe(next);
  });

  it('validates the field each mode needs', () => {
    expect(targetDraftError(emptyTargetDraft('auto'))).toBeNull();
    expect(targetDraftError(emptyTargetDraft('captain'))).toBe('Choose a captain.');
    expect(targetDraftError(emptyTargetDraft('login'))).toBe('Choose a login.');
    expect(targetDraftError(emptyTargetDraft('runtime'))).toBe('Choose a runtime.');
    expect(targetDraftError(emptyTargetDraft('lowestUsage'))).toBe('Choose a runtime.');
  });

  it('builds the target for every mode', () => {
    expect(buildCaptainTarget(emptyTargetDraft('auto'))).toBeNull();
    expect(buildCaptainTarget(emptyTargetDraft('captain'))).toBeNull();
    expect(buildCaptainTarget({ ...emptyTargetDraft('captain'), captainId: 'cpt_1' })).toEqual({ kind: 'Captain', captainId: 'cpt_1', strict: false });
    expect(buildCaptainTarget({ ...emptyTargetDraft('login'), loginId: 'rlg_1' })).toEqual({ kind: 'Login', loginId: 'rlg_1', strict: true });
    expect(buildCaptainTarget({ ...emptyTargetDraft('runtime'), runtime: 'Codex', model: ' gpt-5 ' }))
      .toEqual({ kind: 'Runtime', runtime: 'Codex', model: 'gpt-5', strategy: 'FirstAvailable', strict: true });
    expect(buildCaptainTarget({ ...emptyTargetDraft('lowestUsage'), runtime: 'ClaudeCode' }))
      .toEqual({ kind: 'Runtime', runtime: 'ClaudeCode', strategy: 'MostRemainingAllowance', strict: true });
  });

  it('round-trips a stored target into a draft', () => {
    expect(targetDraftFromTarget(null).mode).toBe('auto');
    expect(targetDraftFromTarget({ kind: 'Login', loginId: 'rlg_1', strict: false })).toMatchObject({ mode: 'login', loginId: 'rlg_1', strict: false });
    expect(targetDraftFromTarget({ kind: 'Runtime', runtime: 'Codex', strategy: 'MostRemainingAllowance', strict: true })).toMatchObject({ mode: 'lowestUsage', runtime: 'Codex' });
    expect(targetDraftFromTarget({ kind: 'Runtime', runtime: 'Codex' })).toMatchObject({ mode: 'runtime', strict: false });
    expect(targetDraftFromTarget({ kind: 'Captain', captainId: 'cpt_1' })).toMatchObject({ mode: 'captain', captainId: 'cpt_1' });
  });

  it('turns a target into a voyage assignment', () => {
    expect(targetToAssignment('Worker', emptyTargetDraft('auto'))).toBeNull();
    expect(targetToAssignment('Judge', { ...emptyTargetDraft('lowestUsage'), runtime: 'Codex' }, 'Premium'))
      .toEqual({ employeeName: 'Judge', strictCaptain: true, fallbackTier: 'Premium', runtime: 'Codex', strategy: 'MostRemainingAllowance' });
    expect(targetToAssignment('Worker', { ...emptyTargetDraft('login'), loginId: 'rlg_1' })).toEqual({ employeeName: 'Worker', strictCaptain: true, loginId: 'rlg_1' });
    expect(targetToAssignment('Worker', { ...emptyTargetDraft('captain'), captainId: 'cpt_1' })).toEqual({ employeeName: 'Worker', strictCaptain: false, captainId: 'cpt_1' });
  });

  it('describes targets with names', () => {
    expect(describeCaptainTarget(null, t)).toBe('Automatic');
    expect(describeCaptainTarget({ kind: 'Runtime', runtime: 'ClaudeCode', strategy: 'MostRemainingAllowance', strict: true }, t)).toBe('Lowest usage of Claude Code (strict)');
    expect(describeCaptainTarget({ kind: 'Runtime', runtime: 'Codex', model: 'gpt-5' }, t)).toBe('Any Codex (gpt-5)');
    expect(describeCaptainTarget({ kind: 'Runtime', runtime: 'Codex', strategy: 'MostUsedAllowance' }, t)).toBe('Codex, drain one login first');
    expect(describeCaptainTarget({ kind: 'Login', loginId: 'rlg_1' }, t, { loginName: () => 'personal@example.com' })).toBe('Any captain on personal@example.com');
    expect(describeCaptainTarget({ kind: 'Captain', captainId: 'cpt_1' }, t)).toBe('Captain cpt_1');
  });
});
