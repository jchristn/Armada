import { describe, expect, it } from 'vitest';
import type { Captain } from 'armada-ai-client/types/models';
import {
  EMPLOYEE_STRATEGIES, captainMatchesPriority, captainTierRank, employeeRoutingForm, employeeStrategyPayload,
  prioritySummary, validateEmployeePriorities,
} from './employeePriorities';
import { captainLoginSuffix } from '../components/shared/CaptainPicker';

describe('priority summary names', () => {
  it('shows captain and login names instead of ids when known', () => {
    const names = { captainName: (id: string) => (id === 'cpt_1' ? 'claude-1' : null), loginName: (id: string) => (id === 'rlg_1' ? 'personal@example.com' : null) };
    expect(prioritySummary({ runtime: 'ClaudeCode', captainId: 'cpt_1', loginId: 'rlg_1' }, names)).toBe('Claude Code / claude-1 / personal@example.com');
    expect(prioritySummary({ loginId: 'rlg_9' }, names)).toBe('rlg_9');
  });
});

const captain = (over: Partial<Captain>): Captain => ({ id: 'cpt_x', name: 'x', runtime: 'ClaudeCode', model: null, tier: null, active: true, loginId: null, ...over } as unknown as Captain);

describe('employee captain and login matchers (1.6.0)', () => {
  const captains = [
    captain({ id: 'cpt_a', loginId: 'rlg_personal' }),
    captain({ id: 'cpt_b', loginId: 'rlg_work' }),
    captain({ id: 'cpt_c', runtime: 'Codex', model: 'gpt-5.4-mini' }),
    captain({ id: 'cpt_d', runtime: 'Mux', runtimeOptionsJson: '{"endpoint":"Local"}' }),
    captain({ id: 'cpt_e', runtime: 'ApiEndpoint', modelEndpointId: 'mep_1' }),
    captain({ id: 'cpt_off', loginId: 'rlg_personal', active: false }),
  ];

  it('accepts a captain or login as the only matching field', () => {
    expect(validateEmployeePriorities([{ captainId: 'cpt_a' }])).toBeNull();
    expect(validateEmployeePriorities([{ loginId: 'rlg_work' }])).toBeNull();
    expect(validateEmployeePriorities([{}])).not.toBeNull();
    expect(prioritySummary({ runtime: 'ClaudeCode', loginId: 'rlg_work' })).toBe('Claude Code / rlg_work');
  });

  it('matches active captains on every field', () => {
    expect(captains.filter((c) => captainMatchesPriority(c, { loginId: 'rlg_personal' })).length).toBe(1);
    expect(captains.filter((c) => captainMatchesPriority(c, { runtime: 'ClaudeCode' })).length).toBe(2);
    expect(captains.filter((c) => captainMatchesPriority(c, { runtime: 'ClaudeCode', loginId: 'rlg_work' })).length).toBe(1);
    expect(captains.filter((c) => captainMatchesPriority(c, { runtime: 'Codex', loginId: 'rlg_work' })).length).toBe(0);
    expect(captains.filter((c) => captainMatchesPriority(c, { captainId: 'cpt_c', model: 'GPT-5.4-MINI' })).length).toBe(1);
    expect(captains.filter((c) => captainMatchesPriority(c, { runtime: 'Mux', endpoint: 'local' })).length).toBe(1);
    expect(captains.filter((c) => captainMatchesPriority(c, { runtime: 'ApiEndpoint', endpoint: 'mep_2' })).length).toBe(0);
    expect(captains.filter((c) => captainMatchesPriority(c, { runtime: 'ApiEndpoint' })).length).toBe(1);
  });

  it('estimates the tier floor from the explicit tier, the flagship default and the model name', () => {
    expect(captainMatchesPriority(captain({}), { minimumTier: 'Premium' })).toBe(true);
    expect(captainMatchesPriority(captain({ runtime: 'Codex', model: 'gpt-5.4-mini' }), { minimumTier: 'Standard' })).toBe(false);
    expect(captainMatchesPriority(captain({ model: 'claude-opus-5-5' }), { minimumTier: 'Premium' })).toBe(true);
    expect(captainMatchesPriority(captain({ runtime: 'Mux', model: 'qwen3:7b' }), { minimumTier: 'Standard' })).toBe(false);
    expect(captainMatchesPriority(captain({ tier: 'Economy' }), { minimumTier: 'Standard' })).toBe(false);
    expect(captainTierRank(captain({ runtime: 'Mux', model: 'mystery' }))).toBe(1);
  });

  it('carries the selection strategy, with null for the server setting', () => {
    expect(employeeRoutingForm().selectionStrategy).toBeNull();
    expect(employeeRoutingForm({ selectionStrategy: 'MostRemainingAllowance' }).selectionStrategy).toBe('MostRemainingAllowance');
    expect(employeeStrategyPayload('')).toBeNull();
    expect(employeeStrategyPayload('MostUsedAllowance')).toBe('MostUsedAllowance');
    expect(employeeStrategyPayload('Nonsense')).toBeNull();
    expect(EMPLOYEE_STRATEGIES).toEqual(['FirstAvailable', 'MostRemainingAllowance', 'MostUsedAllowance', 'Fastest']);
  });
});

describe('CaptainPicker login line', () => {
  const t = (s: string) => s;
  const summary = { id: 'rlg_1', name: 'Personal', runtime: 'ClaudeCode', hostName: 'Admiral', mode: 'ConfigDirectory' as const, accountEmail: 'personal@example.com', status: 'SignedIn' as const, active: true };

  it('adds the account after the captain, and marks a login that blocks it', () => {
    expect(captainLoginSuffix(captain({}), t)).toBe('');
    expect(captainLoginSuffix(captain({ login: summary }), t)).toBe(' · personal@example.com');
    expect(captainLoginSuffix(captain({ login: { ...summary, status: 'SignedOut' } }), t)).toBe(' · personal@example.com [Signed out]');
    expect(captainLoginSuffix(captain({ login: { ...summary, active: false } }), t)).toBe(' · personal@example.com [Inactive]');
  });
});
