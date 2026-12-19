import { useEffect, useRef } from 'react';
import { Link } from 'react-router-dom';
import type { InboxItem } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { inboxItemTitle } from '../../lib/deploymentApprovalLabel';

/** An item whose answer had no effect, and why. */
export interface Refusal {
  item: InboxItem;
  reason: string;
  /** What was asked for, when the item's own title still says that it waits. */
  title?: string | null;
}

/** Which answers had no effect. It stays until the person closes it, because the cards are already gone. */
export default function RefusedAnswers({ refused, onDismiss }: { refused: Refusal[]; onDismiss: () => void }) {
  const { t } = useLocale();
  const box = useRef<HTMLDivElement>(null);
  // The answer was given further down the page.
  useEffect(() => { if (refused.length > 0) box.current?.focus(); }, [refused]);
  if (refused.length === 0) return null;
  return (
    <div ref={box} tabIndex={-1} className="alert alert-error" style={{ margin: '0.75rem 0' }} role="alert">
      <strong>{t('{count, plural, one {# answer had no effect} other {# answers had no effect}}.', { count: refused.length })}</strong>
      <ul className="inbox-aside-list">
        {refused.map(({ item, reason, title }) => <li key={item.id}><span><Link to={item.href}>{title || inboxItemTitle(t, item)}</Link>: {reason}</span></li>)}
      </ul>
      <button type="button" className="btn btn-sm" onClick={onDismiss}>{t('Dismiss')}</button>
    </div>
  );
}
