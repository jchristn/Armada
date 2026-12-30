import type { InboxItem } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';

// The Needs You inbox kinds (Armada.Core.Models.InboxItemKinds) and how the inbox groups and labels them. Shared
// by the dashboard's Needs You page and the mobile Approvals center.

/** Wire values of InboxItem.kind. */
export const INBOX_KINDS = {
  review: 'review',
  landingFailed: 'landing_failed',
  failed: 'failed',
  stalledCaptain: 'stalled_captain',
  mergeFailed: 'merge_failed',
  deploymentApproval: 'deployment_approval',
  deploymentFailed: 'deployment_failed',
  askProposal: 'proposal',
  cliPermission: 'cli_permission',
  /** A model scorecard threshold was crossed; advisory, with suggested actions (not an approval). */
  modelAlert: 'model_alert',
  backgroundJobFailed: 'background_job_failed',
  /** A Pending mission has waited for captain selection for a reason an operator must fix. */
  selectionBlocked: 'selection_blocked',
  /** Another person's message to an executive waits because no captain may answer it; for administrators. */
  turnWaiting: 'turn_waiting',
  /** A wake of a standing order raised something; the order is held until a person resumes or pauses it. */
  wakeAttention: 'wake_attention',
  /** A question an employee could not settle has reached a person. */
  escalation: 'escalation',
  /** Questions an executive asked in a conversation, answered on their card there. */
  question: 'question',
  /** Two employees disagree about a finding, and a person decides once for both. */
  dispute: 'dispute',
  /** A guard stopped work until a person settles it. */
  guardFreeze: 'guard_freeze',
  /** Work ran for its longest time and goes on when a person says so. */
  lineageRenewal: 'lineage_renewal',
  /** A budget that only warns is used up; a notice, not an approval. */
  budgetWarning: 'budget_warning',
  /** A person picks the version of a release, or decides about taking one back. */
  releaseApproval: 'release_approval',
  /** A registry key expires soon, has expired or was refused; `registryKey` says which releases it stops. */
  keyExpiry: 'key_expiry',
  /** A release left updates of dependent repositories for a person. */
  propagationLeft: 'propagation_left',
  /** Something about an organization its owners should know; it goes when its condition ends. */
  orgAlert: 'org_alert',
} as const;

/** Inbox kind of a pending CLI tool permission request (InboxItemKinds.CliPermission). */
export const CLI_PERMISSION_KIND = INBOX_KINDS.cliPermission;

/** Inbox kinds that wait on a decision from the user (approve or deny), as opposed to failures to fix. */
export const APPROVAL_KINDS: ReadonlySet<string> = new Set([
  INBOX_KINDS.review, INBOX_KINDS.deploymentApproval, INBOX_KINDS.askProposal, CLI_PERMISSION_KIND,
  INBOX_KINDS.escalation, INBOX_KINDS.question, INBOX_KINDS.dispute, INBOX_KINDS.guardFreeze, INBOX_KINDS.lineageRenewal,
  INBOX_KINDS.releaseApproval,
]);

/** Kinds that need no answer: something to know, which a person may dismiss. */
export const NOTICE_KINDS: ReadonlySet<string> = new Set([INBOX_KINDS.budgetWarning, INBOX_KINDS.orgAlert]);

/** Failures a person may hide from their own list when they are named: the item stays as it is, and comes back if it fails again. */
export const DISMISSIBLE_FAILURE_KINDS: ReadonlySet<string> = new Set([
  INBOX_KINDS.backgroundJobFailed, INBOX_KINDS.mergeFailed, INBOX_KINDS.landingFailed, INBOX_KINDS.failed, INBOX_KINDS.deploymentFailed,
]);

/** Kinds a person may take off their own list: the notices, and the failures, which are still problems. */
export const DISMISSIBLE_KINDS: ReadonlySet<string> = new Set([...NOTICE_KINDS, ...DISMISSIBLE_FAILURE_KINDS]);

/**
 * Whether the server dismisses this item. A merge_failed item is also a merge that waits for an unreachable remote (a
 * warning) or a release tag held back (a release): live conditions, which stay until they end. Only a failed merge entry
 * (critical) goes.
 */
export function isDismissible(item: InboxItem): boolean {
  if (!item.id || !DISMISSIBLE_KINDS.has(item.kind)) return false;
  if (item.kind === INBOX_KINDS.mergeFailed) return item.entityType === 'merge_entry' && item.severity === 'Critical';
  return true;
}

/** Whether the item is a failure that is dismissed only when named, as opposed to a notice. */
export function isDismissibleFailure(item: InboxItem): boolean {
  return isDismissible(item) && DISMISSIBLE_FAILURE_KINDS.has(item.kind);
}

export function isApprovalKind(kind: string | null | undefined): boolean {
  return !!kind && APPROVAL_KINDS.has(kind);
}

/** What blocks work first, then what waits longest. The server lists by kind, newest first. */
export function sortInbox(items: InboxItem[]): InboxItem[] {
  const since = (item: InboxItem) => (item.waitingSinceUtc ? Date.parse(item.waitingSinceUtc) : Number.MAX_SAFE_INTEGER);
  return [...items].sort((a, b) => Number(b.severity === 'Critical') - Number(a.severity === 'Critical') || since(a) - since(b));
}

/** Inbox items split into decisions (approvals) and failures to fix (interventions), each in the order of sortInbox. */
export function splitInbox(unsorted: InboxItem[]): { approvals: InboxItem[]; interventions: InboxItem[] } {
  const items = sortInbox(unsorted);
  return {
    approvals: items.filter((i) => isApprovalKind(i.kind)),
    interventions: items.filter((i) => !isApprovalKind(i.kind)),
  };
}

export function isNotice(item: Pick<InboxItem, 'kind' | 'tier'>): boolean {
  return item.tier === 'Notice' || NOTICE_KINDS.has(item.kind);
}

/** The tier of an item: the server's, or for an item without one, the tier its kind stands for. */
export function inboxTier(item: Pick<InboxItem, 'kind' | 'tier'>): 'Decision' | 'Problem' | 'Notice' {
  if (item.tier === 'Decision' || item.tier === 'Problem' || item.tier === 'Notice') return item.tier;
  return isApprovalKind(item.kind) ? 'Decision' : isNotice(item) ? 'Notice' : 'Problem';
}

/**
 * The same in three tiers: what waits for a decision, what went wrong, and what is only good to know. The server's tier
 * decides, so the headings count what Needs You and the briefs count (a registry key that stops a release is a decision).
 */
export function splitInboxTiers(items: InboxItem[]): { decisions: InboxItem[]; problems: InboxItem[]; notices: InboxItem[] } {
  const sorted = sortInbox(items);
  return {
    decisions: sorted.filter((i) => inboxTier(i) === 'Decision'),
    problems: sorted.filter((i) => inboxTier(i) === 'Problem'),
    notices: sorted.filter((i) => inboxTier(i) === 'Notice'),
  };
}

/** Items of one kind from one piece of work, kept together, in the order their first one came. */
export function groupInbox(items: InboxItem[]): InboxItem[][] {
  const groups = new Map<string, InboxItem[]>();
  items.forEach((item, index) => {
    const key = item.groupKey ?? `:${index}`;
    const group = groups.get(key);
    if (group) group.push(item); else groups.set(key, [item]);
  });
  return [...groups.values()];
}

/** Label of the button that opens an approval item's page. */
export function inboxActionLabel(t: Translate, item: Pick<InboxItem, 'kind'>): string {
  if (item.kind === INBOX_KINDS.askProposal) return t('Open conversation');
  if (item.kind === INBOX_KINDS.deploymentApproval) return t('Open deployment');
  if (item.kind === INBOX_KINDS.review) return t('Review mission');
  if (item.kind === CLI_PERMISSION_KIND) return t('Open request');
  if (item.kind === INBOX_KINDS.escalation || item.kind === INBOX_KINDS.question) return t('Open the question');
  if (item.kind === INBOX_KINDS.dispute) return t('Decide');
  if (item.kind === INBOX_KINDS.guardFreeze || item.kind === INBOX_KINDS.lineageRenewal) return t('Decide');
  if (item.kind === INBOX_KINDS.selectionBlocked) return t('Open Mission');
  if (item.kind === INBOX_KINDS.turnWaiting) return t('Open Captains');
  if (item.kind === INBOX_KINDS.releaseApproval || item.kind === INBOX_KINDS.propagationLeft) return t('Open the release');
  if (item.kind === INBOX_KINDS.keyExpiry) return t('Open the key');
  return t('Open|verb');
}

/** Stable list key of an inbox item. */
export function inboxItemKey(item: Pick<InboxItem, 'kind' | 'entityId'>, index: number): string {
  return `${item.kind}:${item.entityId ?? index}`;
}
