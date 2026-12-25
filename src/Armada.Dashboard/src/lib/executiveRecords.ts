import type { DeliveryMode, ReportAudience, ReportHealth, ReportMetric, StandingOrder, Wake, WakeOutcome } from 'armada-ai-client/types/models';
import type { BadgeTone } from './badgeTypes';
import { CRON_REPEAT_TEXT, CRON_WEEKDAY_TEXT, WAKE_OUTCOME_NAME, WAKE_SOURCE_TEXT, wasCancelled } from './standingOrders';
import { DELIVERY_KIND_TEXT, DELIVERY_MODE_TEXT, DELIVERY_TIERS } from './deliveryPreferences';
import { COUNTED_METRIC_TEXT, REPORT_HEALTH_TEXT, REPORT_KIND_TEXT } from './reports';

// What the mobile app and VS Code need for reports, standing orders, wakes and delivery preferences beyond the words of
// reports.ts, standingOrders.ts and deliveryPreferences.ts: the tone of each state, a run of quiet wakes as one line, figures
// with their unit. A word that one of those files has is taken from there. EXECUTIVE_RECORD_KEYS lists every catalog key these
// clients show through constants, so a test can check that each has a translation.

/** A state in words, with the tone of its badge. The words always say what the color does. */
export interface RecordWord {
  text: string;
  tone: BadgeTone;
}

const HEALTH_TONE: Record<ReportHealth, BadgeTone> = { Healthy: 'success', AtRisk: 'warning', Unhealthy: 'failed', Unknown: 'skipped' };

/** The state of an area as the employee reported it; a state this client does not know reads as not known. */
export function healthWord(health: ReportHealth): RecordWord {
  return { text: REPORT_HEALTH_TEXT[health] ?? REPORT_HEALTH_TEXT.Unknown, tone: HEALTH_TONE[health] ?? 'skipped' };
}

/** Who a report was written for. */
export const REPORT_AUDIENCE_TEXT: Record<ReportAudience, string> = {
  Owner: 'Written for the person it answers to', Manager: 'Written for its manager', Chain: 'Written for every manager above it',
};

/** The tone of each outcome. A quiet wake found nothing to do, so it is the plainest of all. */
const OUTCOME_TONE: Record<WakeOutcome, BadgeTone> = {
  Quiet: 'skipped', Acted: 'success', Attention: 'warning', Escalated: 'info', Failed: 'failed', Skipped: 'skipped', Unreported: 'warning',
};

const WAKE_WAITING: RecordWord = { text: 'Waiting to start', tone: 'skipped' };
const WAKE_RUNNING: RecordWord = { text: 'Running', tone: 'info' };
const ORDER_HELD: RecordWord = { text: 'Waits for an answer', tone: 'warning' };
const ORDER_TONE: Record<StandingOrder['state'], BadgeTone> = { Active: 'success', Paused: 'skipped', Draft: 'skipped', Frozen: 'warning' };

/** Where a wake stands: how it ended, or that it runs or waits. */
export function wakeWord(wake: Pick<Wake, 'state' | 'outcome' | 'source' | 'startedUtc' | 'endedUtc' | 'dueUtc'>): RecordWord {
  if (wasCancelled(wake)) return { text: 'Cancelled', tone: 'skipped' };
  if (wake.outcome) return { text: WAKE_OUTCOME_NAME[wake.outcome] ?? wake.outcome, tone: OUTCOME_TONE[wake.outcome] ?? 'skipped' };
  return wake.state === 'Running' ? WAKE_RUNNING : WAKE_WAITING;
}

/** Where a standing order stands. One that raised something waits for an answer, whatever its state says. */
export function orderWord(order: Pick<StandingOrder, 'state' | 'isHeld'>): RecordWord {
  if (order.isHeld && order.state === 'Active') return ORDER_HELD;
  return { text: order.state, tone: ORDER_TONE[order.state] ?? 'skipped' };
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

/** A figure with its unit ("12", "3.5 h", "86%"). `format` writes the number the way the reader's language does. */
export function metricValue(metric: Pick<ReportMetric, 'value' | 'unit'>, format: (value: number) => string = String): string {
  if (metric.unit === '%') return `${format(metric.value)}%`;
  return metric.unit ? `${format(metric.value)} ${metric.unit}` : format(metric.value);
}

/** What each way of delivery means for an item. */
export const DELIVERY_MODE_HINT: Record<DeliveryMode, string> = {
  PushNow: 'A notification now. The item also waits in Needs You.', HeldForBrief: 'No notification. The next brief counts it.', InAppOnly: 'No notification.',
};

/** Every catalog key the clients show through a constant of these files. */
export const EXECUTIVE_RECORD_KEYS: string[] = [...new Set([
  ...Object.values(REPORT_KIND_TEXT), ...Object.values(REPORT_HEALTH_TEXT), ...Object.values(REPORT_AUDIENCE_TEXT), ...Object.values(COUNTED_METRIC_TEXT), ...Object.keys(OUTCOME_TONE), ...Object.values(WAKE_SOURCE_TEXT),
  WAKE_WAITING.text, WAKE_RUNNING.text, ORDER_HELD.text, ...Object.keys(ORDER_TONE), ...Object.values(CRON_REPEAT_TEXT), ...CRON_WEEKDAY_TEXT,
  ...DELIVERY_TIERS.flatMap((tier) => [tier.label, tier.detail]), ...Object.values(DELIVERY_MODE_TEXT), ...Object.values(DELIVERY_MODE_HINT), ...Object.values(DELIVERY_KIND_TEXT),
])];
