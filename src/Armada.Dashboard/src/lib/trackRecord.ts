import type { Duty, Employee, EmployeeTrackRecordReport, ReviewerDetection, TrackRecordRate } from 'armada-ai-client/types/models';
import type { ReviewerBatteryResult, ReviewerBatteryRun } from 'armada-ai-client/types/reliability';
import type { Translate } from './deploymentApprovalLabel';

/*
 * An employee's track record in everyday words. A rate is never a bare number: it comes with its counts and the range the
 * true value likely lies in, and when that range is wide the range itself is the headline. English catalog keys, translated
 * with t(). No React and no DOM: the dashboard, the mobile app and the VS Code extension read this file.
 */

/** The words of the track record on every surface. */
export const TRACK_RECORD_TEXT = {
  title: 'Track record',
  intro: 'How well this employee catches defects. Armada gives it changes with planted defects and clean ones, so the right answers are known.',
  notMeasured: 'Nobody has measured yet how well this employee catches defects.',
  noWork: 'This employee has finished no work yet, so there is nothing to show.',
  found: 'Planted defects found',
  stopped: 'Clean changes stopped by mistake',
  upheld: 'Findings that held up',
  work: 'Attempts that succeeded',
  measured: 'Measured',
  model: 'Model',
  inUse: 'Definition in use',
  earlier: 'Earlier definition',
  upheldHelp: 'Of everything it reported in real reviews, the share that was accepted or upheld.',
  noFindings: 'None reported yet',
} as const;

/** An interval wider than this many points of 100 says more than the rate in the middle of it. */
export const FEW_SAMPLES_WIDTH = 0.2;

/** A rate as a headline and the line under it. */
export interface RateReading {
  headline: string;
  detail: string;
  /** Too few samples for one number: the headline is a range. */
  few: boolean;
}

/** A share in whole percent. Only a share of all or of nothing reads as 100% or 0%. */
export function percentText(share: number): string {
  const percent = Math.round(share * 100);
  if (percent === 100 && share < 1) return '99%';
  if (percent === 0 && share > 0) return '1%';
  return `${percent}%`;
}

/** What a rate says, honestly: one number when enough was counted, the likely range when it was not, null when nothing was. */
export function readRate(t: Translate, rate: TrackRecordRate | null | undefined, formatNumber: (value: number) => string = String): RateReading | null {
  if (!rate || rate.of <= 0 || rate.rate === null || rate.rate === undefined) return null;
  const low = percentText(rate.lower ?? 0);
  const high = percentText(rate.upper ?? 1);
  const counts = { count: formatNumber(rate.count), of: formatNumber(rate.of) };
  if ((rate.upper ?? 1) - (rate.lower ?? 0) > FEW_SAMPLES_WIDTH)
    return { few: true, headline: t('{{low}} to {{high}}', { low, high }), detail: t('{{count}} of {{of}}, too few to be sure', counts) };
  return { few: false, headline: percentText(rate.rate), detail: t('{{count}} of {{of}}, likely {{low}} to {{high}}', { ...counts, low, high }) };
}

/** A rate in one line, for lists and text pages. */
export function rateLine(t: Translate, rate: TrackRecordRate | null | undefined, formatNumber?: (value: number) => string): string {
  const reading = readRate(t, rate, formatNumber);
  return reading ? `${reading.headline} (${reading.detail})` : t('Not measured');
}

/** Whether an employee checks the work of others, so that a reviewer battery can measure it. */
export function checksWork(employee: Pick<Employee, 'duties'>): boolean {
  const judge: Duty = 'Judge';
  return employee.duties.includes(judge);
}

/** The model behind a measurement, as people name it. */
export function measuredModel(t: Translate, identity: string): string {
  return identity.startsWith('model:') ? identity.slice('model:'.length) : t('Default model');
}

/** Whether a measurement is of an earlier definition of the employee. */
export function isEarlierDefinition(row: Pick<ReviewerDetection, 'revisionId'>, currentRevisionId: string | null | undefined): boolean {
  return !!row.revisionId && !!currentRevisionId && row.revisionId !== currentRevisionId;
}

/** What a measurement leaves out, or null. */
export function unreviewedText(t: Translate, row: Pick<ReviewerDetection, 'unreviewed'>, formatNumber: (value: number) => string = String): string | null {
  return row.unreviewed > 0 ? t('Changes without an answer: {{count}}. They count in neither number.', { count: formatNumber(row.unreviewed) }) : null;
}

/** Why the share of findings that held up may still change, or null. */
export function unsettledText(t: Translate, record: Pick<EmployeeTrackRecordReport, 'findings'>, formatNumber: (value: number) => string = String): string | null {
  return record.findings.unsettled > 0 ? t('Not settled yet: {{count}}. Until then they count as not held up.', { count: formatNumber(record.findings.unsettled) }) : null;
}

/** The attempts behind a track record, over every duty, captain and model. */
export function attemptsOf(record: Pick<EmployeeTrackRecordReport, 'records'>): { succeeded: number; attempts: number } {
  return record.records.reduce((sum, row) => ({ succeeded: sum.succeeded + row.successCount, attempts: sum.attempts + row.sampleCount }), { succeeded: 0, attempts: 0 });
}

/** The plain statement when there is nothing to show, or null when something was measured. */
export function emptyRecordText(record: EmployeeTrackRecordReport, checks: boolean): string | null {
  if (record.detection.length > 0 || record.findings.raised > 0 || attemptsOf(record).attempts > 0) return null;
  return checks ? TRACK_RECORD_TEXT.notMeasured : TRACK_RECORD_TEXT.noWork;
}

/** Roughly what one run of a reviewer battery uses. */
export function runEstimate(t: Translate, run: Pick<ReviewerBatteryRun, 'estimatedTokens'>, formatTokens: (value: number) => string): string {
  return run.estimatedTokens === null || run.estimatedTokens === undefined ? t('Not known yet') : t('About {{tokens}} tokens', { tokens: formatTokens(run.estimatedTokens) });
}

/** Roughly what a whole reviewer battery uses, and what of it nobody can tell yet. */
export function batteryEstimate(t: Translate, result: ReviewerBatteryResult, formatTokens: (value: number) => string): string {
  const runs = result.runs.filter((run) => !run.skippedReason);
  const known = runs.filter((run) => run.estimatedTokens !== null && run.estimatedTokens !== undefined);
  const tokens = formatTokens(known.reduce((sum, run) => sum + (run.estimatedTokens ?? 0), 0));
  if (known.length === 0) return t('Nobody can tell yet how many tokens this uses: there is no earlier measurement on these captains.');
  if (known.length < runs.length) return t('About {{tokens}} tokens, judged by earlier measurements, and more for the captains without one.', { tokens });
  return t('About {{tokens}} tokens, judged by earlier measurements.', { tokens });
}
