import { useCallback, useEffect, useState } from 'react';
import { apiErrorMessage, acceptAgentCard, getRemoteEmployee, hireRemoteEmployee, refreshRemoteAgentCard } from 'armada-ai-client';
import type { Employee, RemoteEmployee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { employeeLabel, listWorkingEmployees } from '../../lib/employees';
import { cardDifferences, outsideCard, REMOTE_STATE_TEXT } from '../../lib/remoteAgents';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import OutsideCardView from './OutsideCardView';

/** The agent behind a remote employee: its state, the change of its card that waits for a person, and the card in use. */
export default function RemoteAgentPanel({ employee, canChange, onChanged }: { employee: Employee; canChange: boolean; onChanged?: () => void }) {
  const { t, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const [remote, setRemote] = useState<RemoteEmployee | null>(null);
  const [loadError, setLoadError] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [managers, setManagers] = useState<Employee[]>([]);
  const [managerId, setManagerId] = useState('');

  const load = useCallback(async () => {
    try {
      setRemote(await getRemoteEmployee(employee.id));
      setLoadError('');
    } catch (err: unknown) {
      setLoadError(apiErrorMessage(err, t('The agent could not be read.')));
    }
  }, [employee.id, t]);
  useEffect(() => { void load(); }, [load]);
  useLiveRefresh(['peer.'], () => void load(), (message) => (message.data as { id?: string } | undefined)?.id === employee.id);
  const draft = remote?.agent.state === 'Draft';
  useEffect(() => { if (draft) listWorkingEmployees().then((all) => setManagers(all.filter((other) => other.duties.includes('Manage') || other.hasOffice))).catch(() => undefined); }, [draft]);

  async function run(act: () => Promise<RemoteEmployee>, done: (answer: RemoteEmployee) => string) {
    try {
      setBusy(true);
      setError('');
      const answer = await act();
      setRemote(answer);
      pushToast('success', done(answer));
      onChanged?.();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The agent could not be changed.')));
      // The card may have changed again, so show the one that waits now.
      void load();
    } finally {
      setBusy(false);
    }
  }

  if (loadError && !remote) return <ErrorState message={loadError} onRetry={() => void load()} />;
  if (!remote) return <LoadingState />;
  const { agent } = remote;
  const differences = agent.pendingCardJson ? cardDifferences(outsideCard(agent.cardJson), outsideCard(agent.pendingCardJson)) : [];
  const name = employee.name;

  return (
    <div className="agent-card-tab">
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {agent.pendingCardJson && (
        <section className="card card-change" aria-labelledby="card-change">
          <h3 id="card-change">{t('The Agent Card of {{name}} changed', { name })}</h3>
          <p>{t('The agent behind {{name}} now describes itself differently. Until you accept the new card, Armada sends it no work. Accept it only if you expected this change. If you did not, ask whoever runs the agent, or retire the employee.', { name })}</p>
          <p className="text-dim">{agent.pendingCardVerified ? t('The new card has a valid signature.') : t('The new card has no signature that proves who wrote it.')}</p>
          {differences.length === 0 ? <p className="text-dim">{t('Only details that Armada does not use are different.')}</p> : (
            <table className="token-list card-differences">
              <thead><tr><th scope="col">{t('What')}</th><th scope="col">{t('In use now')}</th><th scope="col">{t('On the new card')}</th></tr></thead>
              <tbody>
                {differences.map((change) => (
                  <tr key={`${change.label}-${change.subject ?? ''}`}>
                    <th scope="row">{t(change.label)}{change.subject && <div className="text-dim">{change.subject}</div>}</th>
                    <td data-label={t('In use now')}>{change.before ?? <span className="text-dim">{t('Nothing')}</span>}</td>
                    <td data-label={t('On the new card')}>{change.after ?? <span className="text-dim">{t('Nothing')}</span>}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
          {canChange && <div className="form-actions"><button type="button" className="btn btn-primary" disabled={busy} onClick={() => void run(() => acceptAgentCard(employee.id, remote.pendingCardHash ?? ''), () => t('The new card is in use.'))}>{t('Accept the new card')}</button></div>}
        </section>
      )}
      {draft && (
        <section className="card" aria-labelledby="agent-draft">
          <h3 id="agent-draft">{t('{{name}} waits to be accepted', { name })}</h3>
          <p>{t('A peer announced this agent. It takes no work until a person gives it a manager.')}{agent.announcementExpiresUtc && ` ${t('The announcement ends {{time}}.', { time: formatDateTime(agent.announcementExpiresUtc) })}`}</p>
          {canChange && (
            <div className="form-stack">
              <label className="form-field">
                <span>{t('Manager')}</span>
                <select value={managerId} onChange={(event) => setManagerId(event.target.value)} disabled={busy}>
                  <option value="">{t('No manager: it answers to a person')}</option>
                  {managers.map((manager) => <option key={manager.id} value={manager.id}>{employeeLabel(manager)}</option>)}
                </select>
              </label>
              <div className="form-actions"><button type="button" className="btn btn-primary" disabled={busy} onClick={() => void run(() => hireRemoteEmployee(employee.id, { parentEmployeeId: managerId || null }), () => t('{{name}} can take work now.', { name }))}>{t('Accept the employee')}</button></div>
            </div>
          )}
        </section>
      )}
      <section className="card" aria-labelledby="agent-outside">
        <div className="authority-sections-head">
          <h3 id="agent-outside">{t('The agent outside Armada')} <span className={`tag remote-${agent.state.toLowerCase()}`}>{t(REMOTE_STATE_TEXT[agent.state] ?? agent.state)}</span></h3>
          {canChange && agent.protocol === 'A2A' && (
            <button type="button" className="btn btn-sm" disabled={busy} title={t('Read the card from the agent now. A changed card waits until you accept it.')}
              onClick={() => void run(() => refreshRemoteAgentCard(employee.id), (answer) => (answer.agent.pendingCardJson ? t('The card changed. Look at the change before you accept it.') : answer.agent.lastError ? t('The agent could not be reached.') : t('The card is up to date.')))}>{t('Check the card now')}</button>
          )}
        </div>
        {agent.state === 'Unavailable' && <p className="alert alert-warning" role="note">{t('Armada cannot use this agent now, so work for it waits.')} {agent.lastError ?? agent.cardNote}</p>}
        <p className="text-dim">{t('Armada sends it the text of each task and treats its answers as text from outside. It never gets your secrets, apart from the credential you chose for it.')}</p>
        <OutsideCardView agent={agent} />
      </section>
    </div>
  );
}
