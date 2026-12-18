import { describe, expect, it } from 'vitest';
import { whoCanAnswerText } from './approvals';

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
