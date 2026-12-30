import { useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, snoozeInboxItem } from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { inboxItemTitle } from '../../lib/deploymentApprovalLabel';
import { inboxItemHref } from '../../lib/conversationQuestions';
import { inboxItemKey } from '../../lib/inboxKinds';

/** What the person put aside: it still waits, so it stays in reach until it comes back by itself. */
export default function InboxAside({ items, onChanged }: { items: InboxItem[]; onChanged: () => void }) {
  const { t } = useLocale();
  const [busy, setBusy] = useState<string | null>(null);
  const [error, setError] = useState('');
  if (items.length === 0) return null;

  async function bringBack(id: string) {
    setBusy(id);
    setError('');
    try {
      await snoozeInboxItem(id, 0);
      onChanged();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The answer was not saved. Try again.')));
    }
    setBusy(null);
  }

  return (
    <details className="inbox-group inbox-aside">
      <summary>{t('Put aside ({{count}})', { count: items.length })}</summary>
      <p className="text-dim">{t('It comes back by itself. Nothing runs before somebody answers.')}</p>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <ul className="inbox-aside-list">
        {items.map((item, index) => (
          <li key={inboxItemKey(item, index)}>
            <Link to={inboxItemHref(item)}>{inboxItemTitle(t, item)}</Link>
            {item.id && <button type="button" className="btn btn-sm" disabled={busy === item.id} aria-label={`${t('Bring back')}: ${inboxItemTitle(t, item)}`} onClick={() => void bringBack(item.id as string)}>{t('Bring back')}</button>}
          </li>
        ))}
      </ul>
    </details>
  );
}
