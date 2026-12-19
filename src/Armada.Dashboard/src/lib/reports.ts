import type { Report, ReportHealth, ReportKind, ReportMetric } from 'armada-ai-client/types/models';
import { executivePath } from './askNavigation';
import type { Translate } from './deploymentApprovalLabel';

/** Reports and briefs: words, and where each number comes from. No React and no DOM. */

export function reportHref(report: Pick<Report, 'id' | 'employeeId'>): string {
  return `${executivePath(report.employeeId, 'reports')}&report=${encodeURIComponent(report.id)}`;
}

export const REPORT_KIND_TEXT: Record<ReportKind, string> = {
  Brief: 'Brief',
  Status: 'Status report',
  Incident: 'Incident report',
  Decision: 'Decision report',
  Handoff: 'Handoff report',
};

export const REPORT_HEALTH_TEXT: Record<ReportHealth, string> = {
  Healthy: 'Healthy',
  AtRisk: 'At risk',
  Unhealthy: 'Unhealthy',
  Unknown: 'Health not known',
};

/** The numbers that Armada counts itself, by name. The others are named by the employee that wrote the report. */
export const COUNTED_METRIC_TEXT: Record<string, string> = {
  acts_without_asking: 'Done without asking you',
  waiting_decision: 'Decisions that wait for you',
  waiting_problem: 'Problems that wait for you',
  waiting_notice: 'Notices that wait for you',
};

export function metricLabel(t: Translate, metric: ReportMetric): string {
  const counted = metric.counted ? COUNTED_METRIC_TEXT[metric.name] : undefined;
  return counted ? t(counted) : metric.label || metric.name;
}

/** The reasons the server gives for the health of an employee, in the client's language. An unknown one stays as written. */
export function healthReasonText(t: Translate, reason: string): string {
  const said = /^Its latest report \(\S+\) says (\w+)\.$/.exec(reason);
  if (said) return t('Its latest report says: {{health}}.', { health: t(REPORT_HEALTH_TEXT[said[1] as ReportHealth] ?? said[1]) });
  const wake = /^Its last wake ended (\w+)\.$/.exec(reason);
  if (wake) return t('Its last wake ended: {{outcome}}.', { outcome: t(wake[1]) });
  const waiting = /^(\d+) escalations? waits? for it\.$/.exec(reason);
  if (waiting) return t('{count, plural, one {# problem was passed up to it.} other {# problems were passed up to it.}}', { count: Number(waiting[1]) });
  const below = /^(\d+) employees? below it reports? Unhealthy\.$/.exec(reason);
  if (below) return t('{count, plural, one {# employee below it is unhealthy.} other {# employees below it are unhealthy.}}', { count: Number(below[1]) });
  return t(HEALTH_REASON_TEXT[reason] ?? reason);
}

const HEALTH_REASON_TEXT: Record<string, string> = {
  'A freeze holds it.': 'A freeze holds it.',
  'A freeze holds one of its direct reports.': 'A freeze holds one of its direct reports.',
  'Nothing measured is wrong, and no recent report says otherwise.': 'Nothing measured is wrong, and no recent report says otherwise.',
};

/** Record ids and the page each opens. Only records that have a page of their own. */
const RECORD_PATHS: Record<string, string> = {
  msn: '/missions', vyg: '/voyages', obj: '/objectives', vsl: '/vessels', emp: '/employees', wak: '/wakes', sor: '/standing-orders', trg: '/triggers',
  dpl: '/deployments', rel: '/releases', inc: '/incidents', chk: '/checks', mrg: '/merge-queue', ath: '/conversations', lin: '/lineages', cpt: '/captains',
};

/** Where the source of a number opens: a page here, a web address, or null when the source is only words. */
export function sourceLink(source: string | null | undefined): { to: string; external: boolean } | null {
  const text = (source ?? '').trim();
  if (/^\/(?![/\\])/.test(text)) return { to: text, external: false };
  if (/^https?:\/\//i.test(text)) return { to: text, external: true };
  const record = /^([a-z]{3})_\w+$/.exec(text);
  const path = record ? RECORD_PATHS[record[1]] : undefined;
  return path ? { to: `${path}/${encodeURIComponent(text)}`, external: false } : null;
}
