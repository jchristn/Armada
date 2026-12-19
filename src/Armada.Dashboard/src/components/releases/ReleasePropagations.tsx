import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, getPropagation, listPropagations, openDependentUpdates, settlePropagation } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Propagation, Release } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { FAILURE_REASON_LABELS, SKIP_REASON_LABELS } from '../../lib/fleetActionLabels';
import { PROPAGATION_HOLD_TEXT, PROPAGATION_TARGET_BADGE } from '../../lib/releases';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import ConfirmDialog from '../shared/ConfirmDialog';
import { ErrorState } from '../shared/StateBlocks';
import WordBadge from '../shared/WordBadge';

/** The updates a release opened in the repositories that use it, and the ones it left for a person. */
export default function ReleasePropagations({ release, wantedId, canOpen }: { release: Release; wantedId?: string | null; canOpen: boolean }) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [propagations, setPropagations] = useState<Propagation[]>([]);
  const [error, setError] = useState('');
  const [settling, setSettling] = useState<Propagation | null>(null);
  const [opening, setOpening] = useState(false);
  const load = useCallback(async () => {
    try {
      const page = await listAll((params) => listPropagations(params, release.id));
      setPropagations(await Promise.all(page.objects.map((entry) => getPropagation(entry.id))));
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The updates could not be read.')));
    }
  }, [release.id, t]);
  useEffect(() => { void load(); }, [load]);
  useLiveRefresh(['propagation.', 'release.'], () => void load());
  // The server sends no event for each repository, so this looks again for as long as one is under way.
  const underWay = propagations.some((propagation) => propagation.targets.some((target) => target.state === 'Waiting' || target.state === 'Running'));
  useEffect(() => {
    if (!underWay) return undefined;
    const timer = setInterval(() => void load(), 5000);
    return () => clearInterval(timer);
  }, [underWay, load]);
  useEffect(() => { if (wantedId && propagations.length > 0) document.getElementById(wantedId)?.scrollIntoView?.({ block: 'center' }); }, [wantedId, propagations.length]);

  async function act(call: () => Promise<unknown>, done: string) {
    setSettling(null);
    setOpening(false);
    try {
      await call();
      pushToast('success', done);
      setError('');
      await load();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('That did not work.')));
    }
  }

  const offer = canOpen && release.status === 'Shipped' && propagations.length === 0;
  if (propagations.length === 0 && !offer && !error) return null;
  return (
    <section className="card artifact-card" aria-labelledby="release-propagations">
      <div className="authority-sections-head">
        <h3 id="release-propagations">{t('Repositories that use it')}</h3>
        {offer && <button type="button" className="btn btn-sm" onClick={() => setOpening(true)}>{t('Update them')}</button>}
      </div>
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      {propagations.length === 0 && !error && <p className="text-dim">{t('No update was opened for this release.')}</p>}
      {propagations.map((propagation) => {
        const left = propagation.targets.filter((target) => target.state === 'LeftForPerson' && !target.completedUtc);
        return (
          <div key={propagation.id} id={propagation.id}>
            {propagation.leftForPersonCount > 0 && left.length > 0 && (
              <p className="alert alert-warning" role="note">{t('{count, plural, one {# repository is left for you. Update it, then say that it is done.} other {# repositories are left for you. Update them, then say that it is done.}}', { count: left.length })} <button type="button" className="btn btn-sm" onClick={() => setSettling(propagation)}>{t('It is done')}</button></p>
            )}
            {propagation.targets.length === 0 && <p className="text-dim">{t('No repository here uses this package.')}</p>}
            {propagation.targets.length > 0 && <div className="table-wrap"><table>
              <thead><tr><th scope="col">{t('Repository')}</th><th scope="col">{t('State')}</th><th scope="col">{t('What it uses')}</th><th scope="col">{t('Work')}</th></tr></thead>
              <tbody>{propagation.targets.map((target) => (
                <tr key={target.vesselId}>
                  <td><Link to={`/vessels/${encodeURIComponent(target.vesselId)}`}>{target.vesselName}</Link></td>
                  <td><WordBadge badge={PROPAGATION_TARGET_BADGE[target.state]} /> <span className="text-dim">{target.holdReason ? t(PROPAGATION_HOLD_TEXT[target.holdReason]) : target.message && t(FAILURE_REASON_LABELS[target.message] ?? SKIP_REASON_LABELS[target.message] ?? target.message)}</span></td>
                  <td>{target.uses}</td>
                  <td>{target.voyageId ? <Link to={`/voyages/${encodeURIComponent(target.voyageId)}`}>{t('Open Voyage')}</Link> : '-'}</td>
                </tr>
              ))}</tbody>
            </table></div>}
          </div>
        );
      })}
      <ConfirmDialog open={settling !== null} title={t('Are they updated?')} message={t('Armada stops reminding you about them. It does not check.')} confirmLabel={t('It is done')} onCancel={() => setSettling(null)} onConfirm={() => { if (settling) void act(() => settlePropagation(settling.id), t('Saved.')); }} />
      <ConfirmDialog open={opening} title={t('Update the repositories that use it?')} message={t('Armada starts work in each of them, in batches. An update never releases anything: each repository needs its own approval for that.')} confirmLabel={t('Update them')} onCancel={() => setOpening(false)} onConfirm={() => void act(() => openDependentUpdates({ releaseId: release.id }), t('The updates are on their way.'))} />
    </section>
  );
}
