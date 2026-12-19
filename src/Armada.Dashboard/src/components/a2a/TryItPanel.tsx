import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateAgentTasks, listVessels, streamA2AMessage } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { A2AStreamUpdate, AgentTaskState, Employee, Vessel } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { AGENT_TASK_STATE_HELP_TEXT, agentTaskHref, isFinalTask } from '../../lib/agentTasks';
import AgentTaskStateBadge from './AgentTaskStateBadge';

interface Step { key: number; utc: string; state: AgentTaskState | null; text: string | null; mine: boolean; artifact: boolean }
interface Follow { taskId: string | null; contextId: string | null; state: AgentTaskState | null }

const NOTHING: Follow = { taskId: null, contextId: null, state: null };

/** Send an employee a message the way an agent outside Armada does, and watch each state of the task as it comes. */
export default function TryItPanel({ employee }: { employee: Employee }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const [text, setText] = useState('');
  const [vesselId, setVesselId] = useState('');
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [steps, setSteps] = useState<Step[]>([]);
  const [task, setTask] = useState<Follow>(NOTHING);
  const [recordId, setRecordId] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const abort = useRef<AbortController | null>(null);
  const doesMissions = employee.duties.some((duty) => duty !== 'Manage' && duty !== 'Converse');
  useEffect(() => () => abort.current?.abort(), []);
  useEffect(() => { if (doesMissions) listAll(listVessels).then((page) => setVessels(page.objects)).catch(() => undefined); }, [doesMissions]);

  // The protocol's task id is not the id of the record; the context id is on both.
  const { contextId } = task;
  useEffect(() => {
    if (!contextId) return undefined;
    let active = true;
    enumerateAgentTasks({ employeeId: employee.id, maxResults: 25 }).then((page) => {
      if (active) setRecordId(page.objects.find((row) => row.contextId === contextId)?.id ?? null);
    }).catch(() => undefined);
    return () => { active = false; };
  }, [contextId, employee.id]);

  const add = (step: Omit<Step, 'key' | 'utc'>) => setSteps((current) => {
    const last = current[current.length - 1];
    // A finished task repeats its result as the message of its last state.
    const repeated = last?.artifact && last.text === step.text;
    return [...current, { ...step, text: repeated ? null : step.text, key: current.length, utc: new Date().toISOString() }];
  });
  function onUpdate(update: A2AStreamUpdate) {
    setTask((current) => ({ taskId: update.taskId ?? current.taskId, contextId: update.contextId ?? current.contextId, state: update.state ?? current.state }));
    if (update.state || update.text) add({ state: update.state, text: update.text, mine: false, artifact: update.artifact });
  }

  const answering = task.state === 'InputRequired';
  async function send(event: FormEvent) {
    event.preventDefault();
    const said = text.trim();
    if (!said || busy) return;
    const controller = new AbortController();
    abort.current = controller;
    if (!answering) { setSteps([]); setTask(NOTHING); setRecordId(null); }
    add({ state: null, text: said, mine: true, artifact: false });
    setText('');
    setError('');
    setBusy(true);
    try {
      await streamA2AMessage(employee.tenantId ?? 'default', employee.handle ?? '', {
        text: said, ...(answering ? { taskId: task.taskId, contextId: task.contextId } : vesselId ? { vesselId } : {}),
      }, onUpdate, controller.signal);
    } catch (err: unknown) {
      if (!controller.signal.aborted) { setError(apiErrorMessage(err, t('The message could not be sent.'))); setText(said); }
    } finally {
      if (abort.current === controller) { abort.current = null; setBusy(false); }
    }
  }

  const waiting = busy && (task.state === null || !isFinalTask(task.state));
  return (
    <div className="try-it">
      <p className="text-dim">{t('Your message goes through the same address that agents outside Armada use, signed in as you. It makes a real task.')}</p>
      <form className="form-stack" onSubmit={(event) => void send(event)}>
        <label className="form-field">
          <span>{answering ? t('Your answer') : t('Message')}</span>
          <textarea rows={2} value={text} onChange={(event) => setText(event.target.value)} disabled={busy} maxLength={20000} />
        </label>
        {doesMissions && !answering && vessels.length > 0 && (
          <label className="form-field">
            <span>{t('Work on')}</span>
            <select value={vesselId} onChange={(event) => setVesselId(event.target.value)} disabled={busy} title={t('Without a vessel it only answers. With one it starts a mission that can change the repository.')}>
              <option value="">{t('Nothing, only answer')}</option>
              {vessels.map((vessel) => <option key={vessel.id} value={vessel.id}>{vessel.name}</option>)}
            </select>
            {vesselId && <span className="text-dim">{t('This starts a mission that can change the repository.')}</span>}
          </label>
        )}
        <div className="form-actions">
          <button type="submit" className="btn btn-primary" disabled={busy || !text.trim()}>{busy ? t('Waiting...') : answering ? t('Answer|verb') : t('Send')}</button>
          {busy && <button type="button" className="btn" onClick={() => abort.current?.abort()} title={t('The task goes on. You find it under Activity, Tasks.')}>{t('Stop watching')}</button>}
        </div>
      </form>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <ol className="lineage-timeline try-it-steps" aria-live="polite" aria-busy={waiting} aria-label={t('What happened')}>
        {steps.map((step) => (
          <li key={step.key}>
            <time dateTime={step.utc} title={formatDateTime(step.utc)}>{formatRelativeTime(step.utc)}</time>
            <div>
              {step.mine ? <strong>{t('You')}</strong> : step.artifact ? <strong>{t('Result')}</strong> : step.state && <AgentTaskStateBadge state={step.state} />}
              {step.text ? <p className="task-text">{step.text}</p> : step.state && <span className="text-dim">{t(AGENT_TASK_STATE_HELP_TEXT[step.state])}</span>}
            </div>
          </li>
        ))}
      </ol>
      {task.state === 'AuthRequired' && <p><Link className="btn btn-sm" to="/inbox">{t('Open Needs You')}</Link></p>}
      {recordId && <p><Link to={agentTaskHref(recordId)}>{t('Open the task')}</Link></p>}
    </div>
  );
}
