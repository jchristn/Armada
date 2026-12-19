import { useState } from 'react';
import type { InboxItem } from 'armada-ai-client/types/models';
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

/** The open requests of employees, one card each. Each proposal card reads its own request, so a long list opens in steps. */
export default function PendingApprovals({ items, onChanged, onMoved }: { items: InboxItem[]; onChanged: (item: InboxItem) => void; onMoved?: () => void }) {
  const { t } = useLocale();
  const [limit, setLimit] = useState(STEP);
  return (
    <div className="cli-perm-list">
      {items.slice(0, limit).map((item, index) => (item.kind === CLI_PERMISSION_KIND && item.cliPermission
        ? <CommandApproval key={inboxItemKey(item, index)} request={item.cliPermission} showThread onDecided={() => onChanged(item)} onSnoozed={() => onChanged(item)} />
        : item.kind === INBOX_KINDS.releaseApproval ? <ReleaseApprovalCard key={inboxItemKey(item, index)} approvalId={item.entityId!} vesselName={item.entityName} showRelease onAnswered={() => onChanged(item)} onMoved={onMoved} onSnoozed={() => onChanged(item)} />
          : <ProposalApproval key={inboxItemKey(item, index)} proposalId={item.entityId!} title={inboxItemTitle(t, item)} showThread onDecided={() => onChanged(item)} onSnoozed={() => onChanged(item)} />))}
      {items.length > limit && (
        <button type="button" className="btn btn-sm" onClick={() => setLimit(limit + STEP)}>{t('Show more ({{count}} left)', { count: items.length - limit })}</button>
      )}
    </div>
  );
}
