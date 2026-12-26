import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getMissionAttempts } from 'armada-ai-client';
import type { MissionAttemptHistory } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useMissionAttemptRevision } from '../../context/WebSocketContext';
import { attemptNextStep, dispositionClass, formatDurationMs } from '../../lib/reliability';

interface MissionAttemptsCardProps {
  missionId: string;
  /** Changes when the mission changes, so the history reloads. */
  revision?: string;
}

/**
 * Attempts timeline: each recorded attempt of the mission (captain, model, outcome, failure kind, repair, tier-up,
 * duration), oldest first, with the mission's tier-up and recovery counters. Reloads on mission, tier-up, repair,
 * and attempt events. Hidden until the mission has an attempt.
 */
export default function MissionAttemptsCard({ missionId, revision }: MissionAttemptsCardProps) {
  const { t, formatDateTime } = useLocale();
  const liveRevision = useMissionAttemptRevision(missionId);
  const [history, setHistory] = useState<MissionAttemptHistory | null>(null);

  const load = useCallback(async () => {
    try {
      setHistory(await getMissionAttempts(missionId));
    } catch {
      setHistory(null);
    }
  }, [missionId]);

  useEffect(() => { void load(); }, [load, revision, liveRevision]);

  if (!history || history.attempts.length === 0) return null;

  const counters: string[] = [];
  if (history.tierUpCount > 0) counters.push(t('Tier-ups: {{count}}', { count: history.tierUpCount }));
  if (history.redispatchAttempts > 0) counters.push(t('Resumes and reruns: {{count}}', { count: history.redispatchAttempts }));
  if (history.outputRepairAttempts > 0) counters.push(t('Output repairs: {{count}}', { count: history.outputRepairAttempts }));
  if (history.noOpRedispatchAttempts > 0) counters.push(t('No-op reruns: {{count}}', { count: history.noOpRedispatchAttempts }));
  if (history.stallRecoveryAttempts > 0) counters.push(t('Stall recoveries: {{count}}', { count: history.stallRecoveryAttempts }));
  // Recoveries per cause (R17-2.9): each cause spends its own allowance.
  if ((history.modelTimeoutRecoveries ?? 0) > 0) counters.push(t('Model timeouts: {{count}}', { count: history.modelTimeoutRecoveries }));
  if ((history.processExitRecoveries ?? 0) > 0) counters.push(t('Process exits: {{count}}', { count: history.processExitRecoveries }));
  if ((history.admiralRestartRecoveries ?? 0) > 0) counters.push(t('Admiral restarts: {{count}}', { count: history.admiralRestartRecoveries }));
  if ((history.hostLostRecoveries ?? 0) > 0) counters.push(t('Host losses: {{count}}', { count: history.hostLostRecoveries }));

  return (
    <div className="card mission-attempts-card" style={{ marginBottom: '1rem' }} data-testid="mission-attempts">
      <h3 style={{ marginTop: 0 }} title={t('Every attempt Armada recorded for this mission, oldest first: who ran it, how it ended, and what Armada did next. Updates live.')}>
        {t('Attempts ({{count}})', { count: history.attempts.length })}
      </h3>
      {(counters.length > 0 || history.tieredUpFromModel || history.tier) && (
        <p className="text-dim" style={{ margin: '0.25rem 0 0.5rem' }}>
          {history.tier && <span title={t('Tier the mission was last routed at.')}>{t('Tier {{tier}}', { tier: history.tier })}</span>}
          {history.tier && counters.length > 0 && ' · '}
          {counters.join(' · ')}
          {history.tieredUpFromModel && (
            <span> · {t('Tiered up from {{model}}', { model: history.tieredUpFromModel })}</span>
          )}
        </p>
      )}
      <div className="table-wrap">
        <table className="table">
          <thead>
            <tr>
              <th title={t('Attempt number, with the Judge rework round when there was one.')}>#</th>
              <th>{t('Captain')}</th>
              <th>{t('Model')}</th>
              <th title={t('How the attempt ended.')}>{t('Outcome')}</th>
              <th title={t('Why the attempt failed, as classified by Armada.')}>{t('Failure kind')}</th>
              <th title={t('What Armada did after the attempt: a repair rerun, a contract repair, or a tier-up to a stronger captain.')}>{t('Then')}</th>
              <th>{t('Duration')}</th>
            </tr>
          </thead>
          <tbody>
            {history.attempts.map(a => (
              <tr key={a.outcomeId} data-testid="mission-attempt-row">
                <td className="cell-nowrap">{a.attempt}{a.reworkRound > 0 ? ` (${t('rework {{round}}', { round: a.reworkRound })})` : ''}</td>
                <td className="cell-nowrap">
                  {a.captainId ? <Link to={`/captains/${encodeURIComponent(a.captainId)}`}>{a.captainName || a.captainId}</Link> : '-'}
                </td>
                <td className="cell-nowrap" title={[a.runtime, a.modelProvider].filter(Boolean).join(' / ') || undefined}>{a.model || '-'}</td>
                <td className="cell-nowrap">
                  <span className={`tag ${dispositionClass(a.disposition)}`}>{t(a.disposition)}</span>
                  {a.judgeVerdict && <span className="text-dim" style={{ marginInlineStart: '0.35rem' }} title={t('Judge verdict for this attempt.')}>{a.judgeVerdict}</span>}
                  {a.isEvaluation && <span className="tag info" style={{ marginInlineStart: '0.35rem' }}>{t('Evaluation')}</span>}
                </td>
                <td title={[a.failureReason, a.suspectedCause].filter(Boolean).join(' ') || undefined}>
                  {a.failureKind || a.runtimeFailureKind || '-'}
                  {a.failureKind && a.runtimeFailureKind && <span className="text-dim"> / {a.runtimeFailureKind}</span>}
                </td>
                <td className="cell-nowrap">{attemptNextStep(a, t)}</td>
                <td className="cell-nowrap" title={a.startedUtc ? formatDateTime(a.startedUtc) : undefined}>{formatDurationMs(a.durationMs)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
