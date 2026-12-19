import { useState } from 'react';
import type { InboxItem, Proposal } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { inboxItemTitle } from '../../lib/deploymentApprovalLabel';
import { CLI_PERMISSION_KIND, INBOX_KINDS, inboxItemKey } from '../../lib/inboxKinds';
import CommandApproval from './CommandApproval';
import ProposalApproval from './ProposalApproval';
import ReleaseApprovalCard from './ReleaseApprovalCard';

const STEP = 10;

/** True when an inbox item is a request that an approval card answers in place. */
export function isCardItem(item: InboxItem): boolean {
  return (item.kind === INBOX_KINDS.askProposal && !!item.entityId) || (item.kind === CLI_PERMISSION_KIND && !!item.cliPermission) || (item.kind === INBOX_KINDS.releaseApproval && !!item.entityId);
}

/** The card that answers one request in place. */
export function RequestCard({ item, onChanged, onMoved }: { item: InboxItem; onChanged: (decided?: Proposal | null) => void; onMoved?: () => void }) {
  const { t } = useLocale();
  if (item.kind === CLI_PERMISSION_KIND && item.cliPermission) return <CommandApproval request={item.cliPermission} showThread onDecided={() => onChanged()} onSnoozed={() => onChanged()} />;
  if (item.kind === INBOX_KINDS.releaseApproval) return <ReleaseApprovalCard approvalId={item.entityId!} vesselName={item.entityName} showRelease onAnswered={() => onChanged()} onMoved={onMoved} onSnoozed={() => onChanged()} />;
  return <ProposalApproval proposalId={item.entityId!} title={inboxItemTitle(t, item)} showThread onDecided={onChanged} onSnoozed={() => onChanged()} />;
}

/** The open requests of employees, one card each. Each proposal card reads its own request, so a long list opens in steps. */
export default function PendingApprovals({ items, onChanged, onMoved }: { items: InboxItem[]; onChanged: (item: InboxItem) => void; onMoved?: () => void }) {
  const { t } = useLocale();
  const [limit, setLimit] = useState(STEP);
  return (
    <div className="cli-perm-list">
      {items.slice(0, limit).map((item, index) => <RequestCard key={inboxItemKey(item, index)} item={item} onChanged={() => onChanged(item)} onMoved={onMoved} />)}
      {items.length > limit && (
        <button type="button" className="btn btn-sm" onClick={() => setLimit(limit + STEP)}>{t('Show more ({{count}} left)', { count: items.length - limit })}</button>
      )}
    </div>
  );
}
