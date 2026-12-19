import type {
  Consult, ConsultState, Dispute, DisputeDecision, DisputeState, Escalation, EscalationLevel, EscalationSeverity, EscalationState, EscalationStepKind, Finding, FindingAct, FindingDisposition, FindingSeverity, FindingState, FindingSubjectKind,
  InboxItem, MessageThreadState,
} from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';

/*
 * Findings, disputes, escalations, consults and messages as the clients show them: addresses, and every state and choice in
 * everyday words. The tables hold English catalog keys, translated with t(). No React and no DOM: the mobile app and the
 * VS Code extension read this file too.
 */

/** The lists under Missions > Feedback, in the order of the tabs. */
export const FEEDBACK_VIEWS = ['findings', 'disputes', 'escalations', 'consults', 'messages'] as const;
export type FeedbackView = (typeof FEEDBACK_VIEWS)[number];

export const FEEDBACK_PATH = '/missions?tab=feedback';

/** One of the lists, opened on one employee when `employeeId` is given. */
export function feedbackHref(view: FeedbackView, employeeId?: string | null): string {
  return `${FEEDBACK_PATH}&view=${view}${employeeId ? `&employee=${encodeURIComponent(employeeId)}` : ''}`;
}

/** A finding. A dispute has the id of its finding and is shown on the same page. */
export const findingHref = (id: string) => `/findings/${encodeURIComponent(id)}`;
export const escalationHref = (id: string) => `/escalations/${encodeURIComponent(id)}`;
export const consultHref = (id: string) => `/consults/${encodeURIComponent(id)}`;
export const messageThreadHref = (id: string) => `/message-threads/${encodeURIComponent(id)}`;

/** The events that change any of these lists. */
export const FEEDBACK_EVENT_PREFIXES = ['finding.', 'dispute.', 'escalation.', 'consult.', 'message.'] as const;

// Findings

export const FINDING_STATES: readonly FindingState[] = ['Open', 'Answered', 'Reopened', 'Disputed', 'Closed'];
export const FINDING_STATE_TEXT: Record<FindingState, string> = {
  Open: 'Waits for an answer', Answered: 'Waits for a check', Reopened: 'Reopened', Disputed: 'In dispute', Closed: 'Settled',
};
export const FINDING_STATE_HELP_TEXT: Record<FindingState, string> = {
  Open: 'Whoever made the work must answer it: fix it, reject it with a reason, put it off, or name the finding that says the same.',
  Answered: 'It has an answer. Whoever raised it checks the answer next.',
  Reopened: 'The answer was not good enough. Whoever made the work must answer again.',
  Disputed: 'The two sides disagree. Their manager, or a person, decides once for both.',
  Closed: 'Nothing is left to do.',
};

export const FINDING_SUBJECT_TEXT: Record<FindingSubjectKind, string> = {
  Change: 'A change', Plan: 'The plan', Specification: 'The specification', Instructions: 'Its instructions', Report: 'A report', Release: 'A release',
};

export const FINDING_SEVERITY_TEXT: Record<FindingSeverity, string> = { Blocking: 'Blocks the work', NonBlocking: 'Does not block' };

export const FINDING_DISPOSITIONS: readonly FindingDisposition[] = ['Fixed', 'Rejected', 'Deferred', 'Duplicate'];
export const FINDING_DISPOSITION_TEXT: Record<FindingDisposition, string> = {
  Fixed: 'Fixed', Rejected: 'Rejected', Deferred: 'Put off', Duplicate: 'Already reported',
};
export const FINDING_DISPOSITION_HELP_TEXT: Record<FindingDisposition, string> = {
  Fixed: 'It was right, and the fix is committed.',
  Rejected: 'It is wrong. Say why.',
  Deferred: 'It is right and belongs to later work. The backlog keeps it.',
  Duplicate: 'Another finding says the same.',
};

export const FINDING_ACT_TEXT: Record<FindingAct, string> = {
  Filed: 'Raised', Disposed: 'Answered', Verified: 'Answer accepted', Reopened: 'Answer not accepted', Decided: 'Dispute decided',
  AmendmentStarted: 'The planner started to change the plan', AmendmentRefused: 'The plan was not changed', Escalated: 'Passed up for a decision',
};

/** What was said after the answer was checked: accepted, not accepted, or null while nobody checked it. */
export function findingCheckText(finding: Pick<Finding, 'verification' | 'state' | 'disposition'>): string | null {
  if (finding.verification === 'Verified') return 'Accepted';
  if (finding.verification === 'Reopened') return 'Not accepted';
  return finding.disposition && finding.state === 'Closed' ? 'Needed no check' : null;
}

/** Whether the finding turned out right, as one sentence, or null while that is open. */
export function findingUpheldText(finding: Pick<Finding, 'upheld'>): string | null {
  if (finding.upheld == null) return null;
  return finding.upheld ? 'The finding was right.' : 'The finding was not right.';
}

/** The first line of a finding, for a list, a title or a link. */
export function findingTitle(finding: Pick<Finding, 'scenario' | 'id'>): string {
  return finding.scenario.split('\n').find((line) => line.trim())?.trim() ?? finding.id;
}

/** The file and line it is about, or null. */
export function findingPlace(finding: Pick<Finding, 'file' | 'line'>): string | null {
  return finding.file ? `${finding.file}${finding.line ? `:${finding.line}` : ''}` : null;
}

/** True while somebody still has to act on it. */
export function isUnsettledFinding(finding: Pick<Finding, 'state'>): boolean {
  return finding.state !== 'Closed';
}

// Disputes

export const DISPUTE_STATE_TEXT: Record<DisputeState, string> = { Open: 'Waits for a decision', Decided: 'Decided', Cancelled: 'No longer needed' };

/** The decisions a person may take, in the order they are offered. Escalate is a manager's alone. */
export const DISPUTE_CHOICES: readonly { decision: Exclude<DisputeDecision, 'Escalate'>; option: string; label: string; help: string }[] = [
  { decision: 'Uphold', option: 'uphold', label: 'The finding stands', help: 'It must be fixed. The work goes back for one more round.' },
  { decision: 'Overrule', option: 'overrule', label: 'The finding is dropped', help: 'It is closed, and the review runs again.' },
  { decision: 'AmendPlan', option: 'amend_plan', label: 'Change the plan', help: 'Neither side is right. The planner changes the plan.' },
  { decision: 'AmendSpecification', option: 'amend_specification', label: 'Change the specification', help: 'Neither side is right. What was asked for changes.' },
];

/** What was decided, as a catalog key. */
export function disputeDecisionText(decision: DisputeDecision | null | undefined): string | null {
  if (!decision) return null;
  return decision === 'Escalate' ? 'Passed up' : DISPUTE_CHOICES.find((choice) => choice.decision === decision)?.label ?? decision;
}

// Escalations

export const ESCALATION_STATE_TEXT: Record<EscalationState, string> = { Open: 'Waits for an answer', Answered: 'Answered', Cancelled: 'No longer needed' };
export const ESCALATION_SEVERITY_TEXT: Record<EscalationSeverity, string> = { Normal: 'Normal', High: 'High', Critical: 'Critical' };
export const ESCALATION_LEVEL_TEXT: Record<EscalationLevel, string> = { Manager: 'A manager', Executive: 'An executive', Person: 'A person' };
export const ESCALATION_STEP_TEXT: Record<EscalationStepKind, string> = {
  Raised: 'Asked', RaisedAgain: 'Asked again', SkippedLevel: 'Went past a level, because it was answered before and came back', PassedUp: 'Passed up',
  TimedOut: 'Went up, because the manager did not answer in time', Answered: 'Answered', Cancelled: 'No longer needed',
};

/** The option its employee recommends, or null. Options are numbered from 1. */
export function recommendedOption(escalation: Pick<Escalation, 'options' | 'recommendation'>): string | null {
  return (escalation.recommendation ? escalation.options[escalation.recommendation - 1]?.label : null) ?? null;
}

/** What was answered: the option that was chosen, the words, or both. */
export function escalationAnswerText(escalation: Pick<Escalation, 'options' | 'answerOption' | 'answerText'>): string | null {
  const option = escalation.answerOption ? escalation.options[escalation.answerOption - 1]?.label : null;
  const text = escalation.answerText;
  return option && text ? `${option}: ${text}` : option || text || null;
}

// Consults

export const CONSULT_STATES: readonly ConsultState[] = ['Queued', 'Running', 'Answered', 'Unanswered', 'Failed', 'Cancelled'];
export const CONSULT_STATE_TEXT: Record<ConsultState, string> = {
  Queued: 'Waits to start', Running: 'Being answered', Answered: 'Answered', Unanswered: 'Ran out of time', Failed: 'Failed', Cancelled: 'Cancelled',
};
export const CONSULT_STATE_HELP_TEXT: Record<ConsultState, string> = {
  Queued: 'The employee that answers waits for a free captain.',
  Running: 'The employee answers now. It can read, and it changes nothing.',
  Answered: 'The answer went back to whoever asked.',
  Unanswered: 'The time for one question ran out, and the answer was stopped.',
  Failed: 'There is no answer. The reason is on the page.',
  Cancelled: 'Somebody stopped it.',
};

export function isFinalConsult(consult: Pick<Consult, 'state'>): boolean {
  return consult.state !== 'Queued' && consult.state !== 'Running';
}

// Messages

export const THREAD_STATE_TEXT: Record<MessageThreadState, string> = { Open: 'Open', Frozen: 'On hold', Closed: 'Closed' };
export const THREAD_STATE_HELP_TEXT: Record<MessageThreadState, string> = {
  Open: 'Anybody in it can write.',
  Frozen: 'A limit holds it, because nothing new came up. It opens again when a person writes in it.',
  Closed: 'It takes no more messages.',
};

/** When an employee reads what a person sends it, for the two ways to reach one. */
export const REACH_TEXT = {
  talk: 'A conversation. It answers now, while you wait.',
  message: 'A note. It reads it at its next run, and nobody waits.',
} as const;

// Needs You

/** The page that keeps the record of a Needs You item once it is answered, or null for a kind without one. */
export function inboxRecordHref(item: Pick<InboxItem, 'kind' | 'entityId'> | { kind?: string; entityId: string }): string | null {
  const id = item.entityId ?? '';
  if (id.startsWith('esc_')) return escalationHref(id);
  return id.startsWith('fnd_') ? findingHref(id) : null;
}

/** "Anna and Ben disagree" needs both names: the employee of a position, or a person. */
export function positionName(t: Translate, position: Dispute['author'], nameOf: (id: string) => string | null): string {
  return position.employeeId ? nameOf(position.employeeId) ?? position.employeeId : t('A person');
}
