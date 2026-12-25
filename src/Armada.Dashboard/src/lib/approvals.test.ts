import { describe, expect, it } from 'vitest';
import { proposalRuleText, scopeText, whoCanAnswerText } from './approvals';

describe('whoCanAnswerText', () => {
  const approvers = [
    { kind: 'Person', id: 'usr_1', name: 'owner@armada', because: 'Owner of Ada' },
    { kind: 'Person', id: 'usr_2', name: 'admin@armada', because: 'Tenant admin' },
  ] as never;

  it('names who can answer for a person who cannot', () => {
    expect(whoCanAnswerText(approvers, 'usr_9')).toBe('owner@armada, admin@armada');
  });

  it('says nothing to an approver or when nobody is named', () => {
    expect(whoCanAnswerText(approvers, 'usr_2')).toBeNull();
    expect(whoCanAnswerText([], 'usr_9')).toBeNull();
    expect(whoCanAnswerText(null, 'usr_9')).toBeNull();
  });
});

describe('scopeText', () => {
  const t = (text: string) => text;
  it('names a duty as the duty lists do, not by its code', () => {
    expect(scopeText(t, [{ kind: 'Duty', value: 'ReviewUsability' }])).toBe('Duty: Review usability');
    expect(scopeText(t, [{ kind: 'Vessel', value: 'vsl_1' }], () => 'storefront')).toBe('Vessel: storefront');
  });
});

describe('proposalRuleText', () => {
  const t = (text: string, params?: Record<string, unknown>) => text.replace(/\{\{(\w+)\}\}/g, (_all, key: string) => String(params?.[key] ?? ''));
  it('names the place its permission does not reach, not "this place"', () => {
    const allow = { employeeId: 'emp_vp', employeeName: 'VP', kind: 'Hire', kindText: '', scopes: [{ kind: 'Duty', value: 'ReviewUsability' }], revokeHref: '', approvedBefore: 0, deniedBefore: 0 };
    expect(proposalRuleText(t, { reason: 'OutOfScope', missingKind: 'Hire', standingAllow: allow } as never)).toBe('Its permission "Add employees to its team" does not reach Duty: Review usability.');
    expect(proposalRuleText(t, { reason: 'OutOfScope', missingKind: 'Hire', standingAllow: { ...allow, scopes: [{ kind: 'Vessel', value: 'vsl_1' }] } } as never, () => 'storefront')).toBe('Its permission "Add employees to its team" does not reach Vessel: storefront.');
    expect(proposalRuleText(t, { reason: 'OutOfScope', missingKind: 'Hire', standingAllow: { ...allow, scopes: [{ kind: 'Vessel', value: 'vsl_1' }] } } as never)).toBe('Its permission "Add employees to its team" does not reach this place.'); // never a bare id
    expect(proposalRuleText(t, { reason: 'OutOfScope', missingKind: 'Hire' } as never)).toBe('Its permission "Add employees to its team" does not reach this place.');
  });

  it('names the place from the server, with no lookup of its own (the phone and VS Code)', () => {
    expect(proposalRuleText(t, { reason: 'OutOfScope', missingKind: 'Dispatch', missingPlace: [{ kind: 'Vessel', value: 'vsl_1', name: 'storefront' }] } as never)).toBe('Its permission "Start work" does not reach Vessel: storefront.');
    expect(proposalRuleText(t, { reason: 'OutOfScope', missingKind: 'Dispatch', missingPlace: [{ kind: 'Vessel', value: 'vsl_gone', name: null }] } as never)).toBe('Its permission "Start work" does not reach this place.'); // a record that is gone: never a bare id
  });
});
