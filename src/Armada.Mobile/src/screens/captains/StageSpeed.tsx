import { View } from 'react-native';
import { getCaptainStageSpeed } from '@dashboard/api/client';
import { formatStageDuration } from '@dashboard/lib/stageSpeed';
import type { CaptainStageSpeed, StageDurationObservation } from '@dashboard/types/models';
import { InfoRow } from '../../build/fields';
import { useLiveResource } from '../../build/useLiveResource';
import { AppText, Section, StatusBadge } from '../../components/ui';
import { useLocale } from '../../i18n/LocaleContext';

/**
 * The slow badge (the dashboard's StageSpeedChip, R17-5.20): the captain's p50 for a persona is more than 5 times the
 * fleet median. Standing alone, its spoken label carries the detail the dashboard puts in its tooltip; inside a list
 * row (`inRow`) it is the plain word, which the row reads with its other values. Nothing renders when empty.
 */
export function StageSpeedBadge({ slow, inRow, testID }: { slow: StageDurationObservation[]; inRow?: boolean; testID?: string }) {
  const { t } = useLocale();
  if (slow.length === 0) return null;
  if (inRow) return <View testID={testID}><StatusBadge label={t('slow')} tone="warning" /></View>;
  const detail = slow.map((p) => t('{{persona}}: p50 {{p50}} vs. fleet median {{median}}', {
    persona: p.persona, p50: formatStageDuration(p.p50Ms), median: formatStageDuration(p.fleetMedianMs),
  })).join('; ');
  return (
    <View accessible accessibilityLabel={t('Slow: this captain takes more than 5 times the fleet median for a stage. {{detail}}', { detail })} testID={testID}>
      <StatusBadge label={t('slow')} tone="warning" />
    </View>
  );
}

/**
 * Observed stage speed per persona on the captain screen (the dashboard's CaptainStageSpeedField, R17-5.20). A failed
 * read shows the same "no completed stages" line as an empty one.
 */
export function CaptainStageSpeedSection({ captainId }: { captainId: string }) {
  const { t } = useLocale();
  const resource = useLiveResource<CaptainStageSpeed | null>(
    () => Promise.resolve().then(() => getCaptainStageSpeed(captainId)).catch(() => null),
    [captainId],
    { live: ['mission.'] },
  );
  const personas = resource.data?.personas ?? [];
  return (
    <Section
      title={t('Observed speed')}
      footer={t('Observed stage duration per persona over this captain\'s most recent completed stages. Routing prefers the faster of otherwise equal captains, and the Fastest strategy ranks by it.')}
    >
      <View testID="captain-stage-speed">
        {personas.length === 0 ? (
          <InfoRow label={t('Observed speed')} value={t('No completed stages yet')} />
        ) : personas.map((p) => (
          <InfoRow key={p.persona} label={p.persona} testID={`captain-stage-speed-${p.persona}`}>
            <AppText>
              {t('{{persona}}: p50 {{p50}}, p95 {{p95}} ({{count}} stages)', {
                persona: p.persona, p50: formatStageDuration(p.p50Ms), p95: formatStageDuration(p.p95Ms), count: p.samples,
              })}
            </AppText>
            {p.slow ? <StageSpeedBadge slow={[p]} /> : null}
          </InfoRow>
        ))}
      </View>
    </Section>
  );
}
