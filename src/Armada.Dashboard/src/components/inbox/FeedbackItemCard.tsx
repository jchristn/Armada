import type { InboxItem } from 'armada-ai-client/types/models';
import { INBOX_KINDS } from '../../lib/inboxKinds';
import DisputeCard from '../feedback/DisputeCard';
import EscalationCard from '../feedback/EscalationCard';
import GuardFreezeCard from '../guards/GuardFreezeCard';

/** True for a question, a dispute or a stop by a limit that its card answers in place. */
export function isFeedbackItem(item: InboxItem): boolean {
  return (item.kind === INBOX_KINDS.escalation && !!item.escalation)
    || (item.kind === INBOX_KINDS.dispute && !!item.dispute)
    || ((item.kind === INBOX_KINDS.guardFreeze || item.kind === INBOX_KINDS.lineageRenewal) && !!item.entityId);
}

/** The card of a question, a dispute or a stop by a limit. */
export default function FeedbackItemCard({ item, highlighted, onChanged, onGone }: { item: InboxItem; highlighted?: boolean; onChanged: () => void; /** Answered elsewhere first. */ onGone?: () => void }) {
  if (item.kind === INBOX_KINDS.escalation && item.escalation) return <EscalationCard escalation={item.escalation} highlighted={highlighted} onChanged={onChanged} onGone={onGone} />;
  if (item.kind === INBOX_KINDS.dispute && item.dispute) return <DisputeCard dispute={item.dispute} highlighted={highlighted} onChanged={onChanged} onGone={onGone} />;
  return <GuardFreezeCard item={item} highlighted={highlighted} onChanged={onChanged} />;
}
