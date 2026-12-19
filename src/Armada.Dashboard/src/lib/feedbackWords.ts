import type { Dispute, Finding, InboxItem } from 'armada-ai-client/types/models';
import { inboxItemDetail, type Translate } from './deploymentApprovalLabel';
import { disputeDecisionText, FINDING_DISPOSITION_TEXT, FINDING_STATE_TEXT } from './feedback';
import { guardTripText, inboxTrip } from './guards';
import { INBOX_KINDS } from './inboxKinds';

/*
 * What the phone and VS Code add to feedback.ts and guards.ts for answering in a small space: what each kind is called,
 * one sentence for a freeze, and one line for what became of a finding. English catalog keys. No React and no DOM.
 */

/** Needs You kinds of the feedback loop. Each takes its own kind of decision, never a plain yes or no. */
const FEEDBACK_KINDS = [INBOX_KINDS.escalation, INBOX_KINDS.dispute, INBOX_KINDS.guardFreeze, INBOX_KINDS.lineageRenewal] as const;
export type FeedbackKind = (typeof FEEDBACK_KINDS)[number];

export function isFeedbackKind(kind: string | null | undefined): kind is FeedbackKind {
  return (FEEDBACK_KINDS as readonly string[]).includes(kind ?? '');
}

export const FEEDBACK_KIND_TEXT: Record<FeedbackKind, string> = {
  escalation: 'Question that went up',
  dispute: 'Dispute',
  guard_freeze: 'Stopped by a limit',
  lineage_renewal: 'Should this work go on?',
};

/** What stopped the work, in one sentence. A freeze without figures shows the reason that came with it. */
export function freezeSentence(t: Translate, item: InboxItem, format?: (value: number) => string): string {
  const trip = item.messageKey ? inboxTrip(item) : null;
  return trip ? guardTripText(t, trip, format) : inboxItemDetail(t, item);
}

/** What each answer to a freeze does. */
export const FREEZE_ACTION_TEXT = {
  release: 'The work that waits starts again, and may use as much again before it is stopped.',
  raise_limit: 'The new limit counts for this piece of work only.',
  close_lineage: 'What waits is cancelled, and nothing new can start from it. What is finished stays.',
} as const;

/** The highest number a new limit must pass, or 0 when the item names none. */
export function limitToPass(item: Pick<InboxItem, 'messageParams'>): number {
  const trip = inboxTrip(item);
  return trip ? Math.max(trip.limit, trip.used) : 0;
}

/** What became of a finding in a few words: the answer it got, who won when it was argued, and what it waits for. */
export function findingOutcome(t: Translate, finding: Pick<Finding, 'state' | 'disposition' | 'disputeUpheld'>): string {
  const answer = finding.disposition ? t(FINDING_DISPOSITION_TEXT[finding.disposition] ?? finding.disposition) : null;
  const decided = finding.disputeUpheld == null ? null : t(disputeDecisionText(finding.disputeUpheld ? 'Uphold' : 'Overrule')!);
  if (finding.state === 'Closed') return decided ?? answer ?? t(FINDING_STATE_TEXT.Closed);
  return [answer, decided, t(FINDING_STATE_TEXT[finding.state] ?? finding.state)].filter(Boolean).join('. ');
}

/** The employees of both sides. */
export function disputeSides(dispute: Pick<Dispute, 'author' | 'addressee'>): string[] {
  return [dispute.author.employeeId, dispute.addressee.employeeId].filter((id): id is string => !!id);
}
