import { Stack, useRouter, type Href } from 'expo-router';
import { getEmployee, getStandingOrder, getWake } from 'armada-ai-client';
import type { StandingOrderDetail, Wake } from 'armada-ai-client/types/models';
import { isListeningWake, oneTimeWakeAsker, oneTimeWakeNote, orderlessWakeTitle, WAKE_SOURCE_TEXT } from '@dashboard/lib/standingOrders';
import { wakeWord } from '@dashboard/lib/executiveRecords';
import { conversationPath } from '@dashboard/lib/askNavigation';
import { lineageHref } from '@dashboard/lib/lineages';
import { ActionBar, DetailBody, DetailHeader, DetailPending, Field, FieldCard, TextBlock } from '../../components/resource/DetailParts';
import { resourceStyles } from '../../components/resource/styles';
import { Banner } from '../../components/ui/Banner';
import { Button } from '../../components/ui/Button';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { useLocale } from '../../i18n/LocaleContext';
import { employeePath, standingOrderPath } from '../../navigation/hubLinks';
import { useLoad } from '../../resource/useLoad';
import { useCancelWake } from './useCancelWake';

interface WakeData {
  wake: Wake;
  order: StandingOrderDetail | null;
  /** Name of the employee of a one-time wake, which has no order to say it. */
  employee: string | null;
}

/** One wake (/wakes/:id): why it started, when, and what came of it, with the way to everything it caused. */
export function WakeDetail({ id }: { id: string }) {
  const { t, formatDateTime } = useLocale();
  const router = useRouter();
  const { data, loading, refreshing, error, reload, refresh } = useLoad<WakeData>(async () => {
    const wake = await getWake(id);
    if (wake.source === 'Once') return { wake, order: null, employee: await getEmployee(wake.employeeId).then((found) => found.name, () => null) };
    return { wake, order: wake.standingOrderId ? await getStandingOrder(wake.standingOrderId).catch(() => null) : null, employee: null };
  }, [id], { live: ['wake.'], fallbackError: t('The wake could not be read.') });
  const { cancel, dialog } = useCancelWake(() => void reload());
  if (!data) return <DetailPending loading={loading} error={error} onRetry={() => void reload()} />;

  const { wake, order, employee } = data;
  const waits = wake.state === 'Waiting';
  const once = wake.source === 'Once';
  const listening = isListeningWake(wake);
  const word = wakeWord(wake);
  const why = once ? [oneTimeWakeAsker(t, wake), oneTimeWakeNote(t, wake)] : [t(WAKE_SOURCE_TEXT[wake.source] ?? wake.source), wake.note];
  const go = (path: string) => router.push(path as Href);
  return (
    <DetailBody refreshing={refreshing} onRefresh={() => void refresh()} testID="wake-detail">
      <Stack.Screen options={{ title: t('Wake') }} />
      <DetailHeader title={order?.order.definition.title ?? t(orderlessWakeTitle(wake) ?? 'Wake')} subtitle={wake.id} badges={<StatusBadge label={t(word.text)} tone={word.tone} />} />
      {waits && !listening ? <ActionBar><Button label={t('Cancel the wake')} variant="secondary" style={resourceStyles.action} onPress={() => cancel(wake)} testID="wake-cancel" /></ActionBar> : null}
      {error ? <Banner tone="danger" title={error} /> : null}
      {wake.condition ? <Banner tone={wake.outcome === 'Attention' ? 'warning' : 'info'} title={wake.condition} /> : null}
      {wake.summary ? <TextBlock title={t('What came of it')} text={wake.summary} testID="wake-summary" /> : null}
      <FieldCard>
        <Field label={once && !wake.startedUtc ? t('Why it wakes') : t('Why it woke')} value={why.filter(Boolean).join(': ')} testID="wake-reason" />
        <Field label={waits ? t('Wakes at') : t('Due')} value={formatDateTime(wake.dueUtc)} />
        {wake.startedUtc ? <Field label={t('Started')} value={formatDateTime(wake.startedUtc)} /> : null}
        {wake.endedUtc ? <Field label={t('Ended')} value={formatDateTime(wake.endedUtc)} /> : null}
      </FieldCard>
      <FieldCard>
        {once ? <Field label={t('Employee')} value={employee ?? wake.employeeId} onPress={() => go(employeePath(wake.employeeId))} testID="wake-employee" /> : null}
        {once && wake.conversationId ? <Field label={t('It answers in')} value={t('The conversation')} onPress={() => go(conversationPath(wake.conversationId!))} testID="wake-conversation" /> : null}
        {once || listening ? null : <Field label={t('Standing order')} value={order?.order.definition.title ?? wake.standingOrderId} onPress={() => go(standingOrderPath(wake.standingOrderId))} testID="wake-order" />}
        {wake.voyageId ? <Field label={t('Voyage')} value={wake.voyageId} onPress={() => go(`/voyages/${encodeURIComponent(wake.voyageId!)}`)} /> : null}
        {wake.lineageId ? <Field label={t('Everything it caused')} value={wake.lineageId} onPress={() => go(lineageHref(wake.lineageId!))} testID="wake-lineage" /> : null}
      </FieldCard>
      {dialog}
    </DetailBody>
  );
}
