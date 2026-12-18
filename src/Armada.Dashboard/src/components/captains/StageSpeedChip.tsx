import { useLocale } from '../../context/LocaleContext';
import { formatStageDuration } from '../../lib/stageSpeed';
import type { StageDurationObservation } from 'armada-ai-client/types/models';

interface StageSpeedChipProps {
  /** Employees the captain is slow for; nothing renders when empty. */
  slow: StageDurationObservation[];
}

/** The slow chip (R17-5.20): the captain's p50 for an employee is more than 5 times the fleet median. */
export default function StageSpeedChip({ slow }: StageSpeedChipProps) {
  const { t } = useLocale();
  if (slow.length === 0) return null;
  const detail = slow.map(p => t('{{employee}}: p50 {{p50}} vs. fleet median {{median}}', {
    employee: p.employeeName, p50: formatStageDuration(p.p50Ms), median: formatStageDuration(p.fleetMedianMs),
  })).join('; ');
  return (
    <span className="tag stalled" title={t('Slow: this captain takes more than 5 times the fleet median for a stage. {{detail}}', { detail })}>
      {t('slow')}
    </span>
  );
}
