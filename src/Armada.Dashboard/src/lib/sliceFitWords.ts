import type { MissionAssignmentExplanation, PlanFitReport, RoutingChooser, SliceChoiceSource, SliceEstimate, SliceFit, SliceFitResult } from 'armada-ai-client/types/models';
import type { BadgeTone } from './badgeTypes';
import type { Translate } from './deploymentApprovalLabel';

// The words for the slices of a plan and for who runs a mission, shared by the clients: the fit mark and the sentence that
// explains it, the size of a slice, who chose it, and why an employee and a captain have a mission. Every string is an
// English catalog key; SLICE_FIT_KEYS lists the ones kept in constants, so a test can check that each has a translation.

/** A fit mark in words, with the tone of its badge. The words always say what the color does. */
export interface FitWord {
  text: string;
  tone: BadgeTone;
}

/** The fit mark of a slice. Only the two failed ones keep a plan from being dispatched. */
export const FIT_WORD: Record<SliceFitResult, FitWord> = {
  Fits: { text: 'Fits', tone: 'success' },
  TooLarge: { text: 'Too large', tone: 'failed' },
  NoCandidate: { text: 'No captain can take it', tone: 'failed' },
  Unknown: { text: 'Size not checked', tone: 'warning' },
};

/** Who decided who does a slice. */
export const SLICE_CHOICE_TEXT: Record<SliceChoiceSource, string> = {
  Planner: 'The plan named them', Person: 'A person chose them', Executive: 'An executive chose them', Default: 'Nobody named anyone, so Armada chose',
};

/** Who chose the captain of a mission, as a reason. */
export const CHOOSER_TEXT: Record<RoutingChooser, string> = {
  Person: 'A person named the captain, the kind of captain or its tier',
  Executive: 'The executive that asked for the work chose it',
  Planner: 'The plan named it for this slice',
  Default: 'Nothing named a captain, so the usual routing chose it',
  Ladder: 'A weaker captain failed, so the mission moved to a stronger one',
};

/** The fit mark of a result; one this client does not know reads as not checked. */
export function fitWord(result: SliceFitResult | string | null | undefined): FitWord {
  return FIT_WORD[result as SliceFitResult] ?? FIT_WORD.Unknown;
}

/** Whether a slice keeps its plan from being dispatched. */
export function blocksDispatch(result: SliceFitResult): boolean {
  return result === 'TooLarge' || result === 'NoCandidate';
}

type Size = { files?: number | null; steps?: number | null; contextTokens?: number | null };

function sizeParts(size: Size, t: Translate, number: (value: number) => string): string[] {
  const parts: string[] = [];
  if (size.files != null) parts.push(t(size.files === 1 ? '1 file' : '{{count}} files', { count: number(size.files) }));
  if (size.steps != null) parts.push(t(size.steps === 1 ? '1 step' : '{{count}} steps', { count: number(size.steps) }));
  if (size.contextTokens != null) parts.push(t('{{count}} tokens of context', { count: number(size.contextTokens) }));
  return parts;
}

/** The size of a slice in one line: "2 files, 8 steps, 12,000 tokens of context"; empty without an estimate. */
export function sizeWords(estimate: SliceEstimate | null | undefined, t: Translate, number: (value: number) => string = String): string {
  return estimate ? sizeParts(estimate, t, number).join(', ') : '';
}

/** The limit a slice was compared with, in the same words; empty when nothing limits it. */
export function limitWords(fit: Pick<SliceFit, 'limit'>, t: Translate, number: (value: number) => string = String): string {
  const limit = fit.limit;
  return limit ? sizeParts({ files: limit.maxFiles, steps: limit.maxSteps, contextTokens: limit.maxContextTokens }, t, number).join(', ') : '';
}

/**
 * Why a slice has its fit mark, as sentences a person understands without the docs: what it is compared with, which number
 * is over, and what to do about it.
 */
export function fitSentences(fit: SliceFit, t: Translate, number: (value: number) => string = String): string[] {
  const size = sizeWords(fit.estimate, t, number);
  const limit = limitWords(fit, t, number);
  switch (fit.result) {
    case 'Fits':
      return [t('Its size is inside what {{name}} does reliably: {{limit}}.', { name: fit.employeeName ?? t('the employee'), limit })];
    case 'TooLarge':
      return [
        t('It is expected to take {{size}}, and the limit is {{limit}}.', { size, limit }),
        t('Split it, or give it to an employee or captain that does larger work.'),
      ];
    case 'NoCandidate':
      return [t('None of the captains it may run on can take it. Give it to another captain or employee.'), ...captainReasons(fit)];
    default:
      if (!size) return [t('It has no estimate, so nobody knows whether it is too large. It can still be dispatched.')];
      if (!limit) return [t('Nobody set how large a task its employee does reliably. It can still be dispatched.')];
      return [t('No captain is known to be able to take it. It can still be dispatched.'), ...captainReasons(fit)];
  }
}

/** What the Admiral says about each captain that cannot take a slice ("Name: reason"), as it wrote it. */
function captainReasons(fit: SliceFit): string[] {
  return (fit.reasons ?? []).slice(1);
}

/** The summary when every slice that was not checked has no estimate (the TUI's PlanSliceText says the same). */
export const NO_ESTIMATE_SUMMARY = '{count, plural, one {# slice has no estimate, so its size is not checked} other {# slices have no estimate, so their size is not checked}}';

/** What a plan's check found, in one line for the top of its slices. */
export function planFitSummary(report: PlanFitReport, t: Translate): FitWord {
  const blocked = report.slices.filter((slice) => blocksDispatch(slice.result)).length;
  const total = report.slices.length;
  if (blocked > 0) return { text: t(blocked === 1 ? '1 of {{total}} slices does not fit' : '{{count}} of {{total}} slices do not fit', { count: blocked, total }), tone: 'failed' };
  if (!report.fits) return { text: t('The plan has a problem'), tone: 'failed' };
  const unknown = report.slices.filter((slice) => slice.result === 'Unknown').length;
  const noEstimate = report.slices.filter((slice) => slice.result === 'Unknown' && !slice.estimate).length;
  if (unknown > 0 && noEstimate === unknown) return { text: t(NO_ESTIMATE_SUMMARY, { count: unknown }), tone: 'warning' };
  if (unknown > 0) return { text: t('{{count}} of {{total}} slices not checked for size', { count: unknown, total }), tone: 'warning' };
  return { text: t(total === 1 ? 'The slice fits' : 'All {{total}} slices fit', { total }), tone: 'success' };
}

/**
 * The problems of a plan that no fit mark shows (an employee that does not exist, a verifier that is also the builder),
 * with the slice each is in. The sentence is the Admiral's.
 */
export function otherFindings(report: PlanFitReport): PlanFitReport['findings'] {
  return (report.findings ?? []).filter((finding) => finding.code !== 'TooLarge' && finding.code !== 'NoCandidate');
}

/** Who runs a mission, in one line: the captain with its model and tier, or that none is assigned yet. */
export function assignedCaptain(answer: Pick<MissionAssignmentExplanation, 'captainId' | 'captainName' | 'model' | 'tier'>, t: Translate): string {
  if (!answer.captainId) return t('No captain is assigned yet');
  const detail = [answer.model, answer.tier ? t(answer.tier) : ''].filter(Boolean).join(', ');
  return `${answer.captainName ?? answer.captainId}${detail ? ` (${detail})` : ''}`;
}

/** Every catalog key kept in a constant of this file. */
export const SLICE_FIT_KEYS: readonly string[] = [...new Set([
  ...Object.values(FIT_WORD).map((word) => word.text), ...Object.values(SLICE_CHOICE_TEXT), ...Object.values(CHOOSER_TEXT),
])];
