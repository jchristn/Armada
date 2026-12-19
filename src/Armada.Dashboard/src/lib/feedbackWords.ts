import type { Dispute, DisputeDecision, Finding, FindingDisposition, FindingState, GuardName, InboxItem } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import { inboxItemDetail } from './deploymentApprovalLabel';

// Words of the feedback loop (findings, disputes, escalations, guard freezes) that the phone and VS Code share.

/** Inbox kinds of the feedback loop, as the server names them (InboxItemKinds). Each takes a decision from a person. */
export const FEEDBACK_KINDS = {
  escalation: 'escalation',
  dispute: 'dispute',
  guardFreeze: 'guard_freeze',
  lineageRenewal: 'lineage_renewal',
} as const;

export type FeedbackKind = (typeof FEEDBACK_KINDS)[keyof typeof FEEDBACK_KINDS];

export function isFeedbackKind(kind: string | null | undefined): kind is FeedbackKind {
  return (Object.values(FEEDBACK_KINDS) as string[]).includes(kind ?? '');
}

/** What each kind is, in two or three words for the top of its card. */
export const FEEDBACK_KIND_TEXT: Record<FeedbackKind, string> = {
  escalation: 'A question for you',
  dispute: 'Two employees disagree',
  guard_freeze: 'Stopped by a limit',
  lineage_renewal: 'Long-running work',
};

/** What each guard limits, for a person who never read the guard table. Catalog keys. */
export const GUARD_LIMIT_TEXT: Record<GuardName, string> = {
  LineageWork: 'Limit: too much work from one start',
  LineageAge: 'Limit: one piece of work ran too long',
  RootsOpened: 'Limit: too many new pieces of work in a short time',
  RunsPerDay: 'Limit: too many runs in one day',
  DelegationDepth: 'Limit: assignments nested too deep',
  RetuneInterval: 'Limit: one employee changed again too soon',
  RetuneOscillation: 'Limit: an employee changed back and forth',
  ShadowReplays: 'Limit: too many missions replayed in one test',
  HopLimit: 'Limit: work passed on too many times',
  ConsultStack: 'Limit: too many questions open at once',
  ConsultTime: 'Limit: a question took too long',
  ThreadSize: 'Limit: too many messages in one thread',
  SendRate: 'Limit: too many messages in a minute',
  TreeDepth: 'Limit: too many levels of managers',
  Span: 'Limit: too many direct reports',
  Headcount: 'Limit: too many employees',
  HireRate: 'Limit: too many hires in one day',
  FanOutWidth: 'Limit: too much work assigned at once',
  RepeatEscalation: 'Limit: the same question asked again',
  ReviewRounds: 'Limit: too many rounds of review',
  NoProgress: 'Limit: reviews in a row with no progress',
  PingPong: 'Limit: two employees going back and forth with nothing new',
  WakeRate: 'Limit: an employee woke up too often',
  EscalationServiceTime: 'Limit: a manager held a question too long',
  ReEscalation: 'Limit: a question came back after its answer',
  InboundPeerRate: 'Limit: too many tasks from one outside agent',
  Budget: 'Limit: a budget is used up',
};

export function guardLimitText(guard: string): string {
  return GUARD_LIMIT_TEXT[guard as GuardName] ?? 'A limit was reached';
}

/** The guards that freeze work, as one sentence with the figures. Catalog keys. */
const FREEZE_SENTENCES: Partial<Record<GuardName, string>> = {
  LineageWork: 'This work used {{used}} answers and missions, and its limit is {{limit}}.',
  LineageAge: 'This work has been open for {{used}} days, and its limit is {{limit}}.',
  RunsPerDay: 'The organization used {{used}} answers and missions today, and its limit is {{limit}}.',
  Budget: 'A budget is used up, so its work stopped.',
};

/** What stopped the work, in one sentence. A freeze without figures shows the reason that came with it. */
export function freezeSentence(t: Translate, item: InboxItem): string {
  const { guard, used, limit } = item.messageParams ?? {};
  if (!guard || !item.messageKey) return inboxItemDetail(t, item);
  const sentence = FREEZE_SENTENCES[guard as GuardName];
  return sentence ? t(sentence, { used, limit }) : `${t(guardLimitText(guard))} (${used ?? '-'} / ${limit ?? '-'}).`;
}

/** What each answer to a freeze does. Catalog keys. */
export const FREEZE_ACTION_TEXT = {
  release: 'It may use as much again before it stops the next time.',
  raise_limit: 'The higher limit counts for this work only.',
  close_lineage: 'What still waits is cancelled and nothing new starts from it. What runs now finishes.',
} as const;

export interface DisputeChoice {
  /** The answer's name on the server. */
  option: 'uphold' | 'overrule' | 'amend_plan' | 'amend_specification';
  label: string;
  explanation: string;
}

/** The decisions a person can give on a dispute, with what each means. Catalog keys. */
export const DISPUTE_CHOICES: readonly DisputeChoice[] = [
  { option: 'uphold', label: 'The finding stands', explanation: 'The employee that rejected it must fix it.' },
  { option: 'overrule', label: 'The finding does not stand', explanation: 'The work goes on as it is.' },
  { option: 'amend_plan', label: 'The plan is wrong', explanation: 'The planner changes the plan first.' },
  { option: 'amend_specification', label: 'The specification is wrong', explanation: 'The specification changes first.' },
];

export const DISPUTE_DECISION_TEXT: Record<DisputeDecision, string> = {
  Uphold: 'The finding stands',
  Overrule: 'The finding does not stand',
  AmendPlan: 'The plan is wrong',
  AmendSpecification: 'The specification is wrong',
  Escalate: 'Passed up',
};

export const FINDING_STATE_TEXT: Record<FindingState, string> = {
  Open: 'Not answered yet',
  Answered: 'Answered, waits for a check',
  Reopened: 'Open again',
  Disputed: 'Argued, waits for a decision',
  Closed: 'Settled',
};

export const FINDING_DISPOSITION_TEXT: Record<FindingDisposition, string> = {
  Fixed: 'Fixed',
  Rejected: 'Rejected',
  Deferred: 'Put off until later',
  Duplicate: 'Same as another finding',
};

/** What was done about a finding, in a few words: its answer, and where that stands. */
export function findingOutcome(t: Translate, finding: Pick<Finding, 'state' | 'disposition' | 'disputeUpheld'>): string {
  const answer = finding.disposition ? t(FINDING_DISPOSITION_TEXT[finding.disposition] ?? finding.disposition) : null;
  const decided = finding.disputeUpheld === true ? t(DISPUTE_DECISION_TEXT.Uphold) : finding.disputeUpheld === false ? t(DISPUTE_DECISION_TEXT.Overrule) : null;
  if (finding.state === 'Closed') return decided ?? answer ?? t(FINDING_STATE_TEXT.Closed);
  return [answer, decided, t(FINDING_STATE_TEXT[finding.state] ?? finding.state)].filter(Boolean).join('. ');
}

/** True for a finding that still needs somebody. */
export function isUnsettled(finding: Pick<Finding, 'state'>): boolean {
  return finding.state !== 'Closed';
}

/** Where a finding points: "src/a.cs:12", or null when it names no file. */
export function findingPlace(finding: Pick<Finding, 'file' | 'line'>): string | null {
  return finding.file ? `${finding.file}${finding.line ? `:${finding.line}` : ''}` : null;
}

/** The side of a dispute by the id of its employee. */
export function disputeSides(dispute: Dispute): string[] {
  return [dispute.author.employeeId, dispute.addressee.employeeId].filter((id): id is string => !!id);
}

/** When an employee reads each way of writing to it. Catalog keys. */
export const TALK_TEXT = 'Talk: it answers now, while you wait.';
export const LEAVE_MESSAGE_TEXT = 'Leave A Message: it reads the message at its next run.';
