import type { LineageOutcome, LineageState, LineageSummary, LineageTimelineEntry, LineageTimelineKind } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import { ESCALATION_LEVEL_TEXT, ESCALATION_STATE_TEXT, FINDING_SEVERITY_TEXT, FINDING_STATE_TEXT } from './feedback';
import { GUARD_TEXT } from './freezes';
import { GUARD_ACTION_TEXT } from './guards';
import { ATTENTION_KIND_TEXT } from './insights';
import { formatMissionDuration } from './missionActions';
import { formatUsd } from './usageCost';
import { STATUS_WORDS } from './statusDescriptions';

/*
 * What one piece of work took, and what happened in it, in the words the phone and VS Code share. English catalog keys. No
 * React and no DOM. Every count is the API's.
 */

export const LINEAGE_OUTCOME_TEXT: Record<LineageOutcome, string> = {
  Landed: 'A change landed', Finished: 'It finished, and no change landed', Failed: 'Every mission failed or was cancelled', Talked: 'A conversation, with no missions', Stopped: 'A person closed it',
};

export interface SummaryFact {
  key: string;
  /** A catalog key. */
  label: string;
  value: string;
}

/** What a lineage took, in the order a person asks. An open one counts up to now and has no outcome yet. Tokens with no known price are said, never counted as free. */
export function lineageFacts(t: Translate, summary: LineageSummary, state: LineageState, format: (value: number) => string = (value) => value.toLocaleString()): SummaryFact[] {
  const priced = formatUsd(summary.costMicros / 1000000) ?? '';
  const cost = summary.unpricedTokens >= summary.tokens
    ? t('Unknown, because none of these tokens has a known price')
    : summary.unpricedTokens > 0 ? t('{{cost}}, without {{tokens}} tokens that have no known price', { cost: priced, tokens: format(summary.unpricedTokens) }) : priced;
  return [
    ...(state === 'Closed' ? [{ key: 'outcome', label: 'How it ended', value: t(LINEAGE_OUTCOME_TEXT[summary.outcome] ?? summary.outcome) }] : []),
    { key: 'time', label: 'Time', value: formatMissionDuration(summary.durationMs, t) },
    { key: 'missions', label: 'Missions', value: summary.missionsFailed > 0 ? t('{{count}}, of which {{failed}} failed', { count: format(summary.missions), failed: format(summary.missionsFailed) }) : format(summary.missions) },
    { key: 'landed', label: 'Changes landed', value: format(summary.landed) },
    { key: 'acts', label: 'Decisions by people', value: format(summary.humanActs) },
    { key: 'employees', label: 'Employees who worked on it', value: format(summary.employees) },
    { key: 'hops', label: 'Highest hop', value: format(summary.highestHop) },
    { key: 'rework', label: 'Review rounds', value: format(summary.reworkRounds) },
    { key: 'findings', label: 'Findings', value: format(summary.findings) },
    { key: 'guards', label: 'Guard trips', value: format(summary.guardTrips) },
    { key: 'tokens', label: 'Tokens', value: summary.coordinationTokens > 0 ? t('{{tokens}}, of which {{coordination}} for managing the work', { tokens: format(summary.tokens), coordination: format(summary.coordinationTokens) }) : format(summary.tokens) },
    ...(summary.tokens > 0 ? [{ key: 'cost', label: 'API-equivalent cost', value: cost }] : []),
  ];
}

export const TIMELINE_KIND_TEXT: Record<LineageTimelineKind, string> = {
  Turn: 'Answer', Mission: 'Mission', Finding: 'Finding', Escalation: 'Question that went up', Guard: 'Limit', HumanAct: 'Decision by a person',
};
const TURN_KIND_TEXT: Record<string, string> = {
  Message: 'Answer to a message', FollowUp: 'Follow-up', Summary: 'Summary', Report: 'Report', Narration: 'Progress note', Consult: 'Answer to a question',
};
const ACT_TEXT: Record<string, string> = {
  Approved: 'Approved', Rejected: 'Denied', Applied: 'Applied', Dismissed: 'Dismissed', Retried: 'Retried', Cancelled: 'Cancelled', Edited: 'Edited', Messaged: 'Wrote a message', RolledBack: 'Rolled back', Released: 'Released', Closed: 'Closed', Answered: 'Answered',
};
const ENTRY_TEXT: Record<LineageTimelineKind, { label: Record<string, string>; state: Record<string, string> }> = {
  Turn: { label: TURN_KIND_TEXT, state: {} },
  Mission: { label: {}, state: STATUS_WORDS },
  Finding: { label: FINDING_SEVERITY_TEXT, state: FINDING_STATE_TEXT },
  Escalation: { label: ESCALATION_LEVEL_TEXT, state: ESCALATION_STATE_TEXT },
  Guard: { label: GUARD_TEXT, state: GUARD_ACTION_TEXT },
  HumanAct: { label: ATTENTION_KIND_TEXT, state: ACT_TEXT },
};

/** What an entry of the timeline is about and how it stands, in words. The title of a mission is its own and stays as it is. */
export function timelineWords(t: Translate, entry: LineageTimelineEntry): { what: string; state: string } {
  const words = ENTRY_TEXT[entry.kind];
  const what = entry.kind === 'Mission' ? entry.label : t(words?.label[entry.label] ?? entry.label);
  return { what, state: t(words?.state[entry.state] ?? entry.state) };
}

/** Every English word above that is not in a t() call, for the catalog tests of the clients. */
export const LINEAGE_WORDS: readonly string[] = [
  ...Object.values(LINEAGE_OUTCOME_TEXT), ...Object.values(TIMELINE_KIND_TEXT), ...Object.values(TURN_KIND_TEXT), ...Object.values(ACT_TEXT),
  'How it ended', 'Time', 'Missions', 'Changes landed', 'Decisions by people', 'Employees who worked on it', 'Highest hop', 'Review rounds', 'Findings', 'Guard trips', 'Tokens', 'API-equivalent cost',
  'Queued', 'Running', 'Finished', 'Failed', 'Cancelled', 'Interrupted',
];
