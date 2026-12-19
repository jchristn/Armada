import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateStandingOrders, enumerateWakes, getNextWake } from 'armada-ai-client';
import type { Employee, NextWake, StandingOrder, Wake } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { FREEZES_PATH } from '../../lib/freezes';
import { idleOrdersText, isListeningWake, nextWakeText, ONE_TIME_WAKES_PATH, oneTimeWakeNote, scheduleText, standingOrderHref, WAKE_SOURCE_TEXT, wakeHref } from '../../lib/standingOrders';
import OutcomeBadge from './OutcomeBadge';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { ErrorState } from '../shared/StateBlocks';
import ScheduleWakeDialog from './ScheduleWakeDialog';
import { useCancelWake } from './useCancelWake';
import { useOrderActions } from './useOrderActions';

/** No more than this many waiting wakes or drafts are listed; the rest is a link away. */
const MOST_ROWS = 5;

/** What wakes an employee: when and why next, the one-time wakes that wait, and the drafts that only need a start. */
export default function NextWakeCard({ employee }: { employee: Pick<Employee, 'id' | 'name'> }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { pushToast } = useNotifications();
  const [next, setNext] = useState<NextWake | null>(null);
  const [waiting, setWaiting] = useState<{ rows: Wake[]; total: number }>({ rows: [], total: 0 });
  const [heard, setHeard] = useState<Wake[]>([]);
  const [drafts, setDrafts] = useState<StandingOrder[]>([]);
  const [error, setError] = useState('');
  const [adding, setAdding] = useState(false);

  const load = useCallback(async () => {
    try {
      const [found, once] = await Promise.all([getNextWake(employee.id), enumerateWakes({ employeeId: employee.id, status: 'Waiting', source: 'Once', maxResults: MOST_ROWS })]);
      setNext(found);
      setWaiting({ rows: once.objects, total: once.totalRecords ?? once.objects.length });
      setDrafts(found.drafts > 0 ? (await enumerateStandingOrders({ employeeId: employee.id, status: 'Draft', maxResults: MOST_ROWS })).objects : []);
      setHeard(found.channels > 0 ? (await enumerateWakes({ employeeId: employee.id, source: 'Chat', maxResults: MOST_ROWS })).objects.filter(isListeningWake) : []);
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('When it wakes next could not be read.')));
    }
  }, [employee.id, t]);
  useEffect(() => { setNext(null); void load(); }, [load]);
  const reload = () => void load();
  useLiveRefresh(['wake.', 'freeze.'], reload);
  const orders = useOrderActions(reload);
  const { cancel, dialogs } = useCancelWake(reload);
  const idle = next && idleOrdersText(t, next);

  return (
    <section className="detail-section" aria-labelledby="next-wake-heading">
      <div className="authority-sections-head">
        <h3 id="next-wake-heading">{t('When it wakes')}</h3>
        <button type="button" className="btn btn-sm" onClick={() => setAdding(true)} title={t('Wake it one time, later, with a note that says what for.')}>{t('Wake it once')}</button>
      </div>
      {error && <ErrorState message={error} onRetry={reload} />}
      {!next ? !error && <p className="text-dim">{t('Loading...')}</p> : (
        <>
          <p title={next.dueUtc ? formatDateTime(next.dueUtc) : undefined}>{nextWakeText(t, next, formatRelativeTime)}
            {next.frozen && <> <Link to={FREEZES_PATH}>{t('See freezes')}</Link></>}
            {!next.frozen && next.standingOrderId && <> <Link to={standingOrderHref(next.standingOrderId)}>{t('Open the standing order')}</Link></>}
          </p>
          {idle && <p className="text-dim">{idle}</p>}
          {drafts.length > 0 && (
            <ul className="executive-rows">
              {drafts.map((order) => (
                <li key={order.id}>
                  <span><Link to={standingOrderHref(order.id)}>{order.definition.title}</Link> <span className="text-dim">{scheduleText(t, order.definition)}</span></span>
                  <button type="button" className="btn btn-sm" onClick={() => void orders.resume(order)} aria-label={`${t('Start')}: ${order.definition.title}`}>{t('Start')}</button>
                </li>
              ))}
            </ul>
          )}
          {waiting.rows.length > 0 && (
            <>
              <h4>{t('One-time wakes')}</h4>
              <ul className="executive-rows">
                {waiting.rows.map((wake) => (
                  <li key={wake.id}>
                    <span><Link to={wakeHref(wake.id)} title={formatDateTime(wake.dueUtc)}>{formatRelativeTime(wake.dueUtc)}</Link> <span className={wake.isPrivate ? 'text-dim' : undefined}>{oneTimeWakeNote(t, wake)}</span></span>
                    <button type="button" className="btn btn-sm" onClick={() => cancel(wake)} aria-label={`${t('Cancel the wake')}: ${formatDateTime(wake.dueUtc)}`}>{t('Cancel')}</button>
                  </li>
                ))}
              </ul>
              {waiting.total > waiting.rows.length && <Link to={ONE_TIME_WAKES_PATH}>{t('See all {{count}}', { count: waiting.total })}</Link>}
            </>
          )}
          {heard.length > 0 && (
            <>
              <h4>{t(WAKE_SOURCE_TEXT.Chat)}</h4>
              <ul className="executive-rows">
                {heard.map((wake) => (
                  <li key={wake.id}>
                    <span><Link to={wakeHref(wake.id)} title={formatDateTime(wake.startedUtc ?? wake.dueUtc)}>{formatRelativeTime(wake.startedUtc ?? wake.dueUtc)}</Link> {wake.summary}</span>
                    <OutcomeBadge wake={wake} />
                  </li>
                ))}
              </ul>
            </>
          )}
        </>
      )}
      {adding && <ScheduleWakeDialog employee={employee} onClose={() => setAdding(false)} onScheduled={(wake) => { setAdding(false); pushToast('success', t('It wakes {{when}}.', { when: formatRelativeTime(wake.dueUtc) })); reload(); }} />}
      {orders.dialogs}
      {dialogs}
    </section>
  );
}
