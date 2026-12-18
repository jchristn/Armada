import { useEffect, useState } from 'react';
import { getCaptainStageSpeed } from 'armada-ai-client';
import { useLocale } from '../../context/LocaleContext';
import { formatStageDuration } from '../../lib/stageSpeed';
import type { CaptainStageSpeed } from 'armada-ai-client/types/models';
import StageSpeedChip from './StageSpeedChip';

interface CaptainStageSpeedFieldProps {
  captainId: string;
}

/** Observed stage speed per employee on the captain page (R17-5.20). A failed read shows nothing. */
export default function CaptainStageSpeedField({ captainId }: CaptainStageSpeedFieldProps) {
  const { t } = useLocale();
  const [speed, setSpeed] = useState<CaptainStageSpeed | null>(null);

  useEffect(() => {
    let live = true;
    setSpeed(null);
    Promise.resolve().then(() => getCaptainStageSpeed(captainId)).then(result => { if (live) setSpeed(result ?? null); }).catch(() => { if (live) setSpeed(null); });
    return () => { live = false; };
  }, [captainId]);

  const employees = speed?.employees ?? [];
  return (
    <div className="detail-field">
      <span className="detail-label" title={t('Observed stage duration per employee over this captain\'s most recent completed stages. Routing prefers the faster of otherwise equal captains, and the Fastest strategy ranks by it.')}>{t('Observed speed')}</span>
      {employees.length === 0
        ? <span className="text-dim">{t('No completed stages yet')}</span>
        : (
          <span style={{ display: 'flex', flexDirection: 'column', gap: '0.2rem' }}>
            {employees.map(p => (
              <span key={p.employeeName}>
                {t('{{employee}}: p50 {{p50}}, p95 {{p95}} ({{count}} stages)', {
                  employee: p.employeeName, p50: formatStageDuration(p.p50Ms), p95: formatStageDuration(p.p95Ms), count: p.samples,
                })}
                {p.slow ? <>{' '}<StageSpeedChip slow={[p]} /></> : null}
              </span>
            ))}
          </span>
        )}
    </div>
  );
}
