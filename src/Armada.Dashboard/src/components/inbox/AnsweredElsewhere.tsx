import { Link } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { answeredElsewhereText } from '../../lib/answeredElsewhere';
import { inboxItemTitle } from '../../lib/deploymentApprovalLabel';
import { inboxRecordHref } from '../../lib/feedback';
import type { ElsewhereItem } from './useAnsweredElsewhere';

/** The cards that somebody else, or the same person on another device, answered first: who, what and when. */
export default function AnsweredElsewhere({ items, onDismiss }: { items: ElsewhereItem[]; onDismiss: (id: string) => void }) {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const { user } = useAuth();
  return (
    <section aria-label={t('Answered elsewhere')} aria-live="polite" style={{ marginBottom: items.length > 0 ? '1rem' : 0 }}>
      {items.length > 0 && <h2 style={{ fontSize: '1rem', margin: '0 0 0.5rem' }}>{items.every(({ answer }) => answer.code === 'Stale') ? t('Out of date') : t('Answered elsewhere')} ({items.length})</h2>}
      <div style={{ display: 'flex', flexDirection: 'column', gap: '0.5rem' }}>
        {items.map(({ id, item, answer }) => {
          const record = inboxRecordHref({ entityId: item.entityId ?? id });
          return (
            <div key={id} className="card inbox-elsewhere" data-testid={`elsewhere-${id}`}>
              <div className="inbox-elsewhere-text">
                <strong>{inboxItemTitle(t, item)}</strong>
                <p>{answeredElsewhereText(t, answer, user?.user?.id)} <span className="text-dim" title={formatDateTime(answer.answeredUtc)}>{formatRelativeTime(answer.answeredUtc)}</span></p>
              </div>
              <div className="inbox-elsewhere-actions">
                {record && <Link className="btn btn-sm" to={record}>{t('Open it')}</Link>}
                <button type="button" className="btn btn-sm" onClick={() => onDismiss(id)}>{t('Dismiss')}</button>
              </div>
            </div>
          );
        })}
      </div>
    </section>
  );
}
