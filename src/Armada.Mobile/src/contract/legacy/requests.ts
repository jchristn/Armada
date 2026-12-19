import { approveProposal, enumerateProposals, getInbox, rejectProposal } from 'armada-ai-client';
import type { Proposal } from 'armada-ai-client/types/models';
import { readAllPages } from '@dashboard/lib/askPaging';

/**
 * What waits for an answer on a 1.x Admiral. It has no route for one inbox item and no answer route: a proposal is read
 * and answered in its conversation, and whether something else still waits is read from the list.
 */

/** The proposal while it waits for an answer, or null. */
export async function legacyPendingProposal(conversationId: string, proposalId: string): Promise<Proposal | null> {
  const pending = await readAllPages((page) => enumerateProposals(conversationId, { ...page, status: 'Pending' }));
  return pending.find((proposal) => proposal.id === proposalId) ?? null;
}

/** Approve or deny a proposal. A 1.x Admiral takes no reason. */
export function answerLegacyProposal(conversationId: string, proposalId: string, approve: boolean): Promise<Proposal> {
  return approve ? approveProposal(conversationId, proposalId) : rejectProposal(conversationId, proposalId);
}

/** Whether an item is still listed. Throws while the Admiral cannot be reached, so nobody is told that an answer arrived. */
export async function legacyItemWaits(kind: string, itemId: string): Promise<boolean> {
  return (await getInbox()).some((item) => item.kind === kind && item.entityId === itemId);
}
