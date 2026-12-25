/**
 * Approve / deny / act on the things that wait on the user, as plain async functions with no React or navigation
 * dependency. Screens (Needs You, the proposal cards of a conversation, CLI permission cards) and push notification
 * actions (W5.3) call the same functions, so a decision behaves the same wherever it is made.
 *
 * Public API (keep it small; W5.3 depends on it):
 *
 *   approvalTargetFromInboxItem(item)   InboxItem (GET /api/v1/inbox) -> ApprovalTarget | null
 *   approvalTargetFromPush(data)        push payload { kind, entityId, conversationId?, url? } -> ApprovalTarget | null
 *   decideApproval(target, decision, options?)   'approve' | 'deny' -> Promise<ApprovalResult>; throws ApiError
 *   interventionFor(item) / runIntervention(intervention)   the one-tap fix for failed landings, failed
 *                                       missions, and stalled captains
 *
 * Every function calls the shared dashboard API client (armada-ai-client), which must already be configured
 * with the active server and token (AuthContext does this on sign-in). Failures throw the client's ApiError
 * (`status` is the HTTP status, `message` the server's text); callers show the message and never branch on it.
 */
import {
  answerInboxItem,
  approveDeployment,
  approveMissionReview,
  approveRelease,
  decideCliPermissionRequest,
  denyDeployment,
  denyMissionReview,
  denyRelease,
  restartMission,
  retryMissionLanding,
  stopCaptain,
} from 'armada-ai-client';
import type { Proposal, CliPermissionRequest, CliPermissionRuleScope, InboxItem } from 'armada-ai-client/types/models';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { answerLegacyProposal } from '../contract/legacy/requests';
import { isLegacyServer } from '../contract/legacy/server';

/** Something that waits on an approve / deny decision. */
export type ApprovalTarget =
  /** Something an employee proposed (InboxItemKinds.Proposal): approve runs it, deny refuses it. A run's has no conversation. */
  /** argumentsBasis: of the proposal as the card showed it, so an approval runs only that (ProposalChanged otherwise). */
  | { kind: 'proposal'; conversationId: string | null; proposalId: string; argumentsBasis?: string | null }
  /** A CLI captain's permission prompt (InboxItemKinds.CliPermission): approve is "Allow once". */
  | { kind: 'cli_permission'; requestId: string }
  /** A mission awaiting review (InboxItemKinds.Review). */
  | { kind: 'review'; missionId: string; seenReviewUtc?: string | null }
  /** A deployment awaiting approval (InboxItemKinds.DeploymentApproval). */
  | { kind: 'deployment_approval'; deploymentId: string }
  /** A release that waits for its version, or a withdrawal (InboxItemKinds.ReleaseApproval). */
  | { kind: 'release_approval'; approvalId: string };

export type ApprovalDecision = 'approve' | 'deny';

export interface ApprovalOptions {
  /**
   * Free text sent with the decision: the review comment (mission reviews), the deployment comment, the message
   * the captain sees on a denied CLI permission request, or the reason the employee reads on a denied proposal.
   */
  comment?: string;
  /** Mission reviews only. approve: 'conditional' (needs a comment). deny: 'RetryStage' (more work) or 'FailPipeline' (default). */
  reviewVariant?: 'conditional' | 'RetryStage' | 'FailPipeline';
  /** CLI permission requests only: allow and create an allow rule (pattern and scope) instead of allowing once. */
  remember?: { pattern: string; scope: CliPermissionRuleScope };
  /** CLI permission requests only: allow this call and switch its Ask conversation to Bypass (Allow for this conversation). */
  forConversation?: boolean;
  /** Proposals only: also let the employee do the same without asking from now on. The person has seen what that permits. */
  allow?: { expiresUtc: string | null };
}

/** What a decision changed: the target and the status the server reported back (when it returned one). */
export interface ApprovalResult {
  target: ApprovalTarget;
  decision: ApprovalDecision;
  status: string | null;
  /** proposal: the proposal as the server returned it. */
  proposal?: Proposal | null;
  /** cli_permission: the request as the server returned it. */
  cliPermission?: CliPermissionRequest | null;
}

/** The conversation a link opens: /conversations/{id}, or /ask/{id} in a link written before 2.0.0. */
export function conversationIdOf(path: string | null | undefined): string | null {
  return lastPathSegment(path, '/conversations/') ?? lastPathSegment(path, '/ask/');
}

function lastPathSegment(path: string | null | undefined, prefix: string): string | null {
  if (!path) return null;
  const clean = path.split(/[?#]/)[0];
  if (!clean.startsWith(prefix)) return null;
  const rest = clean.slice(prefix.length).split('/')[0];
  if (!rest) return null;
  try { return decodeURIComponent(rest); } catch { return rest; }
}

/** The approval target of an inbox item, or null for kinds that are not decisions (failures, stalls). */
export function approvalTargetFromInboxItem(item: Pick<InboxItem, 'kind' | 'entityId' | 'href' | 'cliPermission'> & Partial<Pick<InboxItem, 'waitingSinceUtc'>>): ApprovalTarget | null {
  const id = item.entityId ?? null;
  switch (item.kind) {
    case INBOX_KINDS.askProposal:
      return id ? { kind: 'proposal', conversationId: conversationIdOf(item.href), proposalId: id } : null;
    case INBOX_KINDS.cliPermission: {
      const requestId = item.cliPermission?.id ?? id;
      return requestId ? { kind: 'cli_permission', requestId } : null;
    }
    case INBOX_KINDS.review:
      return id ? { kind: 'review', missionId: id, seenReviewUtc: item.waitingSinceUtc } : null;
    case INBOX_KINDS.deploymentApproval:
      return id ? { kind: 'deployment_approval', deploymentId: id } : null;
    case INBOX_KINDS.releaseApproval:
      return id ? { kind: 'release_approval', approvalId: id } : null;
    default:
      return null;
  }
}

/** Data of an Armada push notification (Armada.Core PushMessageData, camelCase). */
export interface PushApprovalData {
  kind?: string | null;
  entityId?: string | null;
  conversationId?: string | null;
  url?: string | null;
}

/** The approval target a push notification announces, or null when it is not an approvable kind. */
export function approvalTargetFromPush(data: PushApprovalData | null | undefined): ApprovalTarget | null {
  if (!data?.kind || !data.entityId) return null;
  return approvalTargetFromInboxItem({ kind: data.kind, entityId: data.entityId, href: data.conversationId ? `/conversations/${data.conversationId}` : (data.url ?? ''), cliPermission: null });
}

/** Stable key of a target (deduplicates in-flight decisions across screens). */
export function approvalTargetKey(target: ApprovalTarget): string {
  switch (target.kind) {
    case 'proposal': return `proposal:${target.proposalId}`;
    case 'cli_permission': return `cli_permission:${target.requestId}`;
    case 'review': return `review:${target.missionId}`;
    case 'deployment_approval': return `deployment_approval:${target.deploymentId}`;
    case 'release_approval': return `release_approval:${target.approvalId}`;
  }
}

function statusOf(value: unknown): string | null {
  if (value && typeof value === 'object' && 'status' in value) {
    const status = (value as { status?: unknown }).status;
    return typeof status === 'string' ? status : null;
  }
  return null;
}

/**
 * Approve or deny a target through the same endpoints the dashboard uses:
 *   proposal             POST /inbox/{id}/answer (a 1.x Admiral: its approve | reject routes; the bridge sends deny as reject)
 *   cli_permission       POST /cli-permissions/requests/{id}/decide  (AllowOnce | AllowAndRemember | AllowForConversation | Deny)
 *   review               POST /missions/{id}/review/approve | deny
 *   deployment_approval  POST /deployments/{id}/approve | deny
 *   release_approval     POST /release-approvals/{id}/approve | deny  (the proposed version)
 */
export async function decideApproval(target: ApprovalTarget, decision: ApprovalDecision, options: ApprovalOptions = {}): Promise<ApprovalResult> {
  const approve = decision === 'approve';
  const comment = options.comment?.trim() || undefined;
  let result: unknown;
  switch (target.kind) {
    case 'proposal':
      if (isLegacyServer() && target.conversationId) {
        result = await answerLegacyProposal(target.conversationId, target.proposalId, approve);
      } else {
        result = (await answerInboxItem(target.proposalId, {
          option: !approve ? 'deny' : options.allow ? 'approve_and_allow' : 'approve',
          reason: comment,
          ...(approve && options.allow ? { confirm: true, expiresUtc: options.allow.expiresUtc } : {}),
          ...(approve && target.argumentsBasis ? { argumentsBasis: target.argumentsBasis } : {}),
        })).proposal;
      }
      break;
    case 'cli_permission':
      if (approve && options.forConversation) {
        result = await decideCliPermissionRequest(target.requestId, { decision: 'AllowForConversation' });
      } else if (approve && options.remember) {
        result = await decideCliPermissionRequest(target.requestId, {
          decision: 'AllowAndRemember',
          rulePattern: options.remember.pattern.trim(),
          ruleScope: options.remember.scope,
        });
      } else if (approve) {
        result = await decideCliPermissionRequest(target.requestId, { decision: 'AllowOnce' });
      } else {
        result = await decideCliPermissionRequest(target.requestId, comment ? { decision: 'Deny', message: comment } : { decision: 'Deny' });
      }
      break;
    case 'review':
      if (approve) {
        result = options.reviewVariant === 'conditional'
          ? await approveMissionReview(target.missionId, { comment, conditional: true, seenReviewUtc: target.seenReviewUtc })
          : await approveMissionReview(target.missionId, { comment, seenReviewUtc: target.seenReviewUtc });
      } else {
        const action = options.reviewVariant === 'RetryStage' ? 'RetryStage' : 'FailPipeline';
        result = await denyMissionReview(target.missionId, { comment, action, seenReviewUtc: target.seenReviewUtc });
      }
      break;
    case 'deployment_approval':
      result = approve ? await approveDeployment(target.deploymentId, comment) : await denyDeployment(target.deploymentId, comment);
      break;
    case 'release_approval':
      result = approve ? await approveRelease(target.approvalId, { comment }) : await denyRelease(target.approvalId, { comment });
      break;
  }
  const outcome: ApprovalResult = { target, decision, status: statusOf(result) };
  if (target.kind === 'proposal') outcome.proposal = (result as Proposal | null) ?? null;
  if (target.kind === 'cli_permission') outcome.cliPermission = (result as CliPermissionRequest | null) ?? null;
  return outcome;
}

/** A one-tap fix offered for an intervention item. */
export type Intervention =
  /** landing_failed: retry landing the mission's branch. */
  | { kind: 'retry_landing'; missionId: string }
  /** failed: restart the mission. */
  | { kind: 'restart_mission'; missionId: string }
  /** stalled_captain: stop the captain (the status help's next step; it can then be restarted from its page). */
  | { kind: 'stop_captain'; captainId: string };

/** The fix Needs You offers for an intervention item, or null when it only links to the page. */
export function interventionFor(item: Pick<InboxItem, 'kind' | 'entityId'>): Intervention | null {
  const id = item.entityId;
  if (!id) return null;
  switch (item.kind) {
    case INBOX_KINDS.landingFailed: return { kind: 'retry_landing', missionId: id };
    case INBOX_KINDS.failed: return { kind: 'restart_mission', missionId: id };
    case INBOX_KINDS.stalledCaptain: return { kind: 'stop_captain', captainId: id };
    default: return null;
  }
}

/** Run an intervention through the dashboard's endpoints (retry-landing, mission restart, captain stop). */
export async function runIntervention(intervention: Intervention): Promise<void> {
  switch (intervention.kind) {
    case 'retry_landing': await retryMissionLanding(intervention.missionId); return;
    case 'restart_mission': await restartMission(intervention.missionId); return;
    case 'stop_captain': await stopCaptain(intervention.captainId); return;
  }
}
