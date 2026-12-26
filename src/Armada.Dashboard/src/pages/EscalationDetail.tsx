import { useCallback, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { apiErrorMessage, getEscalation, passUpEscalation } from 'armada-ai-client';
import Actor, { useActorNames } from '../components/feedback/Actor';
import EscalationAnswerForm from '../components/feedback/EscalationAnswerForm';
import KindMark from '../components/feedback/KindMark';
import RecordPlaceholder from '../components/feedback/RecordPlaceholder';
import StateTag from '../components/feedback/StateTag';
import DialogShell from '../components/shared/DialogShell';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { ESCALATION_LEVEL_TEXT, ESCALATION_SEVERITY_TEXT, ESCALATION_STATE_TEXT, ESCALATION_STEP_TEXT, escalationAnswerText, feedbackHref } from '../lib/feedback';
import { clipText } from '../lib/clipText';
import { lineageHref } from '../lib/lineages';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useRecord } from '../lib/useRecord';

/** One question that an employee passed up: what it asks, its options, the answer and every level it went through. */
export default function EscalationDetail() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { id = '' } = useParams();
  const { pushToast } = useNotifications();
  const [passing, setPassing] = useState(false);
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const read = useCallback(() => getEscalation(id), [id]);
  const record = useRecord(read, t('The question could not be read.'));
  useLiveRefresh(['escalation.'], () => { void record.reload(); });
  const names = useActorNames([record.value?.escalation.employeeId, record.value?.escalation.holderEmployeeId, record.value?.escalation.answeredByEmployeeId, ...(record.value?.steps ?? []).flatMap((step) => [step.byEmployeeId, step.toEmployeeId])]);

  const list = feedbackHref('escalations');
  const title = record.value?.escalation.question ?? t('Question');
  const breadcrumb = [{ label: t('Escalations'), to: list }, { label: record.value ? clipText(title, 60) : id }];
  if (!record.value) return <div><PageHeader breadcrumb={breadcrumb} title={title} /><RecordPlaceholder record={record} missing={t('Question not found.')} backTo={list} backLabel={t('Open Escalations')} /></div>;

  const { escalation, steps } = record.value;
  const open = escalation.state === 'Open';

  async function passUp() {
    setBusy(true);
    setError('');
    try {
      await passUpEscalation(id, { reason: reason.trim() });
      setPassing(false);
      pushToast('success', t('The question went one level up.'));
      void record.reload();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The question was not passed up.')));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="agent-card-tab">
      <PageHeader breadcrumb={breadcrumb} title={title} subtitle={open ? (escalation.blocking ? t('The work stands still until it is answered.') : t('The work goes on meanwhile.')) : undefined}
        actions={open && escalation.holderEmployeeId && <button type="button" className="btn btn-sm" onClick={() => { setError(''); setReason(''); setPassing(true); }} title={t('Let the next level answer instead of the one that holds it now.')}>{t('Pass it up')}</button>} />
      {record.problem && <ErrorState message={record.problem} onRetry={() => void record.reload()} />}
      <section className="card" aria-labelledby="escalation-what">
        <h3 id="escalation-what" className="kind-heading"><KindMark kind="escalation" signOnly />{open ? t('What it needs to know') : t('What it asked')}</h3>
        {escalation.context && <p className="feedback-text">{escalation.context}</p>}
        <dl className="approval-facts">
          <div><dt>{t('Status')}</dt><dd><StateTag state={escalation.state} label={ESCALATION_STATE_TEXT[escalation.state]} /></dd></div>
          <div><dt>{t('Asked by')}</dt><dd><Actor employeeId={escalation.employeeId} names={names} />, <span title={formatDateTime(escalation.createdUtc)}>{formatRelativeTime(escalation.createdUtc)}</span></dd></div>
          {open && <div><dt>{t('Who answers')}</dt><dd><Actor employeeId={escalation.holderEmployeeId} names={names} empty={t(ESCALATION_LEVEL_TEXT[escalation.level])} /></dd></div>}
          <div><dt>{t('How urgent')}</dt><dd>{t(ESCALATION_SEVERITY_TEXT[escalation.severity])}</dd></div>
          {escalation.missionId && <div><dt>{t('Mission')}</dt><dd><Link to={`/missions/${encodeURIComponent(escalation.missionId)}`}>{t('Open Mission')}</Link></dd></div>}
          {escalation.lineageId && <div><dt>{t('Part of')}</dt><dd><Link to={lineageHref(escalation.lineageId)}>{t('Everything this piece of work caused')}</Link></dd></div>}
        </dl>
        {!open && escalation.options.length > 0 && (
          <ol aria-label={t('The answers it could choose from')}>
            {escalation.options.map((option, index) => <li key={index}><strong>{option.label}</strong>{escalation.recommendation === index + 1 && ` (${t('Recommended')})`}{escalation.answerOption === index + 1 && ` (${t('Chosen')})`}{option.detail && <div className="text-dim">{option.detail}</div>}</li>)}
          </ol>
        )}
      </section>
      {open ? (
        <section className="card" aria-labelledby="escalation-answer">
          <h3 id="escalation-answer">{t('Answer')}</h3>
          {escalation.holderEmployeeId && <p className="text-dim">{t('It waits for')} <Actor employeeId={escalation.holderEmployeeId} names={names} />. {t('You can answer first.')}</p>}
          <EscalationAnswerForm escalation={escalation} onAnswered={() => { pushToast('success', t('The answer is saved.')); void record.reload(); }} />
        </section>
      ) : escalation.state === 'Answered' && (
        <section className="card" aria-labelledby="escalation-answer">
          <h3 id="escalation-answer">{t('Answer')}</h3>
          <p className="feedback-text">{escalationAnswerText(escalation)}</p>
          <p className="text-dim">{t('Answered by')} <Actor employeeId={escalation.answeredByEmployeeId} userId={escalation.answeredByUserId} names={names} />{escalation.answeredUtc && `, ${formatDateTime(escalation.answeredUtc)}`}</p>
        </section>
      )}
      <section aria-labelledby="escalation-history">
        <h3 id="escalation-history">{t('History')}</h3>
        <ol className="lineage-timeline">
          {steps.map((step) => (
            <li key={step.id}>
              <time dateTime={step.createdUtc} title={formatDateTime(step.createdUtc)}>{formatRelativeTime(step.createdUtc)}</time>
              <div>
                <strong>{t(ESCALATION_STEP_TEXT[step.step] ?? step.step)}</strong>
                {(step.byEmployeeId || step.byUserId) && <Actor employeeId={step.byEmployeeId} userId={step.byUserId} names={names} />}
                {step.toEmployeeId && <><span aria-hidden="true" className="rtl-flip">→</span><span className="sr-only">{t('to')}</span><Actor employeeId={step.toEmployeeId} names={names} /></>}
                {step.text && <p className="feedback-text" style={{ flexBasis: '100%' }}>{step.text}</p>}
              </div>
            </li>
          ))}
        </ol>
      </section>
      <DialogShell open={passing} title={t('Pass it up')} subtitle={t('The next level answers instead.')} onClose={() => { if (!busy) setPassing(false); }} dismissible={!busy}
        footer={(
          <>
            <button type="button" className="btn" onClick={() => setPassing(false)} disabled={busy}>{t('Cancel')}</button>
            <button type="button" className="btn btn-primary" onClick={() => void passUp()} disabled={busy || !reason.trim()}>{busy ? t('Sending...') : t('Pass it up')}</button>
          </>
        )}>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        <div className="form-group"><label htmlFor="escalation-pass-reason">{t('Why')}</label><textarea id="escalation-pass-reason" rows={3} value={reason} maxLength={8000} onChange={(event) => setReason(event.target.value)} /></div>
      </DialogShell>
    </div>
  );
}
