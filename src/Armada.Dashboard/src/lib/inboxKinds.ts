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
  /** A wake of a standing order raised something; the order is held until a person resumes or pauses it. */
  wakeAttention: 'wake_attention',
  /** A person picks the version of a release, or decides about taking one back. */
  releaseApproval: 'release_approval',
  /** A registry key expires soon, has expired or was refused; `registryKey` says which releases it stops. */
  keyExpiry: 'key_expiry',
  /** A release left updates of dependent repositories for a person. */
  propagationLeft: 'propagation_left',
} as const;

/** Inbox kind of a pending CLI tool permission request (InboxItemKinds.CliPermission). */
export const CLI_PERMISSION_KIND = INBOX_KINDS.cliPermission;

/** Inbox kinds that wait on a decision from the user (approve or reject), as opposed to failures to fix. */
export const APPROVAL_KINDS: ReadonlySet<string> = new Set([
  INBOX_KINDS.review, INBOX_KINDS.deploymentApproval, INBOX_KINDS.askProposal, CLI_PERMISSION_KIND,
  INBOX_KINDS.releaseApproval,
]);

export function isApprovalKind(kind: string | null | undefined): boolean {
  return !!kind && APPROVAL_KINDS.has(kind);
}

/** Inbox items split into decisions (approvals) and failures to fix (interventions), each in server order. */
export function splitInbox(items: InboxItem[]): { approvals: InboxItem[]; interventions: InboxItem[] } {
  return {
    approvals: items.filter((i) => isApprovalKind(i.kind)),
    interventions: items.filter((i) => !isApprovalKind(i.kind)),
  };
}

/** Label of the button that opens an approval item's page. */
export function inboxActionLabel(t: Translate, item: Pick<InboxItem, 'kind'>): string {
  if (item.kind === INBOX_KINDS.askProposal) return t('Open conversation');
  if (item.kind === INBOX_KINDS.deploymentApproval) return t('Open deployment');
  if (item.kind === INBOX_KINDS.review) return t('Review mission');
  if (item.kind === CLI_PERMISSION_KIND) return t('Open request');
  if (item.kind === INBOX_KINDS.selectionBlocked) return t('Open Mission');
  if (item.kind === INBOX_KINDS.releaseApproval || item.kind === INBOX_KINDS.propagationLeft) return t('Open the release');
  if (item.kind === INBOX_KINDS.keyExpiry) return t('Open the key');
  return t('Open');
}

/** Stable list key of an inbox item. */
export function inboxItemKey(item: Pick<InboxItem, 'kind' | 'entityId'>, index: number): string {
  return `${item.kind}:${item.entityId ?? index}`;
}
