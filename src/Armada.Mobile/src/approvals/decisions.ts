import { ApiError, getCliPermissionRequest, getDeployment, getInboxItem, getMission, getReleaseApproval, isApiStatus, listUsers, NetworkError, TimeoutError } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Proposal } from 'armada-ai-client/types/models';
import type { Translate } from '@dashboard/lib/deploymentApprovalLabel';
import { answeredDetail } from '@dashboard/lib/answeredElsewhere';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { legacyItemWaits } from '../contract/legacy/requests';
import { isLegacyServer } from '../contract/legacy/server';
import { isPendingRequest } from '@dashboard/lib/cliPermissions';

/**
 * What became of an answer the person gave, so that a weak connection never leaves them guessing:
 *   sending    on its way to the Admiral;
 *   sent       the Admiral confirmed it;
 *   checking   the connection broke before the confirmation; the app reads the item again until it knows;
 *   failed     it was refused or never arrived, and can be sent again;
 *   elsewhere  somebody else, or the same person on another device, answered first.
 */
export type DecisionPhase = 'sending' | 'sent' | 'checking' | 'failed' | 'elsewhere';

export interface Decision {
  /** Kind and id of the item, as decisionKey builds it. */
  key: string;
  itemId: string;
  kind: string;
  /** What was asked. */
  title: string;
  phase: DecisionPhase;
  message: string;
  /** Page of the item. */
  path: string | null;
  atMs: number;
}

export function decisionKey(kind: string, itemId: string): string {
  return `${kind}:${itemId}`;
}

/** True while the app does not know yet what became of the answer. */
export function isOpen(decision: Pick<Decision, 'phase'> | null | undefined): boolean {
  return decision?.phase === 'sending' || decision?.phase === 'checking';
}

/** Pure: whether a proposal still waits for an answer. */
export function isPendingProposal(proposal: Pick<Proposal, 'status'>): boolean {
  return String(proposal.status).toLowerCase() === 'pending';
}

/** Pure: whether an error leaves it open whether the Admiral got the request (no answer, or a relay's own answer). */
export function answerIsUnknown(err: unknown): boolean {
  return err instanceof NetworkError || err instanceof TimeoutError || (err instanceof ApiError && [502, 503, 504].includes(err.status) && !(err.data as { code?: unknown } | null)?.code);
}

/** What the Admiral says about an item now. */
export interface ItemState {
  waiting: boolean;
  /** The answer it got, such as Approved, as a catalog key. */
  status?: string | null;
  byUserId?: string | null;
  byName?: string | null;
  /** Person, Employee, or Server when no person is recorded (AnswererKindEnum). */
  byKind?: string | null;
  client?: string | null;
  atUtc?: string | null;
}

/** Read whether an item still waits, and who answered it when it does not. Throws while the Admiral cannot be reached. */
export async function readItemState(kind: string, itemId: string): Promise<ItemState> {
  try {
    switch (kind) {
      case INBOX_KINDS.askProposal: {
        if (isLegacyServer()) return { waiting: await legacyItemWaits(kind, itemId) };
        const proposal = (await getInboxItem(itemId)).proposal;
        if (!proposal) return { waiting: false };
        return {
          waiting: String(proposal.status) === 'Pending',
          status: String(proposal.status),
          byUserId: proposal.decidedByUserId,
          byName: proposal.approvers?.find((person) => person.id === proposal.decidedByUserId)?.name,
          client: proposal.decidedClient,
          atUtc: proposal.decidedUtc,
        };
      }
      case INBOX_KINDS.cliPermission: {
        const request = await getCliPermissionRequest(itemId);
        return { waiting: isPendingRequest(request), status: String(request.status), byUserId: request.decidedByUserId, atUtc: request.decidedUtc };
      }
      case INBOX_KINDS.review: {
        const mission = await getMission(itemId);
        return { waiting: mission.status === 'Review', status: mission.status, byUserId: mission.reviewedByUserId, atUtc: mission.reviewedUtc };
      }
      case INBOX_KINDS.deploymentApproval: {
        const deployment = await getDeployment(itemId);
        return { waiting: deployment.status === 'PendingApproval', status: deployment.status, byUserId: deployment.approvedByUserId, atUtc: deployment.approvedUtc };
      }
      case INBOX_KINDS.releaseApproval: {
        const approval = await getReleaseApproval(itemId);
        return { waiting: approval.state === 'Open', status: approval.state, byUserId: approval.answeredByUserId, atUtc: approval.answeredUtc };
      }
      default:
        return { waiting: isLegacyServer() ? await legacyItemWaits(kind, itemId) : (await getInboxItem(itemId)).kind === kind };
    }
  } catch (err) {
    const given = answeredDetail(err);
    if (given) return { waiting: false, status: given.answer, byUserId: given.answeredByUserId, byName: given.answeredByName, byKind: given.answeredByKind, atUtc: given.answeredUtc };
    if (isApiStatus(err, 404) || isApiStatus(err, 409)) return { waiting: false };
    throw err;
  }
}

/** Names of the people of the organization; empty for a person who may not list them. */
export async function readPeople(): Promise<Map<string, string>> {
  const page = await listAll(listUsers).catch(() => null);
  return new Map((page?.objects ?? []).map((user) => [user.id, [user.firstName, user.lastName].filter(Boolean).join(' ') || user.email]));
}

/** Clients as a person knows them (AttentionClientEnum). */
const CLIENT_WORDS: Record<string, string> = {
  Dashboard: 'the dashboard', Mobile: 'the mobile app', Tui: 'the terminal app', Cli: 'the command line', VsCode: 'VS Code', Harbor: 'Harbor', Api: 'the API', Mcp: 'an agent',
};

/** Who answered an item first, in one sentence. */
export function elsewhereText(t: Translate, state: ItemState, ownUserId: string | null, people: ReadonlyMap<string, string>): string {
  if (state.status === 'Expired') return t('Nobody answered in time, so it expired.');
  const answer = state.status ? t(state.status) : t('Answered');
  const client = state.client && CLIENT_WORDS[state.client] ? t(CLIENT_WORDS[state.client]) : null;
  if (state.byUserId && state.byUserId === ownUserId) {
    return client ? t('You answered this from {{client}}: {{answer}}', { client, answer }) : t('You answered this on another device: {{answer}}', { answer });
  }
  // No person is recorded: the server, or a credential that names no person, released it.
  if (state.byKind === 'Server') return t('Armada answered this, with no person recorded: {{answer}}', { answer });
  const name = state.byName ?? (state.byUserId ? people.get(state.byUserId) ?? t('Somebody else') : null);
  if (!name) return t('This no longer waits for an answer.');
  return client ? t('{{name}} answered this from {{client}}: {{answer}}', { name, client, answer }) : t('{{name}} answered this: {{answer}}', { name, answer });
}
