import type { DeliveryMode, InboxTier, ReportAudience, ReportHealth, ReportKind, ReportMetric, StandingOrder, Wake, WakeOutcome, WakeSource } from 'armada-ai-client/types/models';
import type { BadgeTone } from './badgeTypes';
import type { Translate } from './deploymentApprovalLabel';

// The words for reports, briefs, standing orders, wakes and delivery preferences, shared by the clients. Every string is
// an English catalog key; EXECUTIVE_RECORD_KEYS lists them, so a test can check that each has a translation.

/** A state in words, with the tone of its badge. The words always say what the colour does. */
export interface RecordWord {
  text: string;
  tone: BadgeTone;
}

/** What a report is. */
export const REPORT_KIND_TEXT: Record<ReportKind, string> = {
  Brief: 'Executive brief', Status: 'Status report', Incident: 'Incident report', Decision: 'Decision report', Handoff: 'Handoff report',
};

/** The state of an area, as the employee reported it. */
export const REPORT_HEALTH: Record<ReportHealth, RecordWord> = {
  Healthy: { text: 'Healthy', tone: 'success' },
  AtRisk: { text: 'At risk', tone: 'warning' },
  Unhealthy: { text: 'Unhealthy', tone: 'failed' },
  Unknown: { text: 'Health not known', tone: 'skipped' },
};

/** Who a report was written for. */
export const REPORT_AUDIENCE_TEXT: Record<ReportAudience, string> = {
  Owner: 'Written for the person it answers to', Manager: 'Written for its manager', Chain: 'Written for every manager above it',
};

/** How a wake ended. A quiet wake found nothing to do, so it is the plainest of all. */
export const WAKE_OUTCOME: Record<WakeOutcome, RecordWord> = {
  Quiet: { text: 'Quiet', tone: 'skipped' },
  Acted: { text: 'Acted', tone: 'success' },
  Attention: { text: 'Needs a person', tone: 'warning' },
  Escalated: { text: 'Escalated', tone: 'info' },
  Failed: { text: 'Failed', tone: 'failed' },
  Skipped: { text: 'Skipped', tone: 'skipped' },
  Unreported: { text: 'Ended without a result', tone: 'warning' },
};

/** Why a wake started. */
export const WAKE_REASON_TEXT: Record<WakeSource, string> = {
  Schedule: 'Its schedule came due',
  Manual: 'Someone woke it by hand',
  Webhook: 'A message from another system',
  Event: 'Something happened in Armada',
  GitHub: 'Something happened on GitHub',
};

const WAKE_WAITING: RecordWord = { text: 'Waiting to start', tone: 'skipped' };
const WAKE_RUNNING: RecordWord = { text: 'Running', tone: 'info' };
const ORDER_HELD: RecordWord = { text: 'Waits for a person', tone: 'warning' };
const ORDER_STATE: Record<StandingOrder['state'], RecordWord> = {
  Active: { text: 'Active', tone: 'success' }, Paused: { text: 'Paused', tone: 'skipped' }, Draft: { text: 'Draft', tone: 'skipped' }, Frozen: { text: 'Frozen', tone: 'warning' },
};

/** Where a wake stands: how it ended, or that it runs or waits. */
export function wakeWord(wake: Pick<Wake, 'state' | 'outcome'>): RecordWord {
  if (wake.outcome) return WAKE_OUTCOME[wake.outcome] ?? { text: wake.outcome, tone: 'skipped' };
  return wake.state === 'Running' ? WAKE_RUNNING : WAKE_WAITING;
}

/** Where a standing order stands. One that raised something waits for a person, whatever its state says. */
export function orderWord(order: Pick<StandingOrder, 'state' | 'isHeld'>): RecordWord {
  if (order.isHeld && order.state === 'Active') return ORDER_HELD;
  return ORDER_STATE[order.state] ?? { text: order.state, tone: 'skipped' };
}

const EVERY_MINUTES = 'Every {{count}} minutes';
const EVERY_HOURS = 'Every {{count}} hours';
const ONCE_AN_HOUR = 'Every hour';
const ONCE_A_DAY = 'Every day';
const CRON = 'On the schedule {{cron}} ({{zone}})';

/** When a standing order wakes, in words: "Every 30 minutes", or its cron schedule with the time zone. */
export function scheduleWords(t: Translate, order: Pick<StandingOrder, 'definition' | 'currentIntervalMinutes'>): string {
  const { schedule, cronExpression, timeZone } = order.definition;
  if (schedule === 'Cron') return t(CRON, { cron: cronExpression ?? '', zone: timeZone || 'UTC' });
  const minutes = order.currentIntervalMinutes;
  if (minutes === 60) return t(ONCE_AN_HOUR);
  if (minutes === 1440) return t(ONCE_A_DAY);
  return minutes > 60 && minutes % 60 === 0 ? t(EVERY_HOURS, { count: minutes / 60 }) : t(EVERY_MINUTES, { count: minutes });
}

/** One wake, or a run of quiet ones shown as a single line that opens. */
export type WakeRun = { key: string; wake: Wake; quiet: null } | { key: string; wake: null; quiet: Wake[] };

/** Quiet wakes that follow each other from this many on are shown as one line. */
export const QUIET_RUN = 3;

/** The wakes with each run of quiet ones folded into one line, so a calm night is visible without hiding what happened. */
export function foldQuiet(wakes: readonly Wake[], least = QUIET_RUN): WakeRun[] {
  const out: WakeRun[] = [];
  let run: Wake[] = [];
  const flush = () => {
    if (run.length >= least) out.push({ key: `quiet-${run[0].id}`, wake: null, quiet: run });
    else for (const wake of run) out.push({ key: wake.id, wake, quiet: null });
    run = [];
  };
  for (const wake of wakes) {
    if (wake.outcome === 'Quiet') { run.push(wake); continue; }
    flush();
    out.push({ key: wake.id, wake, quiet: null });
  }
  flush();
  return out;
}

/** A figure with its unit ("12", "3.5 h"). `format` writes the number the way the reader's language does. */
export function metricValue(metric: Pick<ReportMetric, 'value' | 'unit'>, format: (value: number) => string = String): string {
  return metric.unit ? `${format(metric.value)} ${metric.unit}` : format(metric.value);
}

/** The figures that Armada counts for a brief; their labels arrive in English. */
const COUNTED_LABELS = [
  'Acts the organization took without asking since the last brief',
  'Decisions work waits on waiting for you',
  'Problems that stopped work waiting for you',
  'Notices waiting for you',
];

/** The label of a figure: translated when Armada counted it, and the employee's own words otherwise. */
export function metricLabel(t: Translate, metric: Pick<ReportMetric, 'label' | 'counted' | 'name'>): string {
  const label = metric.label || metric.name;
  return metric.counted ? t(label) : label;
}

/** What each Needs You tier holds. */
export const TIER_TEXT: Record<InboxTier, { label: string; hint: string }> = {
  Decision: { label: 'Requests that wait for your answer', hint: 'Work stands still until you answer.' },
  Problem: { label: 'Problems to fix', hint: 'Something stopped and needs you.' },
  Notice: { label: 'Good to know', hint: 'Nothing waits on you.' },
};

/** How an item reaches a person. */
export const DELIVERY_MODE_TEXT: Record<DeliveryMode, { label: string; hint: string }> = {
  PushNow: { label: 'Send it right away', hint: 'A notification now. The item also waits in Needs You.' },
  HeldForBrief: { label: 'Keep it for the next brief', hint: 'No notification. The next brief counts it.' },
  InAppOnly: { label: 'Only show it in Needs You', hint: 'No notification.' },
};

/** The kinds of Needs You items a person can make an exception for, in the order they are offered. */
export const NEEDS_YOU_KIND_TEXT: Record<string, string> = {
  proposal: 'Employees that ask for approval',
  cli_permission: 'CLI permission requests',
  review: 'Mission reviews',
  deployment_approval: 'Deployment approvals',
  wake_attention: 'Wakes that need a person',
  failed: 'Failed missions',
  landing_failed: 'Failed landings',
  merge_failed: 'Failed merges',
  deployment_failed: 'Failed deployments',
  stalled_captain: 'Stalled captains',
  selection_blocked: 'Missions that find no captain',
  background_job_failed: 'Failed background jobs',
  model_alert: 'Model alerts',
};

/** Every display string above. */
export const EXECUTIVE_RECORD_KEYS: string[] = [...new Set([
  ...Object.values(REPORT_KIND_TEXT), ...Object.values(REPORT_HEALTH).map((word) => word.text), ...Object.values(REPORT_AUDIENCE_TEXT),
  ...Object.values(WAKE_OUTCOME).map((word) => word.text), ...Object.values(WAKE_REASON_TEXT), WAKE_WAITING.text, WAKE_RUNNING.text,
  ORDER_HELD.text, ...Object.values(ORDER_STATE).map((word) => word.text), EVERY_MINUTES, EVERY_HOURS, ONCE_AN_HOUR, ONCE_A_DAY, CRON, ...COUNTED_LABELS,
  ...Object.values(TIER_TEXT).flatMap((text) => [text.label, text.hint]), ...Object.values(DELIVERY_MODE_TEXT).flatMap((text) => [text.label, text.hint]),
  ...Object.values(NEEDS_YOU_KIND_TEXT),
])];
