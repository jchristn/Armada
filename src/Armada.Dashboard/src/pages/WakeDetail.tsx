import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, getChatLink, getStandingOrder, getTrigger, getWake } from 'armada-ai-client';
import type { ChatLink, StandingOrder, Trigger, Wake } from 'armada-ai-client/types/models';
import EmployeeRef from '../components/employees/EmployeeRef';
import OutcomeBadge from '../components/orders/OutcomeBadge';
import { useCancelWake } from '../components/orders/useCancelWake';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import { useLocale } from '../context/LocaleContext';
import { conversationPath } from '../lib/askNavigation';
import { formatTurnDuration } from '../lib/askFormat';
import { chatChannelName, chatConnectionHref } from '../lib/chat';
import { lineageHref } from '../lib/lineages';
import { intervalText, isListeningWake, ONE_TIME_WAKES_PATH, oneTimeWakeNote, orderlessWakeTitle, STANDING_ORDERS_PATH, standingOrderHref, WAKE_OUTCOME_TEXT, WAKE_STATE_TEXT, wakeCauseText } from '../lib/standingOrders';
import { triggerHref } from '../lib/triggers';
import { useEmployeeName } from '../lib/useEmployeeNames';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useUserNames } from '../lib/useUserNames';

/** One wake: why the employee woke, what it found and did, and when the order wakes next. */
export default function WakeDetail() {
  const { t, formatDateTime } = useLocale();
  const { id = '' } = useParams();
  const userName = useUserNames();
  const [wake, setWake] = useState<Wake | null>(null);
  const [order, setOrder] = useState<StandingOrder | null>(null);
  const [trigger, setTrigger] = useState<Trigger | null>(null);
  const [channel, setChannel] = useState<ChatLink | null>(null);
  const [problem, setProblem] = useState<'missing' | string | null>(null);
  const employeeName = useEmployeeName(wake?.employeeId);

  const load = useCallback(async () => {
    try {
      setWake(await getWake(id));
      setProblem(null);
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : apiErrorMessage(err, t('The wake could not be read.')));
    }
  }, [id, t]);
  useEffect(() => { setWake(null); void load(); }, [load]);
  useLiveRefresh(['wake.'], () => void load(), (message) => (message.data as { id?: string } | undefined)?.id === id);
  const once = wake?.source === 'Once';
  const listening = !!wake && isListeningWake(wake);
  const orderId = once || listening ? null : wake?.standingOrderId;
  const linkId = listening ? wake.sourceReference : null;
  const { cancel, dialogs } = useCancelWake(() => void load());
  const reference = wake && wake.source !== 'Manual' && wake.source !== 'Schedule' && !once && !listening ? wake.sourceReference : null;
  useEffect(() => {
    let active = true;
    setOrder(null);
    setTrigger(null);
    if (orderId) getStandingOrder(orderId).then((detail) => { if (active) setOrder(detail.order); }).catch(() => undefined);
    if (reference) getTrigger(reference).then((found) => { if (active) setTrigger(found); }).catch(() => undefined);
    setChannel(null);
    if (linkId) getChatLink(linkId).then((found) => { if (active) setChannel(found); }).catch(() => undefined);
    return () => { active = false; };
  }, [orderId, reference, linkId]);

  const breadcrumb = [{ label: t('Standing Orders'), to: STANDING_ORDERS_PATH }, ...(once ? [{ label: t('One-time wakes'), to: ONE_TIME_WAKES_PATH }] : orderId ? [{ label: order?.definition.title ?? orderId, to: standingOrderHref(orderId) }] : []), { label: wake ? formatDateTime(wake.startedUtc ?? wake.dueUtc) : id }];
  if (!wake) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={t('Wake')} />
        {problem === 'missing' ? <EmptyState title={t('Wake not found.')} actions={<Link className="btn btn-primary" to={STANDING_ORDERS_PATH}>{t('Open Standing Orders')}</Link>}>{t('It does not exist, you may not see it, or it was old enough to be deleted.')}</EmptyState>
          : problem ? <ErrorState message={problem} onRetry={() => void load()} /> : <LoadingState />}
      </div>
    );
  }

  const waits = wake.state === 'Waiting';
  const took = wake.startedUtc && wake.endedUtc ? Date.parse(wake.endedUtc) - Date.parse(wake.startedUtc) : null;
  return (
    <div className="agent-card-tab">
      <PageHeader breadcrumb={breadcrumb} title={order ? t('Wake for {{name}}', { name: order.definition.title }) : t(orderlessWakeTitle(wake) ?? 'Wake')} subtitle={formatDateTime(wake.startedUtc ?? wake.dueUtc)}
        actions={waits && !listening && <button type="button" className="btn btn-sm" onClick={() => cancel(wake)}>{t('Cancel the wake')}</button>} />
      {problem && <ErrorState message={problem} onRetry={() => void load()} />}
      <section className="card" aria-labelledby="wake-outcome">
        <div className="authority-sections-head"><h3 id="wake-outcome">{waits ? t('Status') : t('What came of it')}</h3><OutcomeBadge wake={wake} /></div>
        <p>{wake.summary ? <span className="task-text">{wake.summary}</span> : t(wake.outcome ? WAKE_OUTCOME_TEXT[wake.outcome] ?? '' : WAKE_STATE_TEXT[wake.state] ?? '')}</p>
        {wake.condition && <p><strong>{t('What it found')}:</strong> {wake.condition}</p>}
        {!waits && (wake.voyageId || wake.lineageId) && <p className="act-permission">
          {wake.voyageId && <Link to={`/voyages/${encodeURIComponent(wake.voyageId)}`}>{t('The work it sent out')}</Link>}
          {wake.lineageId && <Link to={lineageHref(wake.lineageId)}>{t('Everything it set in motion')}</Link>}
          {wake.lineageId && <Link to={`/activity?source=agent-acts&lineage=${encodeURIComponent(wake.lineageId)}`}>{t('What it did without asking')}</Link>}
        </p>}
      </section>
      <section className="card" aria-labelledby="wake-why">
        <h3 id="wake-why">{once && !wake.startedUtc ? t('Why it wakes') : t('Why it woke')}</h3>
        <dl className="approval-facts">
          <div><dt>{once ? t('Who asked') : t('Started by')}</dt><dd>{wakeCauseText(t, wake, { person: userName(once ? wake.sourceReference : wake.requestedByUserId), trigger: trigger?.name })}{trigger && <> (<Link to={triggerHref(trigger.id)}>{t('Open the trigger')}</Link>)</>}{channel && <> (<Link to={chatConnectionHref(channel.connectionId)}>{chatChannelName(channel, t)}</Link>)</>}</dd></div>
          <div><dt>{t('Employee')}</dt><dd><EmployeeRef name={employeeName ?? wake.employeeId} id={wake.employeeId} /></dd></div>
          <div><dt>{waits ? t('Wakes at') : t('Was due')}</dt><dd>{formatDateTime(wake.dueUtc)}</dd></div>
          {wake.askedUtc && <div><dt>{t('Asked on')}</dt><dd>{formatDateTime(wake.askedUtc)}</dd></div>}
          {wake.missionId && <div><dt>{t('Asked for in')}</dt><dd><Link to={`/missions/${encodeURIComponent(wake.missionId)}`}>{t('Open the mission')}</Link></dd></div>}
          {wake.conversationId && <div><dt>{t('It answers in')}</dt><dd><Link to={conversationPath(wake.conversationId)}>{t('The conversation')}</Link></dd></div>}
          {!(once && !wake.startedUtc) && <div><dt>{t('Started')}</dt><dd>{wake.startedUtc ? formatDateTime(wake.startedUtc) : '-'}{took !== null && <span className="text-dim"> ({t('took {{time}}', { time: took < 60000 ? formatTurnDuration(took) : intervalText(t, Math.round(took / 60000)) })})</span>}</dd></div>}
          {!once && !listening && <div><dt>{t('Wait after it')}</dt><dd>{wake.requestedNextUtc ? t('It asked to wake at {{when}}.', { when: formatDateTime(wake.requestedNextUtc) }) : wake.intervalMinutes == null ? '-' : intervalText(t, wake.intervalMinutes)}</dd></div>}
          {wake.attempt > 1 && <div><dt>{t('Attempt')}</dt><dd>{wake.attempt}</dd></div>}
        </dl>
        {wake.isPrivate && <p className="text-dim">{oneTimeWakeNote(t, wake)}</p>}
        {wake.note && <><h4 id="wake-note">{once ? t('What for') : t('What it was told')}</h4><pre className="text-diff" tabIndex={0} aria-labelledby="wake-note">{wake.note}</pre></>}
      </section>
      {dialogs}
    </div>
  );
}
