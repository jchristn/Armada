import { useState } from 'react';
import { View } from 'react-native';
import { useRouter, type Href } from 'expo-router';
import { enumerateWakes, getNextWake } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { idleOrdersText, isListeningWake, nextWakeText, oneTimeWakeNote } from '@dashboard/lib/standingOrders';
import { FieldCard } from '../../components/resource/DetailParts';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { useLocale } from '../../i18n/LocaleContext';
import { wakePath } from '../../navigation/hubLinks';
import { useLoad, useReloadOnFocus } from '../../resource/useLoad';
import { WakeRow } from './WakeRows';
import { ScheduleWakeSheet } from './ScheduleWakeSheet';

/** When an employee wakes next and why, or that nothing wakes it, with the one-time wakes that wait and a way to set one. */
export function EmployeeWakes({ employee }: { employee: Pick<Employee, 'id' | 'name'> }) {
  const { t, formatRelativeTime } = useLocale();
  const router = useRouter();
  const [adding, setAdding] = useState(false);
  const { data, loading, error, reload } = useLoad(async () => {
    const [next, waiting] = await Promise.all([getNextWake(employee.id), enumerateWakes({ employeeId: employee.id, status: 'Waiting', source: 'Once', maxResults: 25 })]);
    const heard = next && next.channels > 0 ? (await enumerateWakes({ employeeId: employee.id, source: 'Chat', maxResults: 5 })).objects.filter(isListeningWake) : [];
    return { next, waiting: waiting.objects, heard };
  }, [employee.id], { live: ['wake.', 'freeze.'], fallbackError: t('When it wakes next could not be read.') });
  useReloadOnFocus(reload);
  const idle = data?.next ? idleOrdersText(t, data.next) : null;
  return (
    <FieldCard title={t('When it wakes')} testID="employee-wakes">
      {loading && !data ? <AppText muted style={resourceStyles.panel}>{t('Loading...')}</AppText> : null}
      {error ? <AppText color="danger" accessibilityRole="alert" style={resourceStyles.panel}>{error}</AppText> : null}
      {data?.next ? (
        <View style={resourceStyles.panel}>
          <AppText testID="employee-next-wake">{nextWakeText(t, data.next, formatRelativeTime)}</AppText>
          {idle ? <AppText muted>{idle}</AppText> : null}
        </View>
      ) : null}
      {data?.waiting.map((wake) => <ResourceRow key={wake.id} title={oneTimeWakeNote(t, wake)} subtitle={t('One-time wake')} meta={formatRelativeTime(wake.dueUtc)} onPress={() => router.push(wakePath(wake.id) as Href)} testID={`wake-${wake.id}`} />)}
      {data?.heard.map((wake) => <WakeRow key={wake.id} wake={wake} />)}
      <Button label={t('Wake it once')} variant="ghost" icon="alarm-outline" onPress={() => setAdding(true)} testID="employee-wake-once" />
      {adding ? <ScheduleWakeSheet employee={employee} onClose={() => setAdding(false)} onScheduled={() => { setAdding(false); void reload(); }} /> : null}
    </FieldCard>
  );
}
