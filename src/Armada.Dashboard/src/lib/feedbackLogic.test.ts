import { describe, expect, it } from 'vitest';
import type { InboxItem, LineageDetail } from 'armada-ai-client/types/models';
import { translateTemplate } from '../i18n/runtime';
import { budgetDraftProblem, budgetPeriods, budgetRequest, emptyBudgetDraft } from './budgets';
import { DISPUTE_CHOICES, escalationAnswerText, findingCheckText, findingPlace, findingTitle, inboxRecordHref } from './feedback';
import { FREEZES_PATH } from './freezes';
import { canSwitchOff, GUARD_NAME_TEXT, guardShare, guardTripText, inboxTrip, lineageCounters } from './guards';
import { buildHands, layoutHands, PERSON_NODE } from './hands';
import { groupInbox, INBOX_KINDS, inboxActionLabel, splitInboxTiers } from './inboxKinds';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
const item = (kind: string, more: Partial<InboxItem> = {}): InboxItem => ({ kind, severity: 'Warning', title: kind, detail: '', entityType: null, entityId: `${kind}_1`, href: '/', ...more });
const limit = (setting: string, used: number | null, max: number, enabled = true) => ({ setting, unit: '', enabled, limit: max, source: 'Server' as const, sourceId: null, used });

describe('the words of findings, disputes and questions', () => {
  it('names a finding by its first line and its place', () => {
    expect(findingTitle({ id: 'fnd_1', scenario: '\n  It pays twice.\nMore' })).toBe('It pays twice.');
    expect(findingTitle({ id: 'fnd_1', scenario: ' ' })).toBe('fnd_1');
    expect(findingPlace({ file: 'a.ts', line: 4 })).toBe('a.ts:4');
    expect(findingPlace({ file: null, line: 4 })).toBeNull();
  });

  it('says what became of an answer', () => {
    expect(findingCheckText({ verification: 'Verified', state: 'Closed', disposition: 'Fixed' })).toBe('Accepted');
    expect(findingCheckText({ verification: 'Reopened', state: 'Disputed', disposition: 'Rejected' })).toBe('Not accepted');
    expect(findingCheckText({ verification: null, state: 'Closed', disposition: 'Deferred' })).toBe('Needed no check');
    expect(findingCheckText({ verification: null, state: 'Open', disposition: null })).toBeNull();
  });

  it('joins the option and the words of an answer', () => {
    const options = [{ label: 'Yes' }, { label: 'No' }];
    expect(escalationAnswerText({ options, answerOption: 2, answerText: 'Not in March.' })).toBe('No: Not in March.');
    expect(escalationAnswerText({ options, answerOption: 1, answerText: null })).toBe('Yes');
    expect(escalationAnswerText({ options, answerOption: null, answerText: 'Ask again.' })).toBe('Ask again.');
    expect(escalationAnswerText({ options, answerOption: null, answerText: null })).toBeNull();
  });

  it('offers a person four decisions, and never to pass a dispute up', () => {
    expect(DISPUTE_CHOICES.map((choice) => choice.decision)).toEqual(['Uphold', 'Overrule', 'AmendPlan', 'AmendSpecification']);
  });

  it('leads from an inbox item to its record', () => {
    expect(inboxRecordHref({ entityId: 'esc_1' })).toBe('/escalations/esc_1');
    expect(inboxRecordHref({ entityId: 'fnd_1' })).toBe('/findings/fnd_1');
    expect(inboxRecordHref({ entityId: 'msn_1' })).toBeNull();
  });
});

describe('the words of the guards', () => {
  it('explains a trip with its numbers', () => {
    expect(guardTripText(t, { guard: 'HopLimit', used: 9, limit: 8 })).toBe('This work was handed from agent to agent 9 times. The limit is 8.');
    for (const guard of Object.keys(GUARD_NAME_TEXT) as (keyof typeof GUARD_NAME_TEXT)[]) expect(guardTripText(t, { guard, used: 9, limit: 8 })).not.toMatch(/^A limit was reached|\{\{/);
  });

  it('counts a lineage as "Hop 5 of 8", the hands first, and leaves out what is off or not counted', () => {
    const guards = [
      { guard: 'LineageAge', limits: [limit('lineageAge', 3, 7), limit('objectiveAge', null, 30)] },
      { guard: 'LineageWork', limits: [limit('lineageWork', 19, 200, false)] },
      { guard: 'HopLimit', limits: [limit('hopLimit', 5, 8)] },
    ];
    expect(lineageCounters(t, { guards } as never).map((counter) => counter.text)).toEqual(['Hop 5 of 8', 'Day 3 of 7']);
    expect(lineageCounters(t, null)).toEqual([]);
  });

  it('marks a limit that is near or reached', () => {
    expect(guardShare(limit('hopLimit', 4, 8))?.level).toBe('ok');
    expect(guardShare(limit('hopLimit', 6, 8))?.level).toBe('near');
    expect(guardShare(limit('hopLimit', 9, 8))).toEqual({ share: 1, level: 'reached' });
    expect(guardShare(limit('hopLimit', null, 8))).toBeNull();
  });

  it('reads the trip an inbox item carries', () => {
    expect(inboxTrip({ messageParams: { guard: 'LineageWork', used: '201', limit: '200' } })).toEqual({ guard: 'LineageWork', used: 201, limit: 200 });
    expect(inboxTrip({ messageParams: { guard: 'Unknown', used: '1', limit: '1' } })).toBeNull();
    expect(inboxTrip({})).toBeNull();
  });

  it('never switches off the review rounds, nor a limit that follows another', () => {
    expect(canSwitchOff('hopLimit')).toBe(true);
    expect(canSwitchOff('judgeReworkRounds')).toBe(false);
    expect(canSwitchOff('objectiveAge')).toBe(false);
  });

  it('keeps the address of the freezes', () => expect(FREEZES_PATH).toBe('/server?tab=security&part=guards'));
});

describe('a budget draft', () => {
  it('suggests no amount and asks for one', () => {
    const draft = emptyBudgetDraft();
    expect(draft.limit).toBe('');
    expect(budgetDraftProblem(draft)).toBe('Enter an amount above zero.');
    expect(budgetDraftProblem({ ...draft, limit: '-1' })).toBe('Enter an amount above zero.');
    expect(budgetDraftProblem({ ...draft, limit: '1000' })).toBeNull();
    expect(budgetDraftProblem({ ...draft, scope: 'Employee', limit: '5' })).toBe('Choose what it is for.');
    expect(budgetDraftProblem({ ...draft, measure: 'Allowance', limit: '5' })).toBe('Choose the login.');
    expect(budgetDraftProblem({ ...draft, measure: 'Allowance', loginId: 'rlg_1', limit: '101' })).toBe('A share of a login is at most 100 percent.');
  });

  it('sends the login only for a share of one', () => {
    const request = budgetRequest({ ...emptyBudgetDraft(), limit: '12.5', measure: 'Cost', loginId: 'rlg_1', scopeId: 'left over', reason: ' ' });
    expect(request).toMatchObject({ scope: 'Tenant', scopeId: null, loginId: null, limit: 12.5, reason: null });
    expect(budgetPeriods('Allowance')).not.toContain('Total');
  });
});

describe('the graph of hands', () => {
  const lineage = { id: 'lin_1', rootKind: 'Person', rootEmployeeId: 'emp_a' } as LineageDetail['lineage'];
  const missions = [{ id: 'msn_1', employeeId: 'emp_b', hop: 2 }, { id: 'msn_2', employeeId: 'emp_b', hop: 3 }] as LineageDetail['missions'];

  it('starts at the person who asked, and counts repeated hands once', () => {
    const graph = buildHands({ lineage, missions });
    expect(graph.nodes[0].id).toBe(PERSON_NODE);
    expect(graph.edges).toEqual(expect.arrayContaining([
      expect.objectContaining({ from: PERSON_NODE, to: 'emp_a', kind: 'work' }),
      expect.objectContaining({ from: 'emp_a', to: 'emp_b', kind: 'work', count: 2 }),
    ]));
    expect(graph.nodes.find((node) => node.id === 'emp_b')?.hop).toBe(3);
  });

  it('draws a hand past a column below every box', () => {
    const graph = buildHands({ lineage, missions }, { escalations: [{ employeeId: 'emp_b' }] as never });
    const layout = layoutHands(graph);
    const floor = Math.max(...layout.boxes.map((box) => box.y));
    const up = layout.paths.find((path) => path.edge.kind === 'escalation')!;
    expect(up.edge.to).toBe(PERSON_NODE);
    expect(up.labelY).toBeGreaterThan(floor + 54);
    expect(up.labelY).toBeLessThan(layout.height);
  });
});

describe('the tiers of Needs You', () => {
  it('puts each of the five kinds in its tier', () => {
    const items = [item('escalation'), item('dispute'), item('guard_freeze'), item('lineage_renewal'), item('budget_warning'), item('failed'), item('model_alert', { tier: 'Notice' })];
    const tiers = splitInboxTiers(items);
    expect(tiers.decisions.map((i) => i.kind)).toEqual(['escalation', 'dispute', 'guard_freeze', 'lineage_renewal']);
    expect(tiers.problems.map((i) => i.kind)).toEqual(['failed']);
    expect(tiers.notices.map((i) => i.kind)).toEqual(['budget_warning', 'model_alert']);
    expect(inboxActionLabel(t, { kind: INBOX_KINDS.dispute })).toBe('Decide');
  });

  it('follows the tier the server gives, so a key that stops a release counts as a decision', () => {
    const items = [item('key_expiry', { tier: 'Decision' }), item('key_expiry', { tier: 'Notice' }), item('wake_attention', { tier: 'Decision' }), item('failed', { tier: 'Problem' })];
    const tiers = splitInboxTiers(items);
    expect(tiers.decisions.map((i) => i.kind)).toEqual(['key_expiry', 'wake_attention']);
    expect(tiers.problems.map((i) => i.kind)).toEqual(['failed']);
    expect(tiers.notices.map((i) => i.kind)).toEqual(['key_expiry']);
  });

  it('keeps a group together, and an item without one alone', () => {
    const groups = groupInbox([item('a', { groupKey: 'x' }), item('b'), item('c', { groupKey: 'x' }), item('d')]);
    expect(groups.map((group) => group.map((i) => i.kind))).toEqual([['a', 'c'], ['b'], ['d']]);
  });
});
