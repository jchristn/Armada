import { describe, expect, it } from 'vitest';
import type { Employee } from 'armada-ai-client/types/models';
import { translateTemplate } from '../i18n/runtime';
import { adviceByEmployee, authorityUseText, canDropOn, canPassDown, hireDefinitionLines, moveTargets, provenanceText, readToolArguments } from './organization';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
const e = (id: string, parentEmployeeId: string | null = null, status = 'Active') => ({ id, name: id, parentEmployeeId, status }) as unknown as Employee;

describe('organization', () => {
  it('says where an employee came from', () => {
    expect(provenanceText(t, { date: '12 March', hiredBy: 'VP of Product', directedBy: 'Joel' })).toBe('Hired by VP of Product on 12 March, directed by Joel');
    expect(provenanceText(t, { date: '12 March', hiredBy: 'VP of Product' })).toBe('Hired by VP of Product on 12 March');
    expect(provenanceText(t, { date: '12 March', createdBy: 'Joel' })).toBe('Created by Joel on 12 March');
    expect(provenanceText(t, { date: '12 March' })).toBe('Created on 12 March');
  });

  it('never offers a move under the employee itself, its team, its manager or a retired one', () => {
    const all = [e('a'), e('b', 'a'), e('c', 'b'), e('d'), e('r', null, 'Retired')];
    expect(moveTargets(all[1], all).map((x) => x.id)).toEqual(['d']);
    expect(canDropOn(all[1], all[3], all)).toBe(true);
    expect(canDropOn(all[1], all[2], all)).toBe(false);
    expect(canDropOn(all[1], all[0], all)).toBe(false);
    expect(canDropOn(all[1], all[4], all)).toBe(false);
  });

  it('groups advice, reads tool arguments in any case, and describes a hire', () => {
    const advice = adviceByEmployee([{ employeeId: 'a', kind: 'Idle' }, { employeeId: 'a', kind: 'CardLint' }, { employeeId: 'b', kind: 'NoCaptain' }] as never);
    expect(advice.get('a')?.map((x) => x.kind)).toEqual(['Idle', 'CardLint']);
    expect(readToolArguments<{ name: string }>('{"Name":"Ada"}')).toEqual({ name: 'Ada' });
    expect(readToolArguments('[1]')).toBeNull();
    expect(readToolArguments('not json')).toBeNull();
    expect(hireDefinitionLines({ name: 'Ada', duties: ['Build'], instructions: 'Go.' }, t, { manager: 'Lead' }).map((line) => line.label)).toEqual(['Name', 'Manager', 'Duties', 'Instructions']);
  });

  it('says how an authority item came about and whether it can be passed down', () => {
    expect(authorityUseText({ fromProposalId: 'prp_1', lastUsedUtc: null })).toEqual(['From an approval card', 'Never used']);
    expect(authorityUseText({ fromProposalId: null, lastUsedUtc: '2026-12-01T00:00:00Z' })).toEqual([]);
    expect(canPassDown({ delegable: true, state: 'Active' })).toBe(true);
    expect(canPassDown({ delegable: true, state: 'Revoked' })).toBe(false);
  });
});
