import { Stack, useRouter, type Href } from 'expo-router';
import { getStandingOrder, getWake } from 'armada-ai-client';
import type { StandingOrderDetail, Wake } from 'armada-ai-client/types/models';
import { WAKE_SOURCE_TEXT } from '@dashboard/lib/standingOrders';
import { wakeWord } from '@dashboard/lib/executiveRecords';
import { lineageHref } from '@dashboard/lib/lineages';
import { DetailBody, DetailHeader, DetailPending, Field, FieldCard, TextBlock } from '../../components/resource/DetailParts';
import { Banner } from '../../components/ui/Banner';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { useLocale } from '../../i18n/LocaleContext';
import { standingOrderPath } from '../../navigation/hubLinks';
import { useLoad } from '../../resource/useLoad';

interface WakeData {
  wake: Wake;
  order: StandingOrderDetail | null;
}

/** One wake (/wakes/:id): why it started, when, and what came of it, with the way to everything it caused. */
export function WakeDetail({ id }: { id: string }) {
  const { t, formatDateTime } = useLocale();
  const router = useRouter();
  const { data, loading, refreshing, error, reload, refresh } = useLoad<WakeData>(async () => {
    const wake = await getWake(id);
    return { wake, order: await getStandingOrder(wake.standingOrderId).catch(() => null) };
  }, [id], { live: ['wake.'], fallbackError: t('The wake could not be read.') });
  if (!data) return <DetailPending loading={loading} error={error} onRetry={() => void reload()} />;

  const { wake, order } = data;
  const word = wakeWord(wake);
  const go = (path: string) => router.push(path as Href);
  return (
    <DetailBody refreshing={refreshing} onRefresh={() => void refresh()} testID="wake-detail">
      <Stack.Screen options={{ title: t('Wake') }} />
      <DetailHeader title={order?.order.definition.title ?? t('Wake')} subtitle={wake.id} badges={<StatusBadge label={t(word.text)} tone={word.tone} />} />
      {error ? <Banner tone="danger" title={error} /> : null}
      {wake.condition ? <Banner tone={wake.outcome === 'Attention' ? 'warning' : 'info'} title={wake.condition} /> : null}
      {wake.summary ? <TextBlock title={t('What came of it')} text={wake.summary} testID="wake-summary" /> : null}
      <FieldCard>
        <Field label={t('Why it woke')} value={[t(WAKE_SOURCE_TEXT[wake.source] ?? wake.source), wake.note].filter(Boolean).join(': ')} testID="wake-reason" />
        <Field label={t('Due')} value={formatDateTime(wake.dueUtc)} />
        {wake.startedUtc ? <Field label={t('Started')} value={formatDateTime(wake.startedUtc)} /> : null}
        {wake.endedUtc ? <Field label={t('Ended')} value={formatDateTime(wake.endedUtc)} /> : null}
      </FieldCard>
      <FieldCard>
        <Field label={t('Standing order')} value={order?.order.definition.title ?? wake.standingOrderId} onPress={() => go(standingOrderPath(wake.standingOrderId))} testID="wake-order" />
        {wake.voyageId ? <Field label={t('Voyage')} value={wake.voyageId} onPress={() => go(`/voyages/${encodeURIComponent(wake.voyageId!)}`)} /> : null}
        {wake.lineageId ? <Field label={t('Everything it caused')} value={wake.lineageId} onPress={() => go(lineageHref(wake.lineageId!))} testID="wake-lineage" /> : null}
      </FieldCard>
    </DetailBody>
  );
}
