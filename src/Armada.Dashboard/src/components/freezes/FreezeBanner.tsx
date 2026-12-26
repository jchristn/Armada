import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { enumerateFreezes } from 'armada-ai-client';
import type { Freeze } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { canRelease, FREEZE_EVENT_PREFIX, FREEZE_SCOPE_TEXT, FREEZES_PATH, freezeSubjectHref, widestFreeze } from '../../lib/freezes';
import { INBOX_POLL_INTERVAL_MS } from '../../lib/inboxSummary';
import { useEmployeeName } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import ReleaseFreezeDialog from './ReleaseFreezeDialog';

/** On every page while anything is frozen: what waits, why, and the way to release it. */
export default function FreezeBanner() {
  const { t } = useLocale();
  const viewer = useAuth();
  const [freezes, setFreezes] = useState<Freeze[]>([]);
  const [total, setTotal] = useState(0);
  const [releasing, setReleasing] = useState<Freeze | null>(null);

  // A failed read keeps what was known: the banner must not disappear while work is still held.
  const load = useCallback(async () => {
    try {
      const page = await enumerateFreezes({ status: 'Active', maxResults: 25 });
      setFreezes(page.objects);
      setTotal(page.totalRecords);
    } catch { /* the next event or poll reads it again */ }
  }, []);
  useEffect(() => {
    void load();
    const timer = window.setInterval(() => { void load(); }, INBOX_POLL_INTERVAL_MS);
    return () => window.clearInterval(timer);
  }, [load]);
  useLiveRefresh([FREEZE_EVENT_PREFIX], () => { void load(); });

  const only = widestFreeze(freezes);
  const employee = useEmployeeName(only?.scope === 'Employee' || only?.scope === 'Subtree' ? only.scopeId : null);
  if (freezes.length === 0) return null;
  const href = only ? freezeSubjectHref(only) : null;

  return (
    <div className="freeze-banner" role="status">
      <span className="freeze-banner-text">
        <strong>{t('Work is frozen.')}</strong>{' '}
        {only
          ? <>{t(FREEZE_SCOPE_TEXT[only.scope])}{href && <> (<Link to={href} title={t('See what is held back.')}>{employee ?? only.subjectTitle ?? t('Open|verb')}</Link>)</>}: <bdi>{only.reason}</bdi>{total > 1 && ` ${t('{{count}} freezes hold work back.', { count: total })}`}</>
          : t('{{count}} freezes hold work back.', { count: total })}
      </span>
      <Link className="btn btn-sm" to={FREEZES_PATH} title={t('See what waits, who froze it and why.')}>{t('See freezes')}</Link>
      {only && canRelease(only, viewer) && <button type="button" className="btn btn-sm btn-primary" onClick={() => setReleasing(only)}>{t('Release Freeze')}</button>}
      {releasing && <ReleaseFreezeDialog freeze={releasing} onClose={() => setReleasing(null)} onReleased={() => { setReleasing(null); void load(); }} />}
    </div>
  );
}
