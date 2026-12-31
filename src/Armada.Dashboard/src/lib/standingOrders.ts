import type {
  Duty, NextWake, ScheduleWakeRequest, StandingOrder, StandingOrderDefinition, StandingOrderOrigin, StandingOrderRequest, StandingOrderState, Trigger, Wake, WakeOutcome, WakeSource, WakeState,
} from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import type { DefinitionChange } from './employees';
import { workChoiceText } from './workChoice';

/** Standing orders and wakes: paths, words, the form and the reasons behind a schedule. No React and no DOM. */

export const STANDING_ORDERS_PATH = '/organization?tab=orders';
export const ONE_TIME_WAKES_PATH = '/organization?tab=orders&view=once';
export const TRIGGERS_PATH = '/organization?tab=orders&view=triggers';

export function standingOrderHref(id: string): string {
  return `/standing-orders/${encodeURIComponent(id)}`;
}

export function wakeHref(id: string): string {
  return `/wakes/${encodeURIComponent(id)}`;
}

/** The bounds no order can leave, in minutes: five minutes and seven days. The server refuses the rest. */
export const FLOOR_MINUTES = 5;
export const CEILING_MINUTES = 10080;

/** What each state means (English, translate with t()). */
export const ORDER_STATE_TEXT: Record<StandingOrderState, string> = {
  Draft: 'Not started yet. It wakes nobody until a person starts it.',
  Active: 'It wakes the employee on its schedule.',
  Paused: 'It wakes nobody until a person resumes it.',
  Frozen: 'A freeze holds the employee, so its wakes are skipped.',
};

/** The name of each outcome (English, translate with t()). The same words stand on every client. */
export const WAKE_OUTCOME_NAME: Record<WakeOutcome, string> = {
  Quiet: 'Nothing found', Acted: 'Acted', Attention: 'Needs a person', Escalated: 'Passed up', Failed: 'Failed', Skipped: 'Skipped', Unreported: 'Not reported',
};

/** What each outcome means (English, translate with t()). */
export const WAKE_OUTCOME_TEXT: Record<WakeOutcome, string> = {
  Quiet: 'It looked and found nothing to do.',
  Acted: 'It did something about what it found.',
  Attention: 'It found something that needs a person.',
  Escalated: 'It passed what it found to somebody above it.',
  Failed: 'The wake did not finish.',
  Skipped: 'It was due, but it did not run.',
  Unreported: 'It ran, but it did not say how it went.',
};

export const WAKE_STATE_TEXT: Record<WakeState, string> = {
  Waiting: 'It waits for its time.',
  Claimed: 'It is about to start.',
  Running: 'The employee is working on it now.',
  Ended: 'It is over.',
};

/** Why a wake started. */
export const WAKE_SOURCE_TEXT: Record<WakeSource, string> = {
  Schedule: 'Its schedule',
  Manual: 'A person asked',
  Once: 'A one-time wake',
  Webhook: 'A webhook',
  Event: 'An event in Armada',
  GitHub: 'GitHub',
  Chat: 'Messages in a chat channel',
};

/** A wake for what was written in a channel its employee listens to. A wake that a Chat trigger started has an order. */
export function isListeningWake(wake: Pick<Wake, 'source' | 'standingOrderId'>): boolean {
  return wake.source === 'Chat' && !wake.standingOrderId;
}

/** What a wake without a standing order is called; null for one that has an order. */
export function orderlessWakeTitle(wake: Pick<Wake, 'source' | 'standingOrderId'>): string | null {
  return wake.source === 'Once' ? 'One-time wake' : isListeningWake(wake) ? WAKE_SOURCE_TEXT.Chat : null;
}

export const ORDER_ORIGIN_TEXT: Record<StandingOrderOrigin, string> = {
  Person: 'A person',
  Employee: 'The employee itself',
  Manager: 'Its manager',
  Admiral: 'Armada',
};

export const ORDER_CHANGE_TEXT: Record<string, string> = {
  Created: 'Created',
  Updated: 'Edited',
  Paused: 'Paused',
  Activated: 'Started',
  Resumed: 'Resumed',
};

/** A length of time in whole minutes, as days, hours and minutes. */
export function intervalText(t: Translate, minutes: number): string {
  const whole = Math.max(0, Math.round(minutes));
  const days = Math.floor(whole / 1440);
  const hours = Math.floor((whole % 1440) / 60);
  const rest = whole % 60;
  const parts: string[] = [];
  if (days) parts.push(t('{count, plural, one {# day} other {# days}}', { count: days }));
  if (hours) parts.push(t('{count, plural, one {# hour} other {# hours}}', { count: hours }));
  if (rest || parts.length === 0) parts.push(t('{count, plural, one {# minute} other {# minutes}}', { count: rest }));
  return parts.join(' ');
}

/** The cron schedules that the form offers by name. The rest are written by hand. */
export type CronRepeat = 'daily' | 'weekdays' | 'weekly' | 'custom';

export const CRON_REPEAT_TEXT: Record<CronRepeat, string> = {
  daily: 'Every day',
  weekdays: 'Monday to Friday',
  weekly: 'Every Monday',
  custom: 'Other (cron expression)',
};

const REPEAT_DAYS: Record<Exclude<CronRepeat, 'custom'>, string> = { daily: '*', weekdays: '1-5', weekly: '1' };

/** The repeat and the time of a cron expression the form knows by name; anything else is custom. */
export function readCron(expression: string | null | undefined): { repeat: CronRepeat; time: string } {
  const match = /^(\d{1,2}) (\d{1,2}) \* \* (\*|1-5|1)$/.exec((expression ?? '').trim());
  if (!match || Number(match[1]) > 59 || Number(match[2]) > 23) return { repeat: 'custom', time: '08:00' };
  const repeat = (Object.keys(REPEAT_DAYS) as (keyof typeof REPEAT_DAYS)[]).find((key) => REPEAT_DAYS[key] === match[3]) as CronRepeat;
  return { repeat, time: `${match[2].padStart(2, '0')}:${match[1].padStart(2, '0')}` };
}

export function writeCron(repeat: Exclude<CronRepeat, 'custom'>, time: string): string {
  const [hour, minute] = time.split(':').map(Number);
  return `${minute || 0} ${hour || 0} * * ${REPEAT_DAYS[repeat]}`;
}

/** Each weekday by its cron number (0 and 7 are Sunday), as an English catalog key. */
export const CRON_WEEKDAY_TEXT: readonly string[] = ['Every Sunday', 'Every Monday', 'Every Tuesday', 'Every Wednesday', 'Every Thursday', 'Every Friday', 'Every Saturday', 'Every Sunday'];

/** The days and the time of an expression read as words: a repeat the form names, or one weekday; null for any other. */
function cronWords(expression: string | null | undefined): { days: string; time: string } | null {
  const { repeat, time } = readCron(expression);
  if (repeat !== 'custom') return { days: CRON_REPEAT_TEXT[repeat], time };
  const match = /^(\d{1,2}) (\d{1,2}) \* \* ([0-7])$/.exec((expression ?? '').trim());
  if (!match || Number(match[1]) > 59 || Number(match[2]) > 23) return null;
  return { days: CRON_WEEKDAY_TEXT[Number(match[3])], time: `${match[2].padStart(2, '0')}:${match[1].padStart(2, '0')}` };
}

/** A schedule in words. */
export function scheduleText(t: Translate, definition: StandingOrderDefinition, bounds?: { min: number; max: number }): string {
  if (definition.schedule === 'Cron') {
    const words = cronWords(definition.cronExpression);
    const zone = definition.timeZone || 'UTC';
    return words === null
      ? t('Cron {{expression}} ({{zone}})', { expression: definition.cronExpression ?? '', zone })
      : t('{{days}} at {{time}} ({{zone}})', { days: t(words.days), time: words.time, zone });
  }
  const min = definition.minIntervalMinutes ?? bounds?.min;
  const max = definition.maxIntervalMinutes ?? bounds?.max;
  if (!min || !max) return t('As often as needed');
  return min === max
    ? t('Every {{interval}}', { interval: intervalText(t, min) })
    : t('Every {{min}} to {{max}}', { min: intervalText(t, min), max: intervalText(t, max) });
}

/** Why the next wake comes when it does, for an order that has one. */
export function nextWakeReason(t: Translate, order: StandingOrder, bounds: { min: number; max: number }): string {
  if (order.state !== 'Active') return t(ORDER_STATE_TEXT[order.state] ?? '');
  if (order.isHeld) return t('What it found waits for an answer, so it wakes as rarely as it may. Once somebody answers, it wakes more often again.');
  if (order.definition.schedule === 'Cron') return t('It wakes at the times you set, whatever the last wake found.');
  const interval = intervalText(t, order.currentIntervalMinutes);
  if (order.currentIntervalMinutes >= bounds.max) return t('It waits {{interval}}, the longest it may.', { interval });
  if (order.lastOutcome === 'Quiet') return t('It waits {{interval}}, because it found nothing to do. Each quiet wake doubles the wait, up to {{max}}.', { interval, max: intervalText(t, bounds.max) });
  if (order.lastOutcome === 'Failed') return t('It waits {{interval}}, because the last wake failed. Each failed wake doubles the wait, up to {{max}}.', { interval, max: intervalText(t, bounds.max) });
  return t('It waits {{interval}} between wakes now.', { interval });
}

/** Why a wake started, with what started it when the record says so. */
export function wakeCauseText(t: Translate, wake: Pick<Wake, 'source' | 'employeeId' | 'sourceReference'>, names: { person?: string | null; trigger?: string | null } = {}): string {
  if (wake.source === 'Once') return oneTimeWakeAsker(t, wake, names.person);
  if (wake.source === 'Manual' && names.person) return t('{{name}} asked', { name: names.person });
  if (names.trigger) return t('The trigger {{name}}', { name: names.trigger });
  return t(WAKE_SOURCE_TEXT[wake.source] ?? wake.source);
}

/** When an employee wakes by itself next and why, or that nothing wakes it. `when` writes a time. */
export function nextWakeText(t: Translate, next: NextWake, when: (utc: string) => string): string {
  if (next.frozen) return t('A freeze holds it, so nothing wakes it.');
  if (next.dueUtc) {
    const time = when(next.dueUtc);
    if (next.source === 'Once') return t('Wakes {{when}}, for a one-time wake', { when: time });
    if (next.source === 'Chat' && !next.title) return t('Wakes {{when}}, for messages in a chat channel', { when: time });
    return next.title ? t('Wakes {{when}}, for {{order}}', { when: time, order: next.title }) : t('Wakes {{when}}', { when: time });
  }
  if (next.channels > 0) return next.triggers > 0 ? t('It wakes when a trigger fires or somebody writes in a channel it listens to.') : t('It wakes when somebody writes in a channel it listens to.');
  return next.triggers > 0 ? t('It wakes only when a trigger fires.') : t('Nothing wakes it. It works only when somebody asks.');
}

/** What could wake an employee but does not yet: its drafts and paused orders. Null when there are none. */
export function idleOrdersText(t: Translate, next: Pick<NextWake, 'drafts' | 'paused'>): string | null {
  const parts: string[] = [];
  if (next.drafts > 0) parts.push(t('{count, plural, one {# standing order is a draft and has not started.} other {# standing orders are drafts and have not started.}}', { count: next.drafts }));
  if (next.paused > 0) parts.push(t('{count, plural, one {# standing order is paused.} other {# standing orders are paused.}}', { count: next.paused }));
  return parts.length > 0 ? parts.join(' ') : null;
}

/** The delays offered for a one-time wake, in minutes. */
export const ONE_TIME_DELAYS = [30, 60, 180, 1440, 10080] as const;
/** Whether somebody cancelled a one-time wake: it ended before its time came. */
export function wasCancelled(wake: Pick<Wake, 'source' | 'outcome' | 'startedUtc' | 'endedUtc' | 'dueUtc'>): boolean {
  return wake.source === 'Once' && wake.outcome === 'Skipped' && !wake.startedUtc && !!wake.endedUtc && wake.endedUtc < wake.dueUtc;
}

/** When a wake is, or was: its time, or the moment it was cancelled. */
export function wakeMoment(wake: Pick<Wake, 'source' | 'outcome' | 'startedUtc' | 'endedUtc' | 'dueUtc'>): string {
  return wake.startedUtc ?? (wasCancelled(wake) ? wake.endedUtc! : wake.dueUtc);
}

/** The server takes a one-time wake from one minute to thirty days ahead. */
export const ONE_TIME_MAX_MINUTES = 30 * 24 * 60;
export const ONE_TIME_NOTE_LENGTH = 4000;

export interface OneTimeWakeForm {
  note: string;
  /** Minutes from now as text, or 'at' for a time of its own. */
  after: string;
  /** The local time of the form, read only with 'at'. */
  at: string;
}

export function oneTimeWakeForm(): OneTimeWakeForm {
  return { note: '', after: '60', at: '' };
}

/** Why the form cannot be sent (English, translate with t()), or null when it can. */
export function oneTimeWakeError(form: OneTimeWakeForm, now = Date.now()): string | null {
  if (!form.note.trim()) return 'Write what it should look at or do then.';
  if (form.after !== 'at') return null;
  const at = Date.parse(form.at);
  if (Number.isNaN(at)) return 'Choose a time.';
  const minutes = (at - now) / 60000;
  return minutes < 1 || minutes > ONE_TIME_MAX_MINUTES ? 'Choose a time from one minute to 30 days from now.' : null;
}

export function oneTimeWakeBody(form: OneTimeWakeForm, employeeId: string): ScheduleWakeRequest {
  const note = form.note.trim();
  return form.after === 'at' ? { employeeId, note, atUtc: new Date(form.at).toISOString() } : { employeeId, note, afterMinutes: Number(form.after) };
}

/** Who asked for a one-time wake: the employee itself, or a person. */
export function oneTimeWakeAsker(t: Translate, wake: Pick<Wake, 'employeeId' | 'sourceReference'>, person?: string | null): string {
  if (wake.sourceReference === wake.employeeId) return t('It asked for this itself');
  return person ? t('{{name}} asked', { name: person }) : t('A person asked');
}

/** The note of a one-time wake, or why it is not shown. */
export function oneTimeWakeNote(t: Translate, wake: Pick<Wake, 'note' | 'isPrivate'>): string {
  return wake.isPrivate ? t('Asked for in a conversation with another person, so its text is not shown.') : wake.note ?? '';
}

/** The triggers that can wake an order before its schedule does. */
export function triggersOf(order: Pick<StandingOrder, 'id'>, triggers: readonly Trigger[]): Trigger[] {
  return triggers.filter((trigger) => trigger.enabled && trigger.standingOrderId === order.id);
}

export interface StandingOrderForm {
  employeeId: string;
  title: string;
  objective: string;
  healthy: string;
  mayDo: string;
  escalateTo: string;
  schedule: 'Interval' | 'Cron';
  minMinutes: string;
  maxMinutes: string;
  repeat: CronRepeat;
  time: string;
  cronExpression: string;
  timeZone: string;
  action: 'Wake' | 'Dispatch';
  vesselId: string;
  pipeline: string;
  /** Who does the dispatched work instead of a pipeline; employeeId is the employee that keeps the order. */
  workEmployee: string;
  workDuty: Duty | null;
  instructions: string;
  runMissed: boolean;
  start: boolean;
  reason: string;
}

/** The time zone of this device, or UTC where it cannot be read. */
export function deviceTimeZone(): string {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC';
  } catch {
    return 'UTC';
  }
}

/** The form of the standing order an executive template brings, in the language of the person who reads it. It starts only when they say so. */
export function templateOrderForm(definition: StandingOrderDefinition, t: Translate, zone = deviceTimeZone()): StandingOrderForm {
  const words = (text: string | null) => (text ? t(text) : null);
  const own = { ...definition, title: t(definition.title), objective: t(definition.objective), healthy: words(definition.healthy), mayDo: words(definition.mayDo), escalateTo: words(definition.escalateTo), timeZone: definition.timeZone ?? zone };
  return { ...standingOrderForm({ definition: own } as StandingOrder, '', undefined, zone), employeeId: 'new', start: false };
}

export function standingOrderForm(order: StandingOrder | null, employeeId = '', bounds: { min: number; max: number } = { min: 15, max: 1440 }, zone = deviceTimeZone()): StandingOrderForm {
  const definition = order?.definition;
  const cron = readCron(definition?.cronExpression ?? '0 8 * * 1-5');
  return {
    employeeId: order?.employeeId ?? employeeId,
    title: definition?.title ?? '',
    objective: definition?.objective ?? '',
    healthy: definition?.healthy ?? '',
    mayDo: definition?.mayDo ?? '',
    escalateTo: definition?.escalateTo ?? '',
    schedule: definition?.schedule ?? 'Interval',
    minMinutes: String(definition?.minIntervalMinutes ?? bounds.min),
    maxMinutes: String(definition?.maxIntervalMinutes ?? bounds.max),
    repeat: cron.repeat,
    time: cron.time,
    cronExpression: definition?.cronExpression ?? '',
    timeZone: definition?.schedule === 'Cron' ? definition.timeZone ?? 'UTC' : zone,
    action: definition?.action ?? 'Wake',
    vesselId: definition?.vesselId ?? '',
    pipeline: definition?.pipeline ?? '',
    workEmployee: definition?.workEmployeeId ?? '',
    workDuty: definition?.workDuty ?? null,
    instructions: definition?.instructions ?? '',
    runMissed: definition?.catchUp === 'RunOnce',
    start: true,
    reason: '',
  };
}

const WHOLE = /^\d+$/;

/** Why the form cannot be saved (English, translate with t()), or null when it can. */
export function standingOrderFormError(form: StandingOrderForm): string | null {
  if (!form.employeeId) return 'Choose the employee that keeps this order.';
  if (!form.objective.trim()) return 'Write what it should watch or do.';
  if (form.action === 'Dispatch' && !form.vesselId) return 'Choose the vessel the work goes to.';
  if (form.schedule === 'Cron') {
    if (form.repeat !== 'custom') return form.time ? null : 'Choose a time.';
    return /^\S+( +\S+){4,5}$/.test(form.cronExpression.trim()) ? null : 'Write a cron expression with five fields: minute, hour, day, month and weekday.';
  }
  if (!WHOLE.test(form.minMinutes.trim()) || !WHOLE.test(form.maxMinutes.trim())) return 'Enter each time as a whole number of minutes.';
  const min = Number(form.minMinutes);
  const max = Number(form.maxMinutes);
  if (min < FLOOR_MINUTES) return 'An order cannot wake an employee more often than every 5 minutes. Every wake runs an agent and uses your allowance. To react at once when something happens, use a trigger.';
  if (max > CEILING_MINUTES) return 'An order wakes its employee at least once every 7 days (10080 minutes).';
  if (min > max) return 'The shortest time cannot be longer than the longest.';
  return null;
}

export function standingOrderBody(form: StandingOrderForm, order: StandingOrder | null): StandingOrderRequest {
  const cron = form.schedule === 'Cron';
  const body: StandingOrderRequest = {
    title: form.title.trim(), objective: form.objective.trim(), healthy: form.healthy.trim(), mayDo: form.mayDo.trim(), escalateTo: form.escalateTo.trim(),
    schedule: form.schedule, action: form.action, catchUp: form.runMissed ? 'RunOnce' : 'Skip',
    ...(cron
      ? { cronExpression: form.repeat === 'custom' ? form.cronExpression.trim() : writeCron(form.repeat, form.time), timeZone: form.timeZone.trim() || 'UTC' }
      : { minIntervalMinutes: Number(form.minMinutes), maxIntervalMinutes: Number(form.maxMinutes) }),
    ...(form.action === 'Dispatch' ? { vesselId: form.vesselId, pipeline: form.pipeline, workEmployee: form.workEmployee, ...(form.workDuty ? { workDuty: form.workDuty } : {}), instructions: form.instructions.trim() } : {}),
  };
  return order ? { ...body, reason: form.reason.trim() || null } : { ...body, employeeId: form.employeeId, state: form.start ? 'Active' : 'Draft' };
}

/** The parts of an order in the words of the screen, empty ones left out. Field names are English: translate with t(). */
export function orderFields(definition: StandingOrderDefinition, t: Translate, vesselName: (id: string) => string | null | undefined = () => null, employeeName: (id: string) => string | null | undefined = () => null): { field: string; text: string; long: boolean }[] {
  const dispatch = definition.action === 'Dispatch';
  const rows: { field: string; text: string | null; long?: boolean }[] = [
    { field: 'Title', text: definition.title },
    { field: 'What it watches or does', text: definition.objective, long: true },
    { field: 'What healthy looks like', text: definition.healthy, long: true },
    { field: 'What it may do', text: definition.mayDo, long: true },
    { field: 'Who it tells', text: definition.escalateTo },
    { field: 'How often', text: scheduleText(t, definition) },
    { field: 'After a gap', text: definition.catchUp === 'RunOnce' ? t('Wakes once for what it missed') : t('Waits for the next time') },
    { field: 'What a wake does', text: dispatch ? t('Sends work to a vessel') : t('Wakes the employee') },
    { field: 'Vessel', text: dispatch && definition.vesselId ? vesselName(definition.vesselId) ?? definition.vesselId : null },
    { field: 'Pipeline', text: dispatch ? definition.pipeline : null },
    { field: 'Who does the work', text: dispatch ? workChoiceText(t, { pipeline: '', employee: definition.workEmployeeId ?? '', duty: definition.workDuty ?? null }, employeeName) : null },
    { field: 'Instructions', text: dispatch ? definition.instructions : null, long: true },
  ];
  return rows.filter((row) => !!row.text).map((row) => ({ field: row.field, text: row.text as string, long: !!row.long }));
}

/** What differs between two definitions, for the diff of a revision. */
export function orderChanges(before: StandingOrderDefinition, after: StandingOrderDefinition, t: Translate, vesselName?: (id: string) => string | null | undefined, employeeName?: (id: string) => string | null | undefined): DefinitionChange[] {
  const old = orderFields(before, t, vesselName, employeeName);
  const now = orderFields(after, t, vesselName, employeeName);
  const fields = [...new Set([...old, ...now].map((row) => row.field))];
  return fields.flatMap((field) => {
    const a = old.find((row) => row.field === field);
    const b = now.find((row) => row.field === field);
    return a?.text === b?.text ? [] : [{ field, before: a?.text ?? '-', after: b?.text ?? '-', long: !!(a?.long || b?.long) } as DefinitionChange];
  });
}

/** The waits of past wakes, oldest first, for the interval over time. Wakes that did not record one are left out. */
export function intervalPoints(wakes: readonly Wake[]): { id: string; utc: string; minutes: number; outcome: WakeOutcome | null }[] {
  return wakes.filter((wake) => wake.intervalMinutes != null)
    .map((wake) => ({ id: wake.id, utc: wake.endedUtc ?? wake.createdUtc, minutes: wake.intervalMinutes as number, outcome: wake.outcome }))
    .sort((a, b) => Date.parse(a.utc) - Date.parse(b.utc));
}
