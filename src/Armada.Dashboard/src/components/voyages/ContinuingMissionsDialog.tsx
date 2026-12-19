import { Link } from 'react-router-dom';
import type { ContinuingMission, VoyageCancelResult } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import DialogShell from '../shared/DialogShell';
import StatusBadge from '../shared/StatusBadge';

/** What was not stopped by cancelling one or more voyages. */
export interface CancelRemainder { going: number; missions: ContinuingMission[]; notCancelled: number; reason: string | null }

/** Adds up what each cancel left, or null when nothing goes on. */
export function cancelRemainder(results: readonly (VoyageCancelResult | null | undefined)[]): CancelRemainder | null {
  const left: CancelRemainder = { going: 0, missions: [], notCancelled: 0, reason: null };
  for (const result of results) {
    left.going += result?.continuingMissions ?? 0;
    left.missions.push(...(result?.continuing ?? []));
    left.notCancelled += result?.notCancelledMissions ?? 0;
    left.reason ??= result?.firstNotCancelledReason ?? null;
  }
  return left.going > 0 || left.notCancelled > 0 ? left : null;
}

/** After a cancel: which missions go on, and how to stop one. Cancelling a voyage does not stop work that already runs. */
export default function ContinuingMissionsDialog({ remainder, onClose }: { remainder: CancelRemainder | null; onClose: () => void }) {
  const { t } = useLocale();
  if (!remainder) return null;
  const more = remainder.going - remainder.missions.length;
  return (
    <DialogShell
      open
      title={t('Cancelled, but not everything stopped')}
      onClose={onClose}
      footer={<button type="button" className="btn btn-primary" onClick={onClose}>{t('Done')}</button>}
    >
      {remainder.going > 0 && (
        <>
          <p>{t('{count, plural, one {One mission goes on, because it already runs, is in review or lands. Open it to cancel it too.} other {# missions go on, because they already run, are in review or land. Open one to cancel it too.}}', { count: remainder.going })}</p>
          <ul className="voyage-continuing">
            {remainder.missions.map((mission) => (
              <li key={mission.id}><Link to={`/missions/${encodeURIComponent(mission.id)}`} onClick={onClose} data-i18n-skip="true">{mission.title || mission.id}</Link> <StatusBadge status={mission.status} /></li>
            ))}
          </ul>
          {more > 0 && <p className="text-dim">{t('{count, plural, one {And one more.} other {And # more.}}', { count: more })}</p>}
        </>
      )}
      {remainder.notCancelled > 0 && <p>{t('{count, plural, one {One waiting mission could not be cancelled. Try again.} other {# waiting missions could not be cancelled. Try again.}}', { count: remainder.notCancelled })}{remainder.reason && <> <span className="text-dim">{remainder.reason}</span></>}</p>}
    </DialogShell>
  );
}
