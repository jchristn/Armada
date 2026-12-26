import { useState } from 'react';
import { approveMissionReview, restartMission, retryMissionLanding, transitionMission } from 'armada-ai-client';
import { Link } from 'react-router-dom';
import { useIsMember } from '../../context/MemberContext';
import { useLocale } from '../../context/LocaleContext';
import { FREEZES_PATH } from '../../lib/freezes';
import { BLOCKER_ACTION_LABEL, BLOCKER_REASON_LABEL, blockerNeedsPerson, blockerSummary, blockerVesselPath, parseBudgetMinutes } from '../../lib/voyageBlockers';
import type { Captain, VoyageBlocker, VoyageBlockerAction, VoyageBlockerReport } from 'armada-ai-client/types/models';

interface VoyageBlockerBannerProps {
  report: VoyageBlockerReport | null;
  captains: Captain[];
  /** Called after an action succeeded, to reload the voyage. */
  onChanged: () => void;
  /** Shows an action's failure. */
  onError: (message: string) => void;
}

/**
 * Why the voyage is not finished (R17-6.4): the main blocker in one sentence at the top of the voyage, the others on
 * request, and the suggested actions as buttons (retry landing, release hold, extend budget, choose captain, restart, and
 * the vessel's parallel voyages).
 */
export default function VoyageBlockerBanner({ report, captains, onChanged, onError }: VoyageBlockerBannerProps) {
  const member = useIsMember();
  const { t, formatRelativeTime } = useLocale();
  const [expanded, setExpanded] = useState(false);
  const [busy, setBusy] = useState(false);
  const [budgetFor, setBudgetFor] = useState<string | null>(null);
  const [budgetText, setBudgetText] = useState('');
  const [captainFor, setCaptainFor] = useState<string | null>(null);
  const [captainId, setCaptainId] = useState('');

  if (!report || report.finished) return null;
  const main = report.blockers[0];
  if (!main) {
    return (
      <div className="alert alert-info" style={{ marginBottom: 16 }} data-testid="voyage-blocker-banner">
        {t('Nothing blocks this voyage: {{count}} stages running.', { count: report.runningMissions })}
      </div>
    );
  }

  async function run(blocker: VoyageBlocker, action: VoyageBlockerAction, options?: { stageBudgetMinutes?: number; requestedCaptainId?: string }) {
    if (!blocker.missionId) return;
    setBusy(true);
    try {
      if (action.kind === 'RetryLanding') await retryMissionLanding(blocker.missionId);
      else if (action.kind === 'ReleaseHold') await approveMissionReview(blocker.missionId);
      else if (action.kind === 'RestartStage' && action.method === 'PUT') await transitionMission(blocker.missionId, { status: 'Pending' });
      else await restartMission(blocker.missionId, options);
      setBudgetFor(null);
      setCaptainFor(null);
      onChanged();
    } catch (e: unknown) {
      onError(t('{{action}} failed: {{message}}', { action: t(BLOCKER_ACTION_LABEL[action.kind]), message: e instanceof Error ? e.message : String(e) }));
    } finally {
      setBusy(false);
    }
  }

  function renderActions(blocker: VoyageBlocker) {
    if (member || blocker.actions.length === 0 || !blocker.missionId) return null;
    const key = blocker.missionId;
    return (
      <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', marginTop: 6, alignItems: 'center' }}>
        {blocker.actions.map(action => {
          if (action.kind === 'ExtendBudget') {
            if (budgetFor === key) {
              const minutes = parseBudgetMinutes(budgetText);
              return (
                <span key={action.kind} style={{ display: 'inline-flex', gap: 4, alignItems: 'center' }}>
                  <input aria-label={t('Stage budget (minutes)')} style={{ width: 90 }} value={budgetText} onChange={e => setBudgetText(e.target.value)} placeholder={t('minutes')} />
                  <button className="btn-sm" disabled={busy || minutes == null} onClick={() => run(blocker, action, { stageBudgetMinutes: minutes ?? undefined })}>{t('Extend and restart')}</button>
                  <button className="btn-sm" onClick={() => setBudgetFor(null)}>{t('Cancel')}</button>
                </span>
              );
            }
            return <button key={action.kind} className="btn-sm" disabled={busy} onClick={() => { setBudgetFor(key); setBudgetText(''); }}>{t(BLOCKER_ACTION_LABEL[action.kind])}</button>;
          }
          const vesselPath = blockerVesselPath(action);
          if (vesselPath) return <Link key={action.kind} className="btn-sm" to={vesselPath}>{t(BLOCKER_ACTION_LABEL[action.kind])}</Link>;
          if (action.kind === 'ChooseCaptain') {
            if (captainFor === key) {
              return (
                <span key={action.kind} style={{ display: 'inline-flex', gap: 4, alignItems: 'center' }}>
                  <select aria-label={t('Captain')} value={captainId} onChange={e => setCaptainId(e.target.value)}>
                    <option value="">{t('Choose a captain')}</option>
                    {captains.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
                  </select>
                  <button className="btn-sm" disabled={busy || !captainId} onClick={() => run(blocker, action, { requestedCaptainId: captainId })}>{t('Run on this captain')}</button>
                  <button className="btn-sm" onClick={() => setCaptainFor(null)}>{t('Cancel')}</button>
                </span>
              );
            }
            return <button key={action.kind} className="btn-sm" disabled={busy} onClick={() => { setCaptainFor(key); setCaptainId(''); }}>{t(BLOCKER_ACTION_LABEL[action.kind])}</button>;
          }
          return <button key={action.kind} className="btn-sm" disabled={busy} onClick={() => run(blocker, action)}>{t(BLOCKER_ACTION_LABEL[action.kind])}</button>;
        })}
      </div>
    );
  }

  function renderBlocker(blocker: VoyageBlocker, index: number) {
    return (
      <div key={(blocker.missionId ?? 'voyage') + index} style={{ marginTop: index === 0 ? 0 : 10 }} data-testid="voyage-blocker">
        <div>
          <strong>{t(BLOCKER_REASON_LABEL[blocker.reason] ?? 'Unknown')}</strong>
          {blocker.missionTitle && <> {'·'} {blocker.missionTitle}</>}
          <span className="text-muted" style={{ fontSize: 12, marginInlineStart: 8 }}>{t('since {{time}}', { time: formatRelativeTime(blocker.sinceUtc) })}</span>
          {blocker.estimatedClearUtc && <span className="text-muted" style={{ fontSize: 12, marginInlineStart: 8 }}>{t('expected to clear {{time}}', { time: formatRelativeTime(blocker.estimatedClearUtc) })}</span>}
        </div>
        <div style={{ fontSize: 13 }}>{blockerSummary(t, blocker)}{blocker.reason === 'Frozen' && <> <Link to={FREEZES_PATH}>{t('See freezes')}</Link></>}</div>
        {renderActions(blocker)}
      </div>
    );
  }

  const rest = report.blockers.slice(1);
  return (
    <div className={blockerNeedsPerson(main.reason) ? 'alert alert-warning' : 'alert alert-info'} style={{ marginBottom: 16 }} data-testid="voyage-blocker-banner">
      <div className="text-muted" style={{ fontSize: 12, marginBottom: 4 }} title={t('Computed from the voyage\'s stages now: the stage holding the voyage longest comes first.')}>{t('Why this voyage is not finished')}</div>
      {renderBlocker(main, 0)}
      {rest.length > 0 && (
        <div style={{ marginTop: 8 }}>
          <button className="btn-sm" onClick={() => setExpanded(e => !e)}>
            {expanded ? t('Hide other blockers') : t('{{count}} more blockers', { count: report.blockerCount - 1 })}
          </button>
          {expanded && rest.map((b, i) => renderBlocker(b, i + 1))}
        </div>
      )}
    </div>
  );
}
