import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, cancelAgentTask, getAgentTask } from 'armada-ai-client';
import type { AgentTaskDetail as Detail } from 'armada-ai-client/types/models';
import AgentTaskStateBadge from '../components/a2a/AgentTaskStateBadge';
import EmployeeRef from '../components/employees/EmployeeRef';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import CopyButton from '../components/shared/CopyButton';
import ErrorModal from '../components/shared/ErrorModal';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { conversationPath } from '../lib/askNavigation';
import { AGENT_TASK_CALLER_TEXT, AGENT_TASK_KIND_TEXT, AGENT_TASK_STATE_HELP_TEXT, AGENT_TASKS_PATH, agentTaskHref, eventIsCaller, eventText, isFinalTask, isWaitingTask, taskArtifacts } from '../lib/agentTasks';
import { lineageHref } from '../lib/lineages';
import { useEmployeeNames } from '../lib/useEmployeeNames';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useUserNames } from '../lib/useUserNames';

/** One task: what was asked, every state it went through, the work it belongs to, and its results. */
export default function AgentTaskDetail() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { id = '' } = useParams();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const { pushToast } = useNotifications();
  const userName = useUserNames();
  const [detail, setDetail] = useState<Detail | null>(null);
  const [problem, setProblem] = useState<'missing' | string | null>(null);
  const [cancelling, setCancelling] = useState(false);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    try {
      setDetail(await getAgentTask(id));
      setProblem(null);
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : apiErrorMessage(err, t('The task could not be read.')));
    }
  }, [id, t]);
  useEffect(() => { setDetail(null); void load(); }, [load]);
  useLiveRefresh(['task.'], () => void load(), (message) => (message.data as { id?: string } | undefined)?.id === id);
  const employeeName = useEmployeeNames([detail?.task.employeeId, detail?.task.callerEmployeeId]);

  const title = detail?.task.title || t('Task');
  const breadcrumb = [{ label: t('Tasks'), to: AGENT_TASKS_PATH }, { label: detail?.task.title || id }];
  if (!detail) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={title} />
        {problem === 'missing' ? <EmptyState title={t('Task not found.')} actions={<Link className="btn btn-primary" to={AGENT_TASKS_PATH}>{t('Open Tasks')}</Link>}>{t('It does not exist, or you may not see it.')}</EmptyState>
          : problem ? <ErrorState message={problem} onRetry={() => void load()} /> : <LoadingState />}
      </div>
    );
  }

  const { task, events } = detail;
  const final = isFinalTask(task.state);
  const canCancel = !final && (isAdmin || isTenantAdmin || (!task.callerEmployeeId && !!task.callerUserId && task.callerUserId === user?.user?.id));
  const artifacts = taskArtifacts(task, events);
  const steps = events.filter((event) => event.kind !== 'Artifact');

  async function cancel() {
    setCancelling(false);
    try {
      await cancelAgentTask(id);
      pushToast('success', t('The task is cancelled.'));
      void load();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The task could not be cancelled.')));
    }
  }

  return (
    <div className="agent-card-tab">
      <PageHeader breadcrumb={breadcrumb} title={title} subtitle={t(AGENT_TASK_STATE_HELP_TEXT[task.state] ?? '')}
        actions={canCancel && <button type="button" className="btn btn-sm btn-danger" onClick={() => setCancelling(true)}>{t('Cancel task')}</button>} />
      {problem && <ErrorState message={problem} onRetry={() => void load()} />}
      {isWaitingTask(task.state) && (
        <p className="alert alert-warning" role="note">{task.state === 'AuthRequired' ? t('Nothing happens until a person decides.') : t('Nothing happens until whoever asked answers.')} <Link to="/inbox">{t('Open Needs You')}</Link></p>
      )}
      {task.errorText && <p className={`alert ${task.state === 'Failed' ? 'alert-error' : 'alert-warning'}`} role="note">{task.errorText}</p>}
      <div className="card">
        <dl className="approval-facts">
          <div><dt>{t('Status')}</dt><dd><AgentTaskStateBadge state={task.state} /></dd></div>
          <div><dt>{t('Employee')}</dt><dd><EmployeeRef name={employeeName(task.employeeId) ?? task.employeeId} id={task.employeeId} duty={task.duty} /></dd></div>
          <div><dt>{t('Asked by')}</dt><dd>{task.callerEmployeeId ? <EmployeeRef name={employeeName(task.callerEmployeeId) ?? task.callerEmployeeId} id={task.callerEmployeeId} /> : task.callerKind === 'Person' ? userName(task.callerUserId) ?? t(AGENT_TASK_CALLER_TEXT.Person) : t(AGENT_TASK_CALLER_TEXT[task.callerKind] ?? task.callerKind)}</dd></div>
          <div><dt>{t('Kind')}</dt><dd>{t(AGENT_TASK_KIND_TEXT[task.kind] ?? task.kind)}</dd></div>
          <div><dt>{t('Asked')}</dt><dd title={formatDateTime(task.createdUtc)}>{formatRelativeTime(task.createdUtc)}</dd></div>
          {task.completedUtc && <div><dt>{t('Ended')}</dt><dd title={formatDateTime(task.completedUtc)}>{formatRelativeTime(task.completedUtc)}</dd></div>}
        </dl>
      </div>
      {task.instructions && task.instructions !== task.title && (
        <section className="card" aria-labelledby="task-request"><h3 id="task-request">{t('What was asked')}</h3><p className="task-text">{task.instructions}</p></section>
      )}
      <section className="card" aria-labelledby="task-results">
        <h3 id="task-results">{t('Results')}</h3>
        {artifacts.length === 0 ? <p className="text-dim">{final ? t('It ended without a result.') : t('No result yet.')}</p> : artifacts.map((artifact) => (
          <article key={artifact.id} className="task-artifact">
            <div className="authority-sections-head"><h4>{artifact.name && artifact.name !== 'Result' ? artifact.name : t('Result')}</h4><CopyButton text={artifact.text} title={t('Copy the result.')} /></div>
            {artifact.outside && <p className="text-dim">{t('An agent outside Armada wrote this. Check it before you act on it.')}</p>}
            <p className="task-text">{artifact.text}</p>
          </article>
        ))}
      </section>
      <section className="card" aria-labelledby="task-lineage">
        <h3 id="task-lineage">{t('What it belongs to')}</h3>
        <dl className="approval-facts">
          {task.lineageId && <div><dt>{t('Lineage')}</dt><dd><Link to={lineageHref(task.lineageId)}>{t('Everything this piece of work caused')}</Link></dd></div>}
          {task.parentTaskId && <div><dt>{t('Part of')}</dt><dd><Link to={agentTaskHref(task.parentTaskId)}>{t('The task it came from')}</Link></dd></div>}
          {task.voyageId && <div><dt>{t('Voyage')}</dt><dd><Link to={`/voyages/${encodeURIComponent(task.voyageId)}`}>{task.voyageId}</Link></dd></div>}
          {task.missionId && <div><dt>{t('Mission')}</dt><dd><Link to={`/missions/${encodeURIComponent(task.missionId)}`}>{task.missionId}</Link></dd></div>}
          {task.conversationId && <div><dt>{t('Conversation')}</dt><dd><Link to={conversationPath(task.conversationId)}>{t('Open the conversation')}</Link></dd></div>}
          {!task.lineageId && !task.parentTaskId && !task.voyageId && !task.missionId && !task.conversationId && <div><dt>{t('Lineage')}</dt><dd>{t('It stands alone.')}</dd></div>}
        </dl>
      </section>
      <section aria-labelledby="task-history">
      <h3 id="task-history">{t('History')}</h3>
      <ol className="lineage-timeline">
        {steps.map((event) => {
          const text = eventText(event);
          return (
            <li key={event.id}>
              <time dateTime={event.createdUtc} title={formatDateTime(event.createdUtc)}>{formatRelativeTime(event.createdUtc)}</time>
              <div>{event.kind === 'Message' ? <strong>{eventIsCaller(event) ? t('Whoever asked') : employeeName(task.employeeId) ?? t('Employee')}</strong> : <AgentTaskStateBadge state={event.state} />}{text && <p className="task-text">{text}</p>}</div>
            </li>
          );
        })}
      </ol>
      </section>
      <ConfirmDialog open={cancelling} title={t('Cancel this task?')} message={task.voyageId ? t('The employee stops, and the voyage it started is cancelled too.') : t('The employee stops working on it.')} confirmLabel={t('Cancel task')} cancelLabel={t('Keep it')} danger onCancel={() => setCancelling(false)} onConfirm={() => void cancel()} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
