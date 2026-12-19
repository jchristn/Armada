import type { DeliveryPreferences, Memory, Report, StandingOrder, StandingOrderDetail, Wake } from 'armada-ai-client/types/models';

/** Standing orders, wakes, a brief, notes and delivery preferences for the screens of AG-5.25. */

export const order = (over: Partial<StandingOrder> = {}): StandingOrder => ({
  id: 'sor_1', tenantId: 'ten_1', employeeId: 'emp_exec', employeeName: 'Ada', state: 'Active', revision: 1, origin: 'Person', requestedByUserId: 'usr_1',
  createdByEmployeeId: null, currentIntervalMinutes: 30, nextDueUtc: new Date(Date.now() + 20 * 60000).toISOString(), lastWakeUtc: '2026-12-18T05:00:00Z',
  lastOutcome: 'Quiet', lastWakeId: 'wak_9', consecutiveFailures: 0, heldByWakeId: null, heldCondition: null, heldItemId: null, pausedReason: null, isHeld: false,
  createdUtc: '2026-12-01T00:00:00Z', lastUpdateUtc: '2026-12-18T05:00:00Z', ...over,
  definition: {
    title: 'Keep the nightly build green', objective: 'Look at the nightly build and repair what broke.', healthy: 'The last build passed.', mayDo: 'Dispatch one repair.', escalateTo: null,
    schedule: 'Interval', minIntervalMinutes: 30, maxIntervalMinutes: 240, cronExpression: null, timeZone: null, action: 'Wake', vesselId: null, pipeline: null, instructions: null, catchUp: 'Skip', ...over.definition,
  },
});

export const wake = (id: string, over: Partial<Wake> = {}): Wake => ({
  id, tenantId: 'ten_1', standingOrderId: 'sor_1', employeeId: 'emp_exec', dueUtc: '2026-12-18T04:00:00Z', source: 'Schedule', sourceReference: null, note: null, askedUtc: null, conversationId: null, missionId: null, isPrivate: false, state: 'Ended',
  outcome: 'Quiet', summary: null, condition: null, requestedNextUtc: null, attempt: 1, claimedBy: null, inboxItemId: null, turnId: null, voyageId: null, lineageId: null,
  requestedByUserId: null, intervalMinutes: 30, createdUtc: '2026-12-18T04:00:00Z', startedUtc: '2026-12-18T04:00:01Z', endedUtc: '2026-12-18T04:01:00Z', lastUpdateUtc: '2026-12-18T04:01:00Z', ...over,
});

/** A night: three quiet wakes, one that repaired the build, one quiet again. */
export const NIGHT: Wake[] = [
  wake('wak_5'), wake('wak_4', { outcome: 'Acted', summary: 'Repaired the build.', lineageId: 'lin_1' }), wake('wak_3'), wake('wak_2'), wake('wak_1'),
];

export const orderDetail = (over: Partial<StandingOrder> = {}, more: Partial<StandingOrderDetail> = {}): StandingOrderDetail => ({
  order: order(over), employeeName: 'Ada', minIntervalMinutes: 30, maxIntervalMinutes: 240, openWake: null, recentWakes: NIGHT, ...more,
});

export const brief = (over: Partial<Report> = {}): Report => ({
  id: 'rpt_1', tenantId: 'ten_1', employeeId: 'emp_exec', employeeName: 'Ada', kind: 'Brief', health: 'AtRisk', audience: 'Owner', title: 'A calm night, one repair',
  body: 'The nightly build broke at two and is green again.\n\n**Waiting for you:** the release date.', issues: ['The mirror is slow.'], decisions: ['Ship on Friday or Monday?'],
  metrics: [
    { name: 'acts_without_asking', label: 'Acts the organization took without asking since the last brief', value: 1204, unit: null, source: '/activity?source=agent-acts&decision=Allowed&createdAfter=2026-12-17T06%3A00%3A00Z', counted: true },
    { name: 'waiting_notice', label: 'Notices waiting for you', value: 2, unit: null, source: '/inbox?tier=Notice', counted: true },
    { name: 'coverage', label: 'Test coverage', value: 81.5, unit: '%', source: null, counted: false },
    { name: 'odd', label: 'Odd', value: 1, unit: null, source: '/no-such-page/1', counted: false },
  ],
  locale: 'en', lineageId: null, turnId: null, wakeId: 'wak_1', periodStartUtc: '2026-12-17T06:00:00Z', createdUtc: '2026-12-18T06:00:00Z', ...over,
});

export const preferences = (over: Partial<DeliveryPreferences> = {}): DeliveryPreferences => ({
  userId: 'usr_1', kinds: [], quietHours: null,
  tiers: [{ tier: 'Decision', mode: 'PushNow', isDefault: true }, { tier: 'Problem', mode: 'PushNow', isDefault: true }, { tier: 'Notice', mode: 'HeldForBrief', isDefault: true }], ...over,
});

export const note = (id: string, over: Partial<Memory> = {}): Memory => ({
  id, scope: 'TenantWide', type: 'Semantic', content: 'The build runs at two.', salience: 0.5, version: 1, sourceKind: 'Agent', tags: [], memoryScope: 'Employee', employeeId: 'emp_exec', pinned: true,
  createdUtc: '2026-12-01T00:00:00Z', lastUpdateUtc: '2026-12-02T00:00:00Z', ...over,
}) as Memory;
