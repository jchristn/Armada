import type { GuardAction, GuardEvent, GuardExplanation, GuardLimitInForce, GuardLimitScope, GuardName, GuardsInForce, InboxItem } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';

/*
 * The guards in everyday words: what each limits, what it does, and one sentence about a trip for somebody who has never
 * read the guard table. English catalog keys, translated with t(). No React and no DOM: every client reads this file.
 */

export const GUARD_LIMITS_PATH = '/server?tab=security&part=guards&view=limits';
export const GUARD_TRIPS_PATH = '/server?tab=security&part=guards&view=trips';
export const GUARD_EVENT_PREFIX = 'guard.';

/** What each guard limits, as a short name. */
export const GUARD_NAME_TEXT: Record<GuardName, string> = {
  HopLimit: 'Hands from agent to agent',
  LineageWork: 'Work from one request',
  LineageAge: 'Age of one piece of work',
  RootsOpened: 'New work an organization starts',
  RunsPerDay: 'Runs in one day',
  DelegationDepth: 'Assignments inside assignments',
  FanOutWidth: 'Assignments at once',
  ConsultStack: 'Questions inside questions',
  ConsultTime: 'Time for one question',
  RepeatEscalation: 'The same question again',
  ReviewRounds: 'Review rounds',
  NoProgress: 'Reviews with nothing new',
  PingPong: 'Back and forth with nothing new',
  ThreadSize: 'Messages in one thread',
  SendRate: 'Messages from one employee',
  WakeRate: 'Wakes of one employee',
  EscalationServiceTime: 'Time a manager has to answer',
  ReEscalation: 'A question that comes back',
  InboundPeerRate: 'Tasks from another organization',
  ChatPostRate: 'Posts in one chat channel',
  ChatReplies: 'Posts in a chat thread without a person',
  TreeDepth: 'Levels of managers',
  Span: 'Employees under one manager',
  Headcount: 'Employees in an organization',
  HireRate: 'Hires by one manager',
  RetuneInterval: 'Changes to one employee',
  RetuneOscillation: 'Changing an employee back',
  ShadowReplays: 'Replays in one trial',
  Budget: 'Budget',
};

/** What a person needs to know about each guard: what it counts and why it is there. */
export const GUARD_HELP_TEXT: Record<GuardName, string> = {
  HopLimit: 'How often work may be handed on in one chain, counted from where it started.',
  LineageWork: 'How many missions and answers one request may cause in all.',
  LineageAge: 'How long one piece of work may go on before a person says whether it continues.',
  RootsOpened: 'How many new pieces of work an organization may start by itself in a day.',
  RunsPerDay: 'How many missions and answers one organization may run in a day.',
  DelegationDepth: 'How deep an assignment may be nested inside other assignments.',
  FanOutWidth: 'How many assignments one employee may give out in one go.',
  ConsultStack: 'How deep questions between employees may be nested.',
  ConsultTime: 'How long an employee may take to answer one question of another.',
  RepeatEscalation: 'How often one run may ask the same question while it is still open.',
  ReviewRounds: 'How often work may go back and forth between the reviewer and the builder.',
  NoProgress: 'How many reviews in a row may find the same in the same change.',
  PingPong: 'How often two employees may go back and forth about one subject without anything changing.',
  ThreadSize: 'How many messages one thread may hold.',
  SendRate: 'How many messages and questions one employee may send in a minute.',
  WakeRate: 'How often one employee may be woken in an hour.',
  EscalationServiceTime: 'How long a manager may hold a question before it goes to the next level.',
  ReEscalation: 'How often a question may come back after an answer before it skips a level.',
  InboundPeerRate: 'How many tasks another organization may send here.',
  ChatPostRate: 'How many posts one Slack or Teams channel may get in an hour.',
  ChatReplies: 'How many posts employees may write in one chat thread before a person writes there again.',
  TreeDepth: 'How many levels an organization may have below its executive.',
  Span: 'How many employees may report to one manager.',
  Headcount: 'How many employees an organization may have.',
  HireRate: 'How many employees one manager may hire in a day without asking.',
  RetuneInterval: 'How soon a manager may change the same employee again, and after how much finished work.',
  RetuneOscillation: 'A manager that changes an employee back to an earlier definition asks a person first.',
  ShadowReplays: 'How many finished missions one trial may run again.',
  Budget: 'What a person allowed to be used: tokens, cost or a share of a login.',
};

/** What happens when a guard trips. */
export const GUARD_ACTION_TEXT: Record<GuardAction, string> = {
  Refuse: 'The next one is refused',
  FreezeLineage: 'The work is frozen until a person decides',
  FreezeOrganization: 'The organization is frozen until a person decides',
  RequestApproval: 'A person is asked first',
  Skip: 'The next one is skipped',
  Escalate: 'A manager decides',
  Stop: 'It is stopped',
  FreezeThread: 'The thread is put on hold',
  CloseThread: 'The thread is closed',
  ReturnOpen: 'The question that is open is returned',
  FreezeScope: 'The work is frozen until a person decides',
  Warn: 'A notice is sent, and work goes on',
};

/** The name of a limit, where a guard has more than one. */
export const GUARD_SETTING_TEXT: Record<string, string> = {
  lineageAge: 'Work in general', objectiveAge: 'Work for an objective',
  retuneInterval: 'Time between two changes', retuneEvidence: 'Finished missions before a change',
  inboundPeerRate: 'In an hour', inboundPeerConcurrent: 'At the same time', inboundPeerDaily: 'In a day',
};

/** A limit with its unit. The number goes in as a placeholder, so that each language can order the words. */
const LIMIT_TEXT: Record<string, string> = {
  lineageWork: '{{count}} missions and answers', lineageAge: '{{count}} days', objectiveAge: '{{count}} days', rootsOpened: '{{count}} a day', runsPerDay: '{{count}} a day',
  delegationDepth: '{{count}} deep', consultStack: '{{count}} deep', retuneInterval: '{{count}} hours', retuneEvidence: '{{count}} missions', retuneOscillation: 'Any',
  shadowReplays: '{{count}} missions', treeDepth: '{{count}} levels', span: '{{count}} direct reports', headcount: '{{count}} employees', hireRate: '{{count}} a day',
  hopLimit: '{{count}} hands', consultTime: '{{count}} minutes', fanOutWidth: '{{count}} at once', repeatEscalation: '{{count}} per question', judgeReworkRounds: '{{count}} rounds',
  noProgress: '{{count}} reviews', pingPong: '{{count}} exchanges', threadSize: '{{count}} messages', sendRate: '{{count}} a minute', wakeRate: '{{count}} an hour',
  escalationServiceTime: '{{count}} minutes', reEscalation: '{{count}} times', inboundPeerRate: '{{count}} an hour', inboundPeerConcurrent: '{{count}} at once', inboundPeerDaily: '{{count}} a day',
};

export function guardLimitText(t: Translate, limit: Pick<GuardLimitInForce, 'setting' | 'enabled' | 'limit'>, format: (value: number) => string = (value) => value.toLocaleString()): string {
  if (!limit.enabled) return t('Off');
  return t(LIMIT_TEXT[limit.setting] ?? '{{count}}', { count: format(limit.limit) });
}

/** Where the limit in force was set. */
export const GUARD_SOURCE_TEXT: Record<GuardLimitScope, string> = {
  Server: 'The default of this server', Tenant: 'Set for this tenant', Subtree: 'Set for a team', Lineage: 'Set for this work only',
};

/** Limits where a higher number is the stricter one. */
export const HIGHER_IS_STRICTER: ReadonlySet<string> = new Set(['retuneInterval', 'retuneEvidence']);

/** A limit that is switched together with another one, and has no switch of its own. */
export const SWITCHED_WITH: Readonly<Record<string, string>> = { objectiveAge: 'lineageAge', retuneEvidence: 'retuneInterval', inboundPeerConcurrent: 'inboundPeerRate', inboundPeerDaily: 'inboundPeerRate' };

/** True for a limit that can be switched off: the review rounds always have a number. */
export function canSwitchOff(setting: string): boolean {
  return setting !== 'judgeReworkRounds' && !(setting in SWITCHED_WITH);
}

/** One sentence about a trip: what happened and how much of the limit was used. Needs no knowledge of the guards. */
const TRIP_TEXT: Partial<Record<GuardName, string>> = {
  HopLimit: 'This work was handed from agent to agent {{used}} times. The limit is {{limit}}.',
  LineageWork: 'One request has caused {{used}} missions and answers. The limit is {{limit}}.',
  LineageAge: 'This work has been going on for {{used}} days. The limit is {{limit}}.',
  RootsOpened: 'The organization started {{used}} new pieces of work today. The limit is {{limit}}.',
  RunsPerDay: 'The organization ran {{used}} missions and answers today. The limit is {{limit}}.',
  DelegationDepth: 'An assignment was nested {{used}} deep inside others. The limit is {{limit}}.',
  FanOutWidth: 'One employee gave out {{used}} assignments at once. The limit is {{limit}}.',
  ConsultStack: 'Questions between employees were nested {{used}} deep. The limit is {{limit}}.',
  ConsultTime: 'An employee took {{used}} minutes to answer another. The limit is {{limit}}.',
  RepeatEscalation: 'The same question was asked {{used}} times while it was open. The limit is {{limit}}.',
  ReviewRounds: 'The work went through {{used}} review rounds. The limit is {{limit}}.',
  NoProgress: '{{used}} reviews in a row found the same in the same change. The limit is {{limit}}.',
  PingPong: 'Two employees went back and forth {{used}} times and nothing changed. The limit is {{limit}}.',
  ThreadSize: 'One thread holds {{used}} messages. The limit is {{limit}}.',
  SendRate: 'One employee sent {{used}} messages in a minute. The limit is {{limit}}.',
  WakeRate: 'One employee was woken {{used}} times in an hour. The limit is {{limit}}.',
  EscalationServiceTime: 'A manager held a question for {{used}} minutes. The limit is {{limit}}.',
  ReEscalation: 'A question came back {{used}} times after an answer. The limit is {{limit}}.',
  InboundPeerRate: 'Another organization sent {{used}} tasks. The limit is {{limit}}.',
  ChatPostRate: 'The channel got {{used}} posts in an hour. The limit is {{limit}}.',
  ChatReplies: 'Employees wrote {{used}} posts in one thread with no person between them. The limit is {{limit}}.',
  TreeDepth: 'The organization would have {{used}} levels. The limit is {{limit}}.',
  Span: 'One manager would have {{used}} direct reports. The limit is {{limit}}.',
  Headcount: 'The organization would have {{used}} employees. The limit is {{limit}}.',
  HireRate: 'One manager hired {{used}} employees today. The limit is {{limit}}.',
  RetuneOscillation: 'A manager wants to change an employee back to an earlier definition.',
  RetuneInterval: 'A manager wants to change the same employee again too soon.',
  ShadowReplays: 'A trial asked for {{used}} replays. The limit is {{limit}}.',
  Budget: 'A budget is used up: {{used}} of {{limit}}.',
};

export function guardTripText(t: Translate, trip: Pick<GuardEvent, 'guard' | 'used' | 'limit'>, format: (value: number) => string = (value) => value.toLocaleString()): string {
  return t(TRIP_TEXT[trip.guard] ?? 'A limit was reached: {{used}} of {{limit}}.', { used: format(trip.used), limit: format(trip.limit) });
}

/** The guard, count and limit a guard_freeze or lineage_renewal item carries, or null when it names none. */
export function inboxTrip(item: Pick<InboxItem, 'messageParams'>): Pick<GuardEvent, 'guard' | 'used' | 'limit'> | null {
  const { guard, used, limit } = item.messageParams ?? {};
  return guard && guard in GUARD_NAME_TEXT && used && limit ? { guard: guard as GuardName, used: Number(used), limit: Number(limit) } : null;
}

/** How much of a limit is used, for a meter: 0 to 1, and whether it is close or reached. */
export function guardShare(limit: Pick<GuardLimitInForce, 'used' | 'limit' | 'enabled'>): { share: number; level: 'ok' | 'near' | 'reached' } | null {
  if (!limit.enabled || limit.used == null || limit.limit < 1) return null;
  const share = Math.min(1, limit.used / limit.limit);
  return { share, level: share >= 1 ? 'reached' : share >= 0.75 ? 'near' : 'ok' };
}

/** A counter of one piece of work, "hop 5 of 8". */
export interface LineageCounter { guard: GuardName; setting: string; text: string; limit: GuardLimitInForce }

const COUNTER_TEXT: Record<string, string> = {
  hopLimit: 'Hop {{used}} of {{limit}}', lineageWork: '{{used}} of {{limit}} missions and answers', lineageAge: 'Day {{used}} of {{limit}}', objectiveAge: 'Day {{used}} of {{limit}}',
};

/** The counters of one piece of work that have a value and are switched on, the hands first. */
export function lineageCounters(t: Translate, inForce: Pick<GuardsInForce, 'guards'> | null | undefined, format: (value: number) => string = (value) => value.toLocaleString()): LineageCounter[] {
  const order = Object.keys(COUNTER_TEXT);
  return (inForce?.guards ?? [])
    .flatMap((guard: GuardExplanation) => guard.limits.map((limit) => ({ guard: guard.guard, limit })))
    .filter(({ limit }) => limit.setting in COUNTER_TEXT && limit.enabled && limit.used != null)
    .sort((a, b) => order.indexOf(a.limit.setting) - order.indexOf(b.limit.setting))
    .map(({ guard, limit }) => ({ guard, setting: limit.setting, limit, text: t(COUNTER_TEXT[limit.setting], { used: format(limit.used ?? 0), limit: format(limit.limit) }) }));
}
