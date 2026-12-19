import type { InboxItem } from 'armada-ai-client/types/models';
import { FEEDBACK_KINDS } from '@dashboard/lib/feedbackWords';
import { isApprovalKind } from '@dashboard/lib/inboxKinds';
import { ApprovalCard, InterventionCard } from './ApprovalCard';
import { DisputeCard } from './DisputeCard';
import { EscalationCard } from './EscalationCard';
import { FreezeCard } from './FreezeCard';

/** The card of one item of Needs You. Every kind with an answer takes it on its card. */
export function NeedsYouCard({ item, onChanged }: { item: InboxItem; onChanged: () => void }) {
  const id = item.id ?? item.entityId;
  if (item.kind === FEEDBACK_KINDS.escalation && item.escalation) return <EscalationCard item={item} escalation={item.escalation} onChanged={onChanged} />;
  if (item.kind === FEEDBACK_KINDS.dispute && item.dispute) return <DisputeCard item={item} dispute={item.dispute} onChanged={onChanged} />;
  if ((item.kind === FEEDBACK_KINDS.guardFreeze || item.kind === FEEDBACK_KINDS.lineageRenewal) && id) return <FreezeCard item={item} freezeId={id} onChanged={onChanged} />;
  return isApprovalKind(item.kind) ? <ApprovalCard item={item} onChanged={onChanged} /> : <InterventionCard item={item} onChanged={onChanged} />;
}
