import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, enumerateTriggers, enumerateWakes, getStandingOrder } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { StandingOrderDetail as OrderDetail, Trigger, Wake } from 'armada-ai-client/types/models';
import EmployeeRef from '../components/employees/EmployeeRef';
import IntervalChart from '../components/orders/IntervalChart';
import OrderFormDialog from '../components/orders/OrderFormDialog';
import OrderRevisions from '../components/orders/OrderRevisions';
import { useOrderActions } from '../components/orders/useOrderActions';
import WakeStrip from '../components/orders/WakeStrip';
import WakeTable from '../components/orders/WakeTable';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import StatusBadge from '../components/shared/StatusBadge';
import TriggerFormDialog from '../components/triggers/TriggerFormDialog';
import { SigningSecretDialog } from '../components/triggers/TriggerList';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { nextWakeReason, ORDER_ORIGIN_TEXT, ORDER_STATE_TEXT, orderFields, STANDING_ORDERS_PATH, triggersOf, wakeHref } from '../lib/standingOrders';
import { triggerHref } from '../lib/triggers';
import { useEmployeeName } from '../lib/useEmployeeNames';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { usePlaceNames } from '../lib/usePlaceNames';
import { useUserNames } from '../lib/useUserNames';

/** Wakes in the chart of the interval. */
const CHART_WAKES = 50;

/** One standing order: when it wakes next and why then, what it says, how its wakes went, and every change to it. */
export default function StandingOrderDetail() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { id = '' } = useParams();
  const { isAdmin, isTenantAdmin } = useAuth();
  const { pushToast } = useNotifications();
  const userName = useUserNames();
  const [detail, setDetail] = useState<OrderDetail | null>(null);
  const [wakes, setWakes] = useState<Wake[]>([]);
  const [triggers, setTriggers] = useState<Trigger[]>([]);
  const [problem, setProblem] = useState<'missing' | string | null>(null);
  const [editing, setEditing] = useState(false);
  const [adding, setAdding] = useState(false);
  const [secret, setSecret] = useState<{ trigger: Trigger; secret: string } | null>(null);

  const load = useCallback(async () => {
    try {
      const read = await getStandingOrder(id);
      setDetail(read);
      setProblem(null);
      enumerateWakes({ standingOrderId: id, maxResults: CHART_WAKES }).then((page) => setWakes(page.objects)).catch(() => undefined);
      listAll(enumerateTriggers, { employeeId: read.order.employeeId }).then((page) => setTriggers(page.objects)).catch(() => undefined);
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : apiErrorMessage(err, t('The standing order could not be read.')));
    }
  }, [id, t]);
  useEffect(() => { setDetail(null); setWakes([]); setTriggers([]); void load(); }, [load]);
  useLiveRefresh(['wake.', 'trigger.', 'freeze.'], () => void load());
  const actions = useOrderActions(() => void load());
  const vesselId = detail?.order.definition.vesselId;
  const workerName = useEmployeeName(detail?.order.definition.workEmployeeId);
  const placeName = usePlaceNames(vesselId ? [{ kind: 'Vessel', value: vesselId }] : []);

  const breadcrumb = [{ label: t('Standing Orders'), to: STANDING_ORDERS_PATH }, { label: detail?.order.definition.title ?? id }];
  if (!detail) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={t('Standing order')} />
        {problem === 'missing' ? <EmptyState title={t('Standing order not found.')} actions={<Link className="btn btn-primary" to={STANDING_ORDERS_PATH}>{t('Open Standing Orders')}</Link>}>{t('It does not exist, or you may not see it.')}</EmptyState>
          : problem ? <ErrorState message={problem} onRetry={() => void load()} /> : <LoadingState />}
      </div>
    );
  }

  const { order, openWake } = detail;
  const { definition } = order;
  const bounds = { min: detail.minIntervalMinutes, max: detail.maxIntervalMinutes };
  const pointing = triggersOf(order, triggers);
  const employee = { id: order.employeeId, name: detail.employeeName ?? order.employeeName ?? order.employeeId };
  const triggerName = (reference: string | null) => triggers.find((trigger) => trigger.id === reference)?.name ?? null;

  return (
    <div className="agent-card-tab">
      <PageHeader breadcrumb={breadcrumb} title={definition.title} subtitle={<EmployeeRef name={employee.name} id={employee.id} />}
        actions={(
          <>
            {order.state === 'Draft' && <button type="button" className="btn btn-primary btn-sm" onClick={() => void actions.resume(order)}>{t('Start')}</button>}
            {(order.state === 'Paused' || order.isHeld) && <button type="button" className="btn btn-primary btn-sm" onClick={() => void actions.resume(order)}>{t('Resume')}</button>}
            <button type="button" className="btn btn-sm" onClick={() => setEditing(true)}>{t('Edit')}</button>
            {order.state === 'Active' && <button type="button" className="btn btn-sm" onClick={() => actions.wake(order)} disabled={!!openWake} title={openWake ? t('It is awake now.') : t('Wake the employee for this order without waiting for its schedule.')}>{t('Wake now')}</button>}
            {order.state === 'Active' && <button type="button" className="btn btn-sm" onClick={() => actions.pause(order)}>{t('Pause')}</button>}
          </>
        )} />
      {problem && <ErrorState message={problem} onRetry={() => void load()} />}
      {order.isHeld && (
        <div className="alert alert-warning" role="status">
          <strong>{t('It found something that needs a person.')}</strong> {order.heldCondition} {order.heldByWakeId && <Link to={wakeHref(order.heldByWakeId)}>{t('See that wake')}</Link>} <Link to="/inbox">{t('Answer it in Needs You')}</Link>
        </div>
      )}
      <section className="card" aria-labelledby="order-next">
        <div className="authority-sections-head">
          <h3 id="order-next">{t('Next wake')}</h3>
          <StatusBadge status={order.state} title={t(ORDER_STATE_TEXT[order.state] ?? '')} />
        </div>
        {openWake ? <p><strong>{t('Awake now')}</strong>, {t('since {{time}}', { time: formatDateTime(openWake.startedUtc ?? openWake.createdUtc) })}. <Link to={wakeHref(openWake.id)}>{t('See this wake')}</Link></p>
          : order.state === 'Active' && order.nextDueUtc && <p className="order-next-time"><strong>{formatRelativeTime(order.nextDueUtc)}</strong> <span className="text-dim">{formatDateTime(order.nextDueUtc)}</span></p>}
        <p>{nextWakeReason(t, order, bounds)}</p>
        {order.state === 'Paused' && order.pausedReason && <p>{t('Reason')}: {order.pausedReason}</p>}
        <p>
          {pointing.length > 0 ? <>{t('These triggers can wake it sooner:')} {pointing.map((trigger, index) => <span key={trigger.id}>{index > 0 && ', '}<Link to={triggerHref(trigger.id)}>{trigger.name}</Link></span>)}.</> : <span className="text-dim">{t('No trigger wakes it sooner.')}</span>}
          {' '}{(isAdmin || isTenantAdmin) && <button type="button" className="btn btn-sm" onClick={() => setAdding(true)}>+ {t('Trigger')}</button>}
        </p>
      </section>
      <section className="card" aria-labelledby="order-recent">
        <h3 id="order-recent">{t('Recent wakes')}</h3>
        <WakeStrip wakes={detail.recentWakes} links />
        {definition.schedule === 'Interval' && <><h4>{t('Time between wakes')}</h4><IntervalChart wakes={wakes} min={bounds.min} max={bounds.max} /></>}
      </section>
      <section className="card" aria-labelledby="order-text">
        <h3 id="order-text">{t('The order')}</h3>
        <dl className="revision-definition">
          {orderFields(definition, t, (vessel) => placeName({ kind: 'Vessel', value: vessel }), () => workerName).filter(({ field }) => field !== 'Title').map(({ field, text, long }) => <div key={field} className={long ? 'revision-definition-long' : undefined}><dt>{t(field)}</dt><dd className={long ? 'task-text' : undefined}>{text}</dd></div>)}
          <div><dt>{t('Set by')}</dt><dd>{order.origin === 'Person' ? userName(order.requestedByUserId) ?? t(ORDER_ORIGIN_TEXT.Person) : t(ORDER_ORIGIN_TEXT[order.origin] ?? order.origin)}, {formatDateTime(order.createdUtc)}</dd></div>
        </dl>
      </section>
      <section className="card" aria-labelledby="order-wakes">
        <h3 id="order-wakes">{t('Wakes')}</h3>
        <WakeTable orderId={order.id} triggerName={triggerName} />
      </section>
      <section className="card" aria-labelledby="order-history">
        <h3 id="order-history">{t('Changes to the order')}</h3>
        <OrderRevisions order={order} />
      </section>
      {editing && <OrderFormDialog order={order} bounds={bounds} onClose={() => setEditing(false)} onSaved={(saved) => { setEditing(false); pushToast('success', t('{{name}} is saved.', { name: saved.definition.title })); void load(); }} />}
      {adding && <TriggerFormDialog trigger={null} defaults={{ employeeId: order.employeeId, standingOrderId: order.id }} onClose={() => setAdding(false)} onSaved={(trigger, value) => { setAdding(false); if (value) setSecret({ trigger, secret: value }); void load(); }} />}
      {secret && <SigningSecretDialog trigger={secret.trigger} secret={secret.secret} onClose={() => setSecret(null)} />}
      {actions.dialogs}
    </div>
  );
}
