import { Stack, useRouter, type Href } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';
import { closeLineage, getLineage } from 'armada-ai-client';
import { FREEZES_PATH, GUARD_TEXT } from '@dashboard/lib/freezes';
import { lineageHref, lineageSteps, lineageTitle, ROOT_KIND_TEXT, rootHref, type LineageStep } from '@dashboard/lib/lineages';
import { useNames } from '../../approvals/names';
import { useAuth } from '../../auth/AuthContext';
import { statusTone } from '../../components/ask/statusTone';
import { PlaceFreezeSheet } from '../../components/freezes/FreezeSheets';
import { ActionBar, DetailBody, DetailHeader, DetailPending, Field, FieldCard } from '../../components/resource/DetailParts';
import { ResourceRow, useConfirm } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Banner } from '../../components/ui/Banner';
import { Button } from '../../components/ui/Button';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { usePeople } from '../../resource/people';
import { errorText, useLoad } from '../../resource/useLoad';
import { LineageCounters, LineageFeedback, LineageTook } from './LineageFeedback';
import type { OperationsDetailProps } from './listTypes';
import { statusName } from '@dashboard/lib/statusDescriptions';

/** One piece of work from its start to its last mission, oldest step first (/lineages/:id). */
export function LineageDetail({ id, embedded }: OperationsDetailProps) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const router = useRouter();
  const { isTenantAdmin, isAdmin, user } = useAuth();
  const { pushToast } = useNotifications();
  const people = usePeople();
  const { confirm, dialog } = useConfirm('lineage-confirm');
  const [freezing, setFreezing] = useState(false);
  const { data, loading, refreshing, error, reload, refresh } = useLoad(() => getLineage(id), [id], { live: ['lineage.', 'mission.', 'freeze.'], fallbackError: t('The lineage could not be read.') });
  const names = useNames(data ? [data.lineage.rootEmployeeId, ...data.missions.map((mission) => mission.employeeId)] : []);
  if (!data) return <DetailPending loading={loading} error={error} onRetry={() => void reload()} />;

  const { lineage, rootTotals, hold } = data;
  const go = (path: string) => router.push(path as Href);
  const person = (userId: string) => people.get(userId) ?? userId;
  const mine = lineage.people.some((entry) => entry.userId === user?.user?.id);
  const mayStop = isAdmin || isTenantAdmin || mine;
  const started = [t(ROOT_KIND_TEXT[lineage.rootKind] ?? lineage.rootKind), lineage.people.map((entry) => person(entry.userId)).join(', ')].filter(Boolean).join(': ');
  const start = rootHref(lineage);

  const close = () => confirm({
    title: t('Close this lineage?'),
    message: t('Nothing new can start from this work. What runs now finishes.'),
    confirmLabel: t('Close'),
    onConfirm: async () => {
      try {
        await closeLineage(id);
        pushToast('success', t('The lineage is closed.'));
        void reload();
      } catch (err: unknown) {
        pushToast('error', errorText(err, t('The lineage was not closed.')));
      }
    },
  });

  function row(step: LineageStep) {
    const meta = formatRelativeTime(step.utc);
    if (step.kind === 'mission') {
      const { mission } = step;
      return <ResourceRow key={step.key} title={mission.title || mission.id} subtitle={[t('Mission'), names[mission.employeeId ?? '']].filter(Boolean).join(', ')} badge={{ label: t(statusName(mission.status)), tone: statusTone(mission.status) }} meta={meta} onPress={() => go(`/missions/${encodeURIComponent(mission.id)}`)} testID={`lineage-mission-${mission.id}`} />;
    }
    if (step.kind === 'guard') return <ResourceRow key={step.key} title={t(step.event.action === 'Refuse' ? 'Refused by a limit' : 'Frozen by a limit')} subtitle={`${t(GUARD_TEXT[step.event.guard] ?? step.event.guard)} (${step.event.used} / ${step.event.limit})`} meta={meta} />;
    if (step.kind === 'caused') return <ResourceRow key={step.key} title={t('Started more work')} subtitle={lineageTitle(step.lineage, t)} badge={{ label: t(step.lineage.state), tone: statusTone(step.lineage.state) }} meta={meta} onPress={() => go(lineageHref(step.lineage.id))} />;
    if (step.kind === 'started') return <ResourceRow key={step.key} title={t('Started')} subtitle={started} meta={meta} onPress={start ? () => go(start) : undefined} />;
    return <ResourceRow key={step.key} title={t('Closed')} subtitle={lineage.closedByUserId ? t('By {{who}}', { who: person(lineage.closedByUserId) }) : null} meta={meta} />;
  }

  return (
    <DetailBody embedded={embedded} refreshing={refreshing} onRefresh={() => void refresh()} testID="lineage-detail">
      {!embedded ? <Stack.Screen options={{ title: t('Lineage') }} /> : null}
      <DetailHeader title={lineageTitle(lineage, t)} subtitle={lineage.id} badges={<StatusBadge label={t(lineage.state)} tone={statusTone(lineage.state)} />} />
      <AppText muted style={resourceStyles.pad}>{t('Everything that one piece of work caused, from its start.')}</AppText>
      {hold ? (
        <View>
          <Banner tone="warning" title={t('This work is frozen.')} message={hold.reason ?? undefined} />
          <Button label={t('See freezes')} variant="secondary" onPress={() => go(FREEZES_PATH)} />
        </View>
      ) : null}
      {mayStop && lineage.state !== 'Closed' ? (
        <ActionBar>
          {lineage.state === 'Open' ? <Button label={t('Freeze')} variant="dangerQuiet" onPress={() => setFreezing(true)} style={resourceStyles.action} testID="lineage-freeze" /> : null}
          <Button label={t('Close')} variant="secondary" onPress={close} accessibilityHint={t('Let nothing new start from this work. What runs now finishes.')} style={resourceStyles.action} testID="lineage-close" />
        </ActionBar>
      ) : null}
      <FieldCard>
        <Field label={t('Started by')} value={started} onPress={start ? () => go(start) : undefined} testID="lineage-started-by" />
        <Field label={t('Executive')} value={lineage.rootEmployeeId ? names[lineage.rootEmployeeId] ?? lineage.rootEmployeeId : t('None, a person sent it directly')} onPress={lineage.rootEmployeeId ? () => go(`/employees/${encodeURIComponent(lineage.rootEmployeeId!)}`) : undefined} />
        <Field label={t('Work so far')} value={[t('{count, plural, one {# mission} other {# missions}}', { count: rootTotals.missions }), t('{count, plural, one {# answer} other {# answers}}', { count: rootTotals.turns }), t('{count, plural, one {# lineage} other {# lineages}}', { count: rootTotals.lineages })].join(', ')} />
        {lineage.causedByLineageId ? <Field label={t('Caused by')} value={lineage.causedByLineageId} onPress={() => go(lineageHref(lineage.causedByLineageId!))} /> : null}
        <Field label={t('Last activity')} value={formatDateTime(lineage.lastActivityUtc)} />
      </FieldCard>
      <LineageCounters lineageId={id} state={lineage.state} />
      <LineageTook lineageId={id} state={lineage.state} />
      <LineageFeedback lineageId={id} />
      <FieldCard title={t('Timeline')}>{lineageSteps(data).map(row)}</FieldCard>
      {lineage.missionCount > data.missions.length ? <AppText muted>{t('Showing {{shown}} of {{total}} missions.', { shown: data.missions.length, total: lineage.missionCount })}</AppText> : null}
      {freezing ? <PlaceFreezeSheet scopes={['Lineage']} scopeId={id} onClose={() => setFreezing(false)} onPlaced={() => { setFreezing(false); pushToast('warning', t('Work is frozen.')); void reload(); }} /> : null}
      {dialog}
    </DetailBody>
  );
}
