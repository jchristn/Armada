import { Stack, useRouter, type Href } from 'expo-router';
import { getStandingOrder } from 'armada-ai-client';
import { orderWord } from '@dashboard/lib/executiveRecords';
import { scheduleText } from '@dashboard/lib/standingOrders';
import { ActionBar, DetailBody, DetailHeader, DetailPending, Field, FieldCard } from '../../components/resource/DetailParts';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Banner } from '../../components/ui/Banner';
import { Button } from '../../components/ui/Button';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { useLocale } from '../../i18n/LocaleContext';
import { employeePath, wakePath } from '../../navigation/hubLinks';
import { usePeople } from '../../resource/people';
import { useLoad, useReloadOnFocus } from '../../resource/useLoad';
import { canPause, canResume, resumeLabel, useOrderActions } from './useOrderActions';
import { WakeRows } from './WakeRows';

/**
 * One standing order (/standing-orders/:id), where the push of a wake that needs a person lands: what it found, the two
 * answers, what the order asks for, when it wakes next, and its latest wakes. It is written and changed on the dashboard.
 */
export function StandingOrderDetail({ id, embedded, onChanged }: { id: string; embedded?: boolean; onChanged?: () => void }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const router = useRouter();
  const people = usePeople();
  const { data, loading, refreshing, error, reload, refresh } = useLoad(() => getStandingOrder(id), [id], { live: ['wake.'], fallbackError: t('The standing order could not be read.') });
  useReloadOnFocus(reload);
  const actions = useOrderActions(() => { void reload(); onChanged?.(); });
  if (!data) return <DetailPending loading={loading} error={error} onRetry={() => void reload()} />;

  const { order, openWake, recentWakes } = data;
  const { definition } = order;
  const name = data.employeeName ?? order.employeeId;
  const word = orderWord(order);
  const waiting = order.state === 'Active' && !order.isHeld;
  const when = (utc: string) => `${formatRelativeTime(utc)} (${formatDateTime(utc)})`;

  return (
    <DetailBody embedded={embedded} refreshing={refreshing} onRefresh={() => void refresh()} testID="standing-order">
      {!embedded ? <Stack.Screen options={{ title: t('Standing order') }} /> : null}
      <DetailHeader title={definition.title} subtitle={order.id} badges={<StatusBadge label={t(word.text)} tone={word.tone} />} />
      {error ? <Banner tone="danger" title={error} /> : null}
      {order.isHeld ? <Banner tone="warning" title={order.heldCondition || t('A wake needs a person.')} message={t('{{name}} waits for your answer: resume the order when it is dealt with, or pause it.', { name })} testID="order-held" /> : null}
      {order.state === 'Paused' && order.pausedReason ? <Banner tone="info" title={t('Paused')} message={order.pausedReason} testID="order-paused" /> : null}
      <ActionBar>
        {canResume(order) ? <Button label={t(resumeLabel(order))} icon="play-outline" onPress={() => actions.resume(order)} style={resourceStyles.action} testID="order-resume" /> : null}
        {canPause(order) ? <Button label={t('Pause the order')} icon="pause-outline" variant="secondary" onPress={() => actions.pause(order)} style={resourceStyles.action} testID="order-pause" /> : null}
        {waiting && !openWake ? <Button label={t('Wake now')} icon="alarm-outline" variant="ghost" onPress={() => actions.wake(order)} accessibilityHint={t('It looks once, now. The schedule stays as it is.')} style={resourceStyles.action} testID="order-wake" /> : null}
      </ActionBar>
      <FieldCard>
        <Field label={t('Employee')} value={name} onPress={() => router.push(employeePath(order.employeeId) as Href)} testID="order-employee" />
        <Field label={t('When it wakes')} value={scheduleText(t, order.definition)} testID="order-schedule" />
        {openWake ? <Field label={t('Now')} value={t('It is awake. This wake started {{when}}.', { when: formatRelativeTime(openWake.startedUtc ?? openWake.createdUtc) })} onPress={() => router.push(wakePath(openWake.id) as Href)} /> : null}
        {waiting && order.nextDueUtc ? <Field label={t('Next wake')} value={when(order.nextDueUtc)} testID="order-next" /> : null}
        {order.lastWakeUtc ? <Field label={t('Last wake')} value={when(order.lastWakeUtc)} /> : null}
      </FieldCard>
      <FieldCard title={t('Latest wakes')} testID="order-wakes"><WakeRows wakes={recentWakes} emptyText={t('It has not woken yet.')} /></FieldCard>
      <FieldCard title={t('What it is asked to do')}>
        <Field label={t('Objective')} value={definition.objective} />
        {definition.healthy ? <Field label={t('All is well when')} value={definition.healthy} /> : null}
        {definition.mayDo ? <Field label={t('What it may do by itself')} value={definition.mayDo} /> : null}
        {definition.escalateTo ? <Field label={t('Who it turns to')} value={definition.escalateTo} /> : null}
        {order.requestedByUserId ? <Field label={t('Requested by')} value={people.get(order.requestedByUserId) ?? order.requestedByUserId} /> : null}
      </FieldCard>
      <AppText variant="caption" muted style={resourceStyles.pad}>{t('Change the order on the dashboard.')}</AppText>
      {actions.dialog}
    </DetailBody>
  );
}
