import { describe, expect, it } from 'vitest';
import type { StandingOrder, StandingOrderDefinition, Trigger, TriggerTestResult, Wake } from 'armada-ai-client/types/models';
import { translateTemplate } from '../i18n/runtime';
import { healthReasonText, metricLabel, reportHref, sourceLink } from './reports';
import { idleOrdersText, intervalPoints, intervalText, isListeningWake, nextWakeReason, nextWakeText, oneTimeWakeAsker, oneTimeWakeBody, oneTimeWakeError, oneTimeWakeNote, orderChanges, orderFields, orderlessWakeTitle, readCron, scheduleText, standingOrderBody, standingOrderForm, standingOrderFormError, triggersOf, wakeCauseText, wakeMoment, wasCancelled, writeCron } from './standingOrders';
import { isPrivateAddress, samplePayload, startedHref, targetKinds, testResultText, triggerBody, triggerForm, triggerFormError, webhookUrl } from './triggers';
import { rootHref } from './lineages';
import { executiveForm, executiveReadyText } from './executives';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
const definition = (over: Partial<StandingOrderDefinition> = {}): StandingOrderDefinition => ({
  title: 'Watch main', objective: 'Watch the main branch', healthy: null, mayDo: null, escalateTo: null, schedule: 'Interval', minIntervalMinutes: 30, maxIntervalMinutes: 1440, cronExpression: null, timeZone: null,
  action: 'Wake', vesselId: null, pipeline: null, instructions: null, catchUp: 'Skip', ...over,
});
const order = (over: Partial<StandingOrder> = {}) => ({ id: 'sor_1', state: 'Active', definition: definition(), currentIntervalMinutes: 120, lastOutcome: 'Quiet', isHeld: false, ...over }) as StandingOrder;
const bounds = { min: 30, max: 1440 };

describe('standing orders', () => {
  it('stops an order that wakes every minute, and says why and what to do instead', () => {
    const form = { ...standingOrderForm(null, 'emp_1'), objective: 'Look at the queue', minMinutes: '1' };
    expect(standingOrderFormError(form)).toMatch(/more often than every 5 minutes.*uses your allowance.*use a trigger/);
    expect(standingOrderFormError({ ...form, minMinutes: '5' })).toBeNull();
    expect(standingOrderFormError({ ...form, minMinutes: '60', maxMinutes: '30' })).toBe('The shortest time cannot be longer than the longest.');
    expect(standingOrderFormError({ ...form, minMinutes: '5', maxMinutes: '10081' })).toMatch(/every 7 days/);
    expect(standingOrderFormError({ ...form, minMinutes: '1.5' })).toMatch(/whole number/);
  });

  it('turns a day and a time into a cron expression and back, and keeps one that it cannot name', () => {
    expect(writeCron('weekdays', '08:05')).toBe('5 8 * * 1-5');
    expect(readCron('5 8 * * 1-5')).toEqual({ repeat: 'weekdays', time: '08:05' });
    expect(readCron('*/10 * * * *').repeat).toBe('custom');
    expect(readCron('61 8 * * *').repeat).toBe('custom');
    const form = { ...standingOrderForm(null, 'emp_1', bounds, 'Europe/Berlin'), objective: 'Brief me', schedule: 'Cron' as const, repeat: 'daily' as const, time: '07:30' };
    expect(standingOrderBody(form, null)).toMatchObject({ employeeId: 'emp_1', state: 'Active', schedule: 'Cron', cronExpression: '30 7 * * *', timeZone: 'Europe/Berlin' });
    expect(standingOrderBody({ ...form, start: false }, null).state).toBe('Draft');
    expect(scheduleText(t, definition({ schedule: 'Cron', cronExpression: '30 7 * * *', timeZone: 'Europe/Berlin' }))).toBe('Every day at 07:30 (Europe/Berlin)');
    expect(scheduleText(t, definition())).toBe('Every 30 minutes to 1 day');
    expect(scheduleText(t, definition({ schedule: 'Cron', cronExpression: '0 15 * * 5', timeZone: 'UTC' }))).toBe('Every Friday at 15:00 (UTC)');
    expect(scheduleText(t, definition({ schedule: 'Cron', cronExpression: '0 9 * * 0', timeZone: 'UTC' }))).toBe('Every Sunday at 09:00 (UTC)');
    expect(scheduleText(t, definition({ schedule: 'Cron', cronExpression: '0 9 * * 7', timeZone: 'UTC' }))).toBe('Every Sunday at 09:00 (UTC)');
    // The form names only Monday; another weekday stays an expression the form keeps as it is.
    expect(readCron('0 15 * * 5').repeat).toBe('custom');
  });

  it('says why the next wake comes when it does', () => {
    expect(nextWakeReason(t, order(), bounds)).toBe('It waits 2 hours, because it found nothing to do. Each quiet wake doubles the wait, up to 1 day.');
    expect(nextWakeReason(t, order({ lastOutcome: 'Failed' }), bounds)).toMatch(/because the last wake failed/);
    expect(nextWakeReason(t, order({ currentIntervalMinutes: 1440 }), bounds)).toBe('It waits 1 day, the longest it may.');
    expect(nextWakeReason(t, order({ isHeld: true }), bounds)).toMatch(/waits for an answer/);
    expect(nextWakeReason(t, order({ state: 'Paused' }), bounds)).toMatch(/until a person resumes it/);
    expect(nextWakeReason(t, order({ definition: definition({ schedule: 'Cron' }) }), bounds)).toMatch(/at the times you set/);
  });

  it('names what started a wake and what can start the next', () => {
    expect(wakeCauseText(t, { source: 'GitHub', employeeId: 'emp_1', sourceReference: null }, { trigger: 'storefront issues' })).toBe('The trigger storefront issues');
    expect(wakeCauseText(t, { source: 'Manual', employeeId: 'emp_1', sourceReference: null }, { person: 'joel' })).toBe('joel asked');
    expect(wakeCauseText(t, { source: 'Schedule', employeeId: 'emp_1', sourceReference: null })).toBe('Its schedule');
    const triggers = [{ id: 'a', enabled: true, standingOrderId: 'sor_1' }, { id: 'b', enabled: false, standingOrderId: 'sor_1' }, { id: 'c', enabled: true, standingOrderId: 'sor_2' }] as Trigger[];
    expect(triggersOf(order(), triggers).map((trigger) => trigger.id)).toEqual(['a']);
  });

  it('tells a wake that somebody cancelled from one that was passed over at its time', () => {
    const early = { source: 'Once', outcome: 'Skipped', startedUtc: null, endedUtc: '2026-12-19T10:00:00Z', dueUtc: '2026-12-19T12:00:00Z' } as Wake;
    expect([wasCancelled(early), wakeMoment(early)]).toEqual([true, early.endedUtc]);
    const late = { ...early, endedUtc: '2026-12-19T12:00:05Z' } as Wake;
    expect([wasCancelled(late), wakeMoment(late)]).toEqual([false, late.dueUtc]);
    expect(wasCancelled({ ...early, source: 'Schedule' } as Wake)).toBe(false);
  });

  it('names the draft order of a new executive, and only when there is one', () => {
    const order = standingOrderForm(null, 'emp_ada');
    expect(executiveReadyText({ ...executiveForm(), order: { ...order, start: false } }, 'Ada', t)).toBe('Ada is ready. Its standing order is a draft that you can start.');
    expect(executiveReadyText({ ...executiveForm(), order: { ...order, start: true } }, 'Ada', t)).toBe('Ada is ready.');
    expect(executiveReadyText(executiveForm(), 'Ada', t)).toBe('Ada is ready.');
  });

  it('shows only what a revision changed', () => {
    const changes = orderChanges(definition(), definition({ objective: 'Watch the main branch\nNever touch release', minIntervalMinutes: 60 }), t);
    expect(changes.map((change) => change.field)).toEqual(['What it watches or does', 'How often']);
    expect(changes[1]).toMatchObject({ before: 'Every 30 minutes to 1 day', after: 'Every 1 hour to 1 day' });
    expect(orderChanges(definition(), definition(), t)).toEqual([]);
  });

  it('writes lengths of time and orders the points of the chart', () => {
    expect([0, 1, 90, 1440, 1501].map((minutes) => intervalText(t, minutes))).toEqual(['0 minutes', '1 minute', '1 hour 30 minutes', '1 day', '1 day 1 hour 1 minute']);
    const wakes = [{ id: 'b', endedUtc: '2026-12-02T00:00:00Z', intervalMinutes: 60 }, { id: 'a', endedUtc: '2026-12-01T00:00:00Z', intervalMinutes: 30 }, { id: 'c', intervalMinutes: null }] as Wake[];
    expect(intervalPoints(wakes).map((point) => point.id)).toEqual(['a', 'b']);
  });
});

describe('triggers', () => {
  it('asks for what the kind and the target need', () => {
    const form = { ...triggerForm(null), name: 'Issues' };
    expect(triggerFormError(form)).toBe('Choose the standing order.');
    expect(triggerFormError({ ...form, standingOrderId: 'sor_1' })).toBeNull();
    expect(triggerFormError({ ...form, standingOrderId: 'sor_1', kind: 'Event' })).toMatch(/at least one event/);
    expect(triggerFormError({ ...form, standingOrderId: 'sor_1', ratePerMinute: '0' })).toMatch(/from 1 to 600/);
    expect(triggerFormError({ ...form, targetKind: 'Pipeline', employeeId: 'emp_1' })).toBe('Choose who does the work and the vessel.');
    expect(triggerBody({ ...form, standingOrderId: 'sor_1', githubEvents: ['issues'] }, null)).toMatchObject({ kind: 'GitHub', standingOrderId: 'sor_1', eventTypes: ['issues'], authorityKinds: [] });
  });

  it('a Chat trigger needs its channel, sends its words and sender, and starts no pipeline', () => {
    const form = { ...triggerForm(null), name: 'Outages', kind: 'Chat' as const, targetKind: 'Employee' as const, employeeId: 'emp_1' };
    expect(triggerFormError(form)).toBe('Choose the channel.');
    expect(triggerFormError({ ...form, chatLinkId: 'chl_1' })).toBeNull();
    expect(targetKinds('Chat')).not.toContain('Pipeline');
    expect(targetKinds('Chat')).not.toContain('IntakeRule');
    expect(targetKinds('GitHub')).toContain('IntakeRule');
    expect(triggerBody({ ...form, chatLinkId: 'chl_1', chatSender: 'usr_1', filter: ' outage ' }, null)).toMatchObject({ kind: 'Chat', chatLinkId: 'chl_1', chatSender: 'usr_1', filter: 'outage', eventTypes: [], employee: 'emp_1' });
    expect(triggerBody({ ...triggerForm(null), name: 'Issues', standingOrderId: 'sor_1' }, null)).not.toHaveProperty('chatLinkId');
    expect(samplePayload({ kind: 'Chat', eventTypes: [] }).payload).toBe('Sample message');
  });

  it('builds the address, a sample that names its event, and the place of what was started', () => {
    expect(webhookUrl('https://admiral.example/', { webhookPath: '/api/v1/triggers/trg_1/webhook' })).toBe('https://admiral.example/api/v1/triggers/trg_1/webhook');
    expect(webhookUrl('https://admiral.example', { webhookPath: null })).toBeNull();
    expect(['http://localhost:7890/x', 'http://192.168.1.4:7890/x', 'http://mac.local/x', 'https://admiral.example/x', 'https://172.64.0.1/x'].map(isPrivateAddress)).toEqual([true, true, true, false, false]);
    const sample = samplePayload({ kind: 'GitHub', eventTypes: ['workflow_run'] });
    expect(sample.eventName).toBe('workflow_run');
    expect(JSON.parse(sample.payload).workflow_run.conclusion).toBe('failure');
    expect(startedHref({ startedKind: 'Wake', startedId: 'wak_1' })).toBe('/wakes/wak_1');
    expect(startedHref({ startedKind: 'Message', startedId: 'msg_1' })).toBeNull();
    expect(rootHref({ rootKind: 'Wake', rootReference: 'sor_1' } as never)).toBe('/standing-orders/sor_1');
    expect(rootHref({ rootKind: 'Trigger', rootReference: 'trg_1' } as never)).toBe('/triggers/trg_1');
  });

  it('says what a test would start in the language of the screen, not with the English of the server', () => {
    const result = { outcome: 'Accepted', wouldStart: 'Wake', employeeName: 'Quinn', explanation: 'server text' } as TriggerTestResult;
    expect(testResultText(t, result)).toBe('It would wake Quinn for the standing order.');
    expect(testResultText(t, { ...result, outcome: 'Ignored' })).toMatch(/did not match/);
  });
});

describe('reports', () => {
  it('opens the source of a number: a page here, a web address, or nothing for what is neither', () => {
    expect(sourceLink('/inbox?tier=Decision')).toEqual({ to: '/inbox?tier=Decision', external: false });
    expect(sourceLink('https://github.com/example/storefront/pulls')).toEqual({ to: 'https://github.com/example/storefront/pulls', external: true });
    expect(sourceLink('javascript:alert(1)')).toBeNull();
    expect(sourceLink('//evil.example/x')).toBeNull();
    expect(sourceLink(null)).toBeNull();
    expect(sourceLink('msn_1')).toEqual({ to: '/missions/msn_1', external: false });
    expect(sourceLink('my own count')).toBeNull();
    expect(reportHref({ id: 'rpt_1', employeeId: 'emp_1' })).toBe('/executives/emp_1?tab=reports&report=rpt_1');
    expect(metricLabel(t, { name: 'waiting_decision', label: 'server words', value: 1, unit: null, source: null, counted: true })).toBe('Decisions that wait for you');
    expect(metricLabel(t, { name: 'waiting_decision', label: 'Its own words', value: 1, unit: null, source: null, counted: false })).toBe('Its own words');
  });

  it('says the health reasons of the server in the language of the screen', () => {
    expect(healthReasonText(t, 'Its latest report (rpt_x) says AtRisk.')).toBe('Its latest report says: At risk.');
    expect(healthReasonText(t, '2 escalations wait for it.')).toBe('2 problems were passed up to it.');
    expect(healthReasonText(t, '1 employee below it reports Unhealthy.')).toBe('1 employee below it is unhealthy.');
    expect(healthReasonText(t, 'Something new.')).toBe('Something new.');
  });
});

describe('one-time wakes', () => {
  const next = { employeeId: 'emp_1', dueUtc: null, source: null, standingOrderId: null, title: null, wakeId: null, frozen: false, triggers: 0, channels: 0, drafts: 0, paused: 0 };
  const when = () => 'in 2 hours';

  it('says when an employee wakes next and why, or that nothing wakes it', () => {
    expect(nextWakeText(t, next, when)).toBe('Nothing wakes it. It works only when somebody asks.');
    expect(nextWakeText(t, { ...next, triggers: 1 }, when)).toBe('It wakes only when a trigger fires.');
    expect(nextWakeText(t, { ...next, dueUtc: 'x', source: 'Schedule', title: 'Watch main' }, when)).toBe('Wakes in 2 hours, for Watch main');
    expect(nextWakeText(t, { ...next, dueUtc: 'x', source: 'Once' }, when)).toBe('Wakes in 2 hours, for a one-time wake');
    expect(nextWakeText(t, { ...next, dueUtc: 'x', source: 'Once', frozen: true }, when)).toBe('A freeze holds it, so nothing wakes it.');
    expect(nextWakeText(t, { ...next, channels: 1 }, when)).toBe('It wakes when somebody writes in a channel it listens to.');
    expect(nextWakeText(t, { ...next, channels: 2, triggers: 1 }, when)).toBe('It wakes when a trigger fires or somebody writes in a channel it listens to.');
    expect(nextWakeText(t, { ...next, dueUtc: 'x', source: 'Chat' }, when)).toBe('Wakes in 2 hours, for messages in a chat channel');
    expect(isListeningWake({ source: 'Chat', standingOrderId: '' })).toBe(true);
    expect(isListeningWake({ source: 'Chat', standingOrderId: 'sor_1' })).toBe(false);
    expect(orderlessWakeTitle({ source: 'Once', standingOrderId: '' })).toBe('One-time wake');
    expect(orderlessWakeTitle({ source: 'Schedule', standingOrderId: 'sor_1' })).toBeNull();
    expect(idleOrdersText(t, next)).toBeNull();
    expect(idleOrdersText(t, { drafts: 1, paused: 2 })).toBe('1 standing order is a draft and has not started. 2 standing orders are paused.');
  });

  it('takes a delay or a time inside the bounds and asks for a note', () => {
    const now = Date.parse('2026-12-02T10:00:00Z');
    const form = { note: ' Look again ', after: '60', at: '' };
    expect(oneTimeWakeError({ ...form, note: ' ' }, now)).toBe('Write what it should look at or do then.');
    expect(oneTimeWakeError(form, now)).toBeNull();
    expect(oneTimeWakeBody(form, 'emp_1')).toEqual({ employeeId: 'emp_1', note: 'Look again', afterMinutes: 60 });
    expect(oneTimeWakeError({ ...form, after: 'at' }, now)).toBe('Choose a time.');
    expect(oneTimeWakeError({ ...form, after: 'at', at: '2026-12-02T09:00:00Z' }, now)).toBe('Choose a time from one minute to 30 days from now.');
    expect(oneTimeWakeBody({ ...form, after: 'at', at: '2026-12-03T09:00:00Z' }, 'emp_1')).toEqual({ employeeId: 'emp_1', note: 'Look again', atUtc: '2026-12-03T09:00:00.000Z' });
  });

  it('names who asked and hides a private note', () => {
    expect(oneTimeWakeAsker(t, { employeeId: 'emp_1', sourceReference: 'emp_1' }, 'owner')).toBe('It asked for this itself');
    expect(oneTimeWakeAsker(t, { employeeId: 'emp_1', sourceReference: 'usr_1' }, 'owner')).toBe('owner asked');
    expect(oneTimeWakeNote(t, { note: null, isPrivate: true })).toContain('its text is not shown');
  });

  it('a trigger and an order that dispatch send who does the work, and read it back', () => {
    const trigger = { ...triggerForm(null), name: 'Images', kind: 'Webhook' as const, targetKind: 'Pipeline' as const, employeeId: 'emp_1', vesselId: 'vsl_1' };
    expect(triggerFormError(trigger)).toBe('Choose who does the work and the vessel.');
    expect(triggerFormError({ ...trigger, workDuty: 'Operate' })).toBeNull();
    expect(triggerBody({ ...trigger, workEmployee: 'emp_d', workDuty: 'Operate' }, null)).toMatchObject({ employee: 'emp_1', pipeline: '', workEmployee: 'emp_d', workDuty: 'Operate' });
    expect(triggerBody({ ...trigger, pipeline: 'ppl_1' }, null)).not.toHaveProperty('workDuty');

    const stored = { employeeId: 'emp_1', definition: definition({ action: 'Dispatch', vesselId: 'vsl_1', workEmployeeId: 'emp_d', workDuty: 'Operate' }) } as StandingOrder;
    const form = standingOrderForm(stored);
    expect(form).toMatchObject({ employeeId: 'emp_1', pipeline: '', workEmployee: 'emp_d', workDuty: 'Operate' });
    expect(standingOrderBody(form, stored)).toMatchObject({ pipeline: '', workEmployee: 'emp_d', workDuty: 'Operate' });
    expect(orderFields(stored.definition, t, undefined, () => 'DevOps Engineer').find((row) => row.field === 'Who does the work')?.text).toBe('DevOps Engineer: Operate');
    // An order stored before the choice existed says and sends what it did.
    const before = { employeeId: 'emp_1', definition: definition({ action: 'Dispatch', vesselId: 'vsl_1', pipeline: 'Reviewed' }) } as StandingOrder;
    expect(standingOrderBody(standingOrderForm(before), before)).toMatchObject({ pipeline: 'Reviewed', workEmployee: '' });
    expect(orderFields(before.definition, t).some((row) => row.field === 'Who does the work')).toBe(false);
  });
});
