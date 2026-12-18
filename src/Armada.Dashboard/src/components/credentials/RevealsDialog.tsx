import { useEffect, useState } from 'react';
import { apiErrorMessage, listReveals } from 'armada-ai-client';
import type { Reveal } from 'armada-ai-client/types/models';
import DialogShell from '../shared/DialogShell';
import { useLocale } from '../../context/LocaleContext';

const PAGE_SIZE = 25;

/** Who saw which token again, when and why, newest first. */
export default function RevealsDialog({ userName, tokenName, onClose }: { userName: (id: string) => string; tokenName: (id: string) => string; onClose: () => void }) {
  const { t, formatDateTime } = useLocale();
  const [page, setPage] = useState(1);
  const [pages, setPages] = useState(1);
  const [items, setItems] = useState<Reveal[] | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    let current = true;
    listReveals({ maxResults: PAGE_SIZE, skip: (page - 1) * PAGE_SIZE })
      .then((result) => {
        if (!current) return;
        setItems(result.objects);
        setPages(Math.max(1, Math.ceil(result.totalRecords / PAGE_SIZE)));
      })
      .catch((err) => { if (current) setError(apiErrorMessage(err, t('The list could not be loaded.'))); });
    return () => { current = false; };
  }, [page, t]);

  return (
    <DialogShell
      open
      size="lg"
      title={t('Reveals')}
      subtitle={t('Every time somebody looked at a stored token again or read a secret.')}
      onClose={onClose}
      footer={pages > 1 ? (
        <>
          <button type="button" className="btn btn-sm" disabled={page <= 1} onClick={() => setPage(page - 1)}>{t('Previous')}</button>
          <span>{page} / {pages}</span>
          <button type="button" className="btn btn-sm" disabled={page >= pages} onClick={() => setPage(page + 1)}>{t('Next')}</button>
        </>
      ) : undefined}
    >
      {error && <div className="alert alert-warning" role="alert">{error}</div>}
      {!items && !error && <p className="text-dim">{t('Loading...')}</p>}
      {items?.length === 0 && <p className="text-dim">{t('No token or secret was shown yet.')}</p>}
      {items && items.length > 0 && (
        <table className="token-list">
          <thead><tr><th>{t('Time')}</th><th>{t('Shown to')}</th><th>{t('Token or secret')}</th><th>{t('Owner')}</th><th>{t('Reason')}</th></tr></thead>
          <tbody>
            {items.map((item) => (
              <tr key={item.id}>
                <td>{formatDateTime(item.createdUtc)}</td>
                <td>{userName(item.revealedByUserId)}</td>
                <td>{tokenName(item.subjectId)}</td>
                <td>{item.ownerUserId ? userName(item.ownerUserId) : '-'}</td>
                <td>{item.reason}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </DialogShell>
  );
}
