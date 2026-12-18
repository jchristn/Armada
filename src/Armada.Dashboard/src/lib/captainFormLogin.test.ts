import { describe, expect, it } from 'vitest';
import type { Captain } from 'armada-ai-client/types/models';
import { buildCaptainCreatePayload, buildCaptainPayload, captainFormFromCaptain, emptyCaptainForm } from './captainForm';

describe('captain runtime login in the captain form (1.6.0)', () => {
  const bound = { id: 'cpt_1', name: 'claude-1', runtime: 'ClaudeCode', loginId: 'rlg_1' } as unknown as Captain;

  it('reads the login only when asked, so other forms leave the binding alone', () => {
    expect(captainFormFromCaptain(bound)).not.toHaveProperty('loginId');
    expect(captainFormFromCaptain(bound, { withLogin: true }).loginId).toBe('rlg_1');
    expect(buildCaptainPayload(captainFormFromCaptain(bound))).not.toHaveProperty('loginId');
  });

  it('sends the login on update, and an explicit null to return to the host default', () => {
    const form = captainFormFromCaptain(bound, { withLogin: true });
    expect(buildCaptainPayload(form).loginId).toBe('rlg_1');
    const cleared = buildCaptainPayload({ ...form, loginId: '' });
    expect(cleared).toHaveProperty('loginId');
    expect(cleared.loginId).toBeNull();
    expect(JSON.stringify(cleared)).toContain('"loginId":null');
    expect(buildCaptainPayload({ ...form, runtime: 'ApiEndpoint', loginId: 'rlg_1' }).loginId).toBeNull();
  });

  it('sends the login on create only when one is chosen', () => {
    const form = { ...emptyCaptainForm(), name: 'claude-2', runtime: 'ClaudeCode', loginId: '' };
    expect(buildCaptainCreatePayload(form)).not.toHaveProperty('loginId');
    expect(buildCaptainCreatePayload({ ...form, loginId: 'rlg_2' }).loginId).toBe('rlg_2');
    expect(buildCaptainCreatePayload(emptyCaptainForm())).not.toHaveProperty('loginId');
  });
});
