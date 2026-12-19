/*
 * The sections of a mission page about how its work was broken down and given out: the slices of a plan with their fit, who
 * does the mission and why, and the artifacts it stored. Pure, for tests.
 */

import type { Artifact, CaptainSelectionDecisionView, EnumerationResult, Finding, MissionAssignmentExplanation, PlanFitReport } from 'armada-ai-client/types/models';
import type { BadgeTone } from '@dashboard/lib/badgeTypes';
import { findingPlace, findingTitle, isUnsettledFinding } from '@dashboard/lib/feedback';
import { findingOutcome } from '@dashboard/lib/feedbackWords';
import { formatBytes } from '@dashboard/lib/format';
import { assignedCaptain, blocksDispatch, CHOOSER_TEXT, fitSentences, fitWord, otherFindings, planFitSummary, sizeWords } from '@dashboard/lib/sliceFitWords';
import { answerText } from '@dashboard/lib/workspaceKinds';
import { selectionReasonKey } from '@dashboard/lib/usageSelection';
import { activeLocale, t, tf } from '../../i18n';
import { relative } from '../executive/recordTree';
import { dutyName } from '../organization/organizationText';
import { describeTarget } from './captainTargets';
import type { DetailField, DetailSection, Tone } from './detailHtml';

const TONES: Record<BadgeTone, Tone> = { success: 'ok', info: 'info', running: 'info', warning: 'warn', failed: 'error', pending: 'info', cancelled: 'muted', skipped: 'muted' };

/** Opens one finding (findingCommands.ts registers it; this module stays free of vscode). */
const OPEN_FINDING = 'armada.findings.open';

/** Captains passed over that the page names; the dashboard lists all of them. */
const MAX_PASSED_OVER = 10;

type NameLookup = (id: string) => string | undefined;

const say = (text: string, params?: Record<string, string | number | null | undefined>): string => (params ? tf(text, params) : t(text));
const count = (value: number): string => value.toLocaleString(activeLocale());

/** The slices of a plan: who does each, on what, how large it is, its fit mark and why. An Error says it could not be read. */
export function planSections(report: PlanFitReport | Error | undefined, captainName: NameLookup, loginName: NameLookup): DetailSection[] {
  if (report instanceof Error) return [{ kind: 'text', title: 'Who does what', tone: 'error', text: `${t('The slices of this plan could not be read.')} ${report.message}` }];
  if (!report?.slices?.length) return [];
  const summary = planFitSummary(report, say);
  const problems = otherFindings(report);
  const sections: DetailSection[] = [{
    kind: 'list',
    title: `${t('Who does what')}: ${summary.text}`,
    items: report.slices.map((slice) => {
      const fit = fitWord(slice.result);
      return {
        label: `${slice.slice}. ${slice.title || t('Untitled')}`,
        status: { label: fit.text, tone: TONES[fit.tone] },
        description: [`${slice.employeeName ?? t('No employee named')} (${dutyName(slice.duty)})`, describeTarget(slice.captainTarget, captainName, loginName), slice.tier ? t(slice.tier) : '', sizeWords(slice.estimate, say, count), slice.verifier ? tf('Checked by {{name}}', { name: slice.verifier }) : ''].filter(Boolean).join(' \u00b7 '),
        detail: fitSentences(slice, say, count).join(' '),
      };
    }),
  }];
  if (problems.length) {
    sections.unshift({ kind: 'text', title: 'The plan has a problem', tone: 'error', text: problems.map((p) => tf('Slice {{number}}: {{problem}}', { number: p.slice, problem: p.message })).join('\n') });
  } else if (report.slices.some((slice) => blocksDispatch(slice.result))) {
    sections.unshift({ kind: 'text', title: 'This plan is not dispatched as it stands', tone: 'warn', text: t('Give the slices that do not fit to someone else, or send the plan back. Open the mission in the dashboard to change who does a slice.') });
  }
  return sections;
}

/**
 * Who does a mission and why: the employee and what gave it the work, the captain and who chose it, the fit and how often
 * this pairing passed the first time, then the captains passed over. `selection` is the rest of the captain's choice
 * (strategy, login), in the rows of the selection section.
 */
export function assignmentSections(answer: MissionAssignmentExplanation | undefined, selection: DetailSection | undefined, decision?: CaptainSelectionDecisionView | null): DetailSection[] {
  if (!answer) return selection ? [selection] : [];
  const record = (answer.trackRecord ?? []).reduce((sum, row) => ({ verified: sum.verified + row.verified, firstPass: sum.firstPass + row.firstPass }), { verified: 0, firstPass: 0 });
  // The selection section names the captain and the reason too; here they have rows of their own.
  const rest = selection?.kind === 'fields' ? selection.rows.filter((row) => row.label !== 'Captain' && row.label !== 'Why') : [];
  const passedOver = answer.passedOver ?? [];
  const rows: DetailField[] = [
    { label: 'Employee', value: answer.employeeName ? `${answer.employeeName} (${dutyName(answer.duty)})` : dutyName(answer.duty), link: answer.employeeId ? { command: 'armada.employee.open', args: [answer.employeeId] } : undefined },
    { label: 'Why this employee', value: answer.employeeReason },
    { label: 'Captain', value: assignedCaptain(answer, say), link: answer.captainId ? { command: 'armada.captain.open', args: [answer.captainId] } : undefined },
    { label: 'Why this captain', value: [answer.captainId || answer.chooser !== 'Default' ? `${t(CHOOSER_TEXT[answer.chooser] ?? CHOOSER_TEXT.Default)}.` : '', decision?.reasonCode ? t(selectionReasonKey(decision.reasonCode)) : ''].filter(Boolean).join(' ') },
    ...rest,
    { label: 'Size', value: answer.fitResult ? t(fitWord(answer.fitResult).text) : '' },
    { label: 'Record', value: record.verified > 0 ? tf('{{passed}} of {{count}} jobs on this captain passed the first time', { passed: record.firstPass, count: record.verified }) : '' },
  ];
  const sections: DetailSection[] = [{ kind: 'fields', title: 'Who does it and why', rows: rows.filter((row) => row.value) }];
  if (passedOver.length) {
    sections.push({
      kind: 'list', title: tf('Captains not chosen ({{count}})', { count: passedOver.length }),
      items: passedOver.slice(0, MAX_PASSED_OVER).map((c) => ({
        label: c.captainName ?? c.captainId, description: [c.model ?? '', t(selectionReasonKey(c.reason))].filter(Boolean).join(' \u00b7 '), link: { command: 'armada.captain.open', args: [c.captainId] },
      })),
    });
  }
  return sections;
}

/** What reviewers found in a mission and what became of each; nothing without any. */
export function findingSections(page: EnumerationResult<Finding> | Error | undefined): DetailSection[] {
  if (page instanceof Error) return [{ kind: 'text', title: 'Findings', tone: 'error', text: `${t('The findings could not be read.')} ${page.message}` }];
  if (!page?.objects?.length) return [];
  return [{
    kind: 'list',
    title: tf('Findings ({{count}})', { count: count(page.totalRecords ?? page.objects.length) }),
    items: page.objects.map((finding) => ({
      label: findingTitle(finding),
      status: { label: findingOutcome(say, finding), tone: isUnsettledFinding(finding) ? 'warn' : 'ok' },
      description: [finding.authorEmployeeName, findingPlace(finding)].filter(Boolean).join(' \u00b7 '),
      link: { command: OPEN_FINDING, args: [finding.id] },
    })),
  }];
}

/** What a mission without a repository answered, as a page to read; nothing until it wrote something. */
export function answerSections(output: string | null | undefined): DetailSection[] {
  const answer = answerText(output);
  return answer ? [{ kind: 'markdown', text: `## ${t('Answer')}\n\n${answer}` }] : [];
}

/** The artifacts of a mission. A mission without a repository answers with one, so there an empty list says so. */
export function artifactSections(page: EnumerationResult<Artifact> | Error | undefined, expected: boolean): DetailSection[] {
  if (page instanceof Error) return expected ? [{ kind: 'text', title: 'Artifacts', tone: 'error', text: `${t('The artifacts could not be read.')} ${page.message}` }] : [];
  const artifacts = page?.objects ?? [];
  if (!page || (!artifacts.length && !expected)) return [];
  return [{
    kind: 'list',
    title: artifacts.length ? tf('Artifacts ({{count}})', { count: page.totalRecords ?? artifacts.length }) : 'Artifacts',
    empty: 'No artifacts yet. What this mission writes appears here.',
    items: artifacts.map((artifact) => ({
      label: artifact.name, description: `${formatBytes(artifact.sizeBytes)} \u00b7 ${relative(artifact.createdUtc)}`, link: { command: 'armada.artifact.open', args: [artifact.id] },
    })),
  }];
}
