import { useCallback } from 'react';
import { Link, useParams } from 'react-router-dom';
import { getConsult } from 'armada-ai-client';
import Actor, { useActorNames } from '../components/feedback/Actor';
import RecordPlaceholder from '../components/feedback/RecordPlaceholder';
import StateTag from '../components/feedback/StateTag';
import CopyButton from '../components/shared/CopyButton';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import { useLocale } from '../context/LocaleContext';
import { agentTaskHref } from '../lib/agentTasks';
import { CONSULT_STATE_HELP_TEXT, CONSULT_STATE_TEXT, consultHref, feedbackHref, isFinalConsult } from '../lib/feedback';
import { clipText } from '../lib/clipText';
import { lineageHref } from '../lib/lineages';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useRecord } from '../lib/useRecord';

/** One question from an employee to a colleague, with its answer. */
export default function ConsultDetail() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { id = '' } = useParams();
  const read = useCallback(() => getConsult(id), [id]);
  const record = useRecord(read, t('The consult could not be read.'));
  useLiveRefresh(['consult.'], () => { void record.reload(); });
  const consult = record.value;
  const names = useActorNames([consult?.askerEmployeeId, consult?.employeeId]);

  const list = feedbackHref('consults');
  const asker = consult ? names.employee(consult.askerEmployeeId) ?? consult.askerName ?? consult.askerEmployeeId : '';
  const answerer = consult ? names.employee(consult.employeeId) ?? consult.employeeName ?? consult.employeeId ?? '' : '';
  const title = consult ? t('{{asker}} asked {{employee}}', { asker, employee: answerer }) : t('Consult');
  const breadcrumb = [{ label: t('Consults'), to: list }, { label: consult ? clipText(title, 60) : id }];
  if (!consult) return <div><PageHeader breadcrumb={breadcrumb} title={title} /><RecordPlaceholder record={record} missing={t('Consult not found.')} backTo={list} backLabel={t('Open Consults')} /></div>;

  return (
    <div className="agent-card-tab">
      <PageHeader breadcrumb={breadcrumb} title={title} subtitle={t(CONSULT_STATE_HELP_TEXT[consult.state] ?? '')} />
      {record.problem && <ErrorState message={record.problem} onRetry={() => void record.reload()} />}
      <section className="card" aria-labelledby="consult-question">
        <h3 id="consult-question">{t('Question')}</h3>
        <p className="feedback-text">{consult.questionText}</p>
        {consult.references.length > 0 && <><h4>{t('What it was told to read')}</h4><ul>{consult.references.map((reference) => <li key={reference} className="mono">{reference}</li>)}</ul></>}
      </section>
      <section className="card" aria-labelledby="consult-answer">
        <div className="authority-sections-head"><h3 id="consult-answer">{t('Answer')}</h3>{consult.answerText && <CopyButton text={consult.answerText} title={t('Copy the answer.')} />}</div>
        {consult.answerText ? <p className="feedback-text">{consult.answerText}</p> : <p className="text-dim">{isFinalConsult(consult) ? t('It ended without an answer.') : t('No answer yet.')}</p>}
        {consult.errorText && <p className="alert alert-warning" role="note">{consult.errorText}</p>}
      </section>
      <section className="card" aria-labelledby="consult-facts">
        <h3 id="consult-facts">{t('Details')}</h3>
        <dl className="approval-facts">
          <div><dt>{t('Status')}</dt><dd><StateTag state={consult.state} tone={consult.state === 'Answered' ? 'complete' : undefined} label={CONSULT_STATE_TEXT[consult.state] ?? consult.state} /></dd></div>
          <div><dt>{t('Asked by')}</dt><dd><Actor employeeId={consult.askerEmployeeId} name={consult.askerName} names={names} /></dd></div>
          <div><dt>{t('Answered by')}</dt><dd><Actor employeeId={consult.employeeId} name={consult.employeeName} names={names} /></dd></div>
          <div><dt>{t('Asked')}</dt><dd title={formatDateTime(consult.createdUtc)}>{formatRelativeTime(consult.createdUtc)}</dd></div>
          {consult.completedUtc && <div><dt>{t('Ended')}</dt><dd title={formatDateTime(consult.completedUtc)}>{formatRelativeTime(consult.completedUtc)}</dd></div>}
          {consult.askerMissionId && <div><dt>{t('Mission')}</dt><dd><Link to={`/missions/${encodeURIComponent(consult.askerMissionId)}`}>{t('Open Mission')}</Link></dd></div>}
          {consult.taskId && <div><dt>{t('Task')}</dt><dd><Link to={agentTaskHref(consult.taskId)}>{t('Open the task')}</Link></dd></div>}
          {consult.parentConsultId && <div><dt>{t('Part of')}</dt><dd><Link to={consultHref(consult.parentConsultId)}>{t('The question it came from')}</Link></dd></div>}
          {consult.lineageId && <div><dt>{t('Lineage')}</dt><dd><Link to={lineageHref(consult.lineageId)}>{t('Everything this piece of work caused')}</Link></dd></div>}
        </dl>
      </section>
    </div>
  );
}
