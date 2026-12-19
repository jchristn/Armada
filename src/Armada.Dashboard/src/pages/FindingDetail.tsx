import { useCallback, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { getDispute, getFinding } from 'armada-ai-client';
import type { Dispute, FindingDetail as Detail } from 'armada-ai-client/types/models';
import Actor, { useActorNames } from '../components/feedback/Actor';
import DisputeView from '../components/feedback/DisputeView';
import FindingAnswerDialog from '../components/feedback/FindingAnswerDialog';
import FindingCheckDialog from '../components/feedback/FindingCheckDialog';
import { FindingStateTag, wasDisputed } from '../components/feedback/FindingsTable';
import KindMark from '../components/feedback/KindMark';
import RecordPlaceholder from '../components/feedback/RecordPlaceholder';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { feedbackHref, FINDING_ACT_TEXT, FINDING_DISPOSITION_TEXT, FINDING_SEVERITY_TEXT, FINDING_STATE_HELP_TEXT, FINDING_SUBJECT_TEXT, findingCheckText, findingHref, findingPlace, findingTitle, findingUpheldText } from '../lib/feedback';
import { clipText } from '../lib/clipText';
import { lineageHref } from '../lib/lineages';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useRecord } from '../lib/useRecord';

type Open = 'answer' | 'accept' | 'reopen' | null;

/** One finding: what is wrong, what was answered, whether that was accepted, and the dispute over it with its decision. */
export default function FindingDetail() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { id = '' } = useParams();
  const { isTenantAdmin, isAdmin, user } = useAuth();
  const { pushToast } = useNotifications();
  const [open, setOpen] = useState<Open>(null);
  const read = useCallback(async (): Promise<{ detail: Detail; dispute: Dispute | null }> => {
    const detail = await getFinding(id);
    return { detail, dispute: wasDisputed(detail.finding) ? await getDispute(id).catch(() => null) : null };
  }, [id]);
  const record = useRecord(read, t('The finding could not be read.'));
  useLiveRefresh(['finding.', 'dispute.'], () => { void record.reload(); });
  const found = record.value?.detail;
  const names = useActorNames([found?.finding.authorEmployeeId, found?.finding.addresseeEmployeeId, ...(found?.events ?? []).map((event) => event.actorEmployeeId)]);

  const list = feedbackHref('findings');
  const title = found ? clipText(findingTitle(found.finding), 160) : t('Finding');
  const breadcrumb = [{ label: t('Findings'), to: list }, { label: found ? clipText(title, 60) : id }];
  if (!record.value || !found) return <div><PageHeader breadcrumb={breadcrumb} title={title} /><RecordPlaceholder record={record} missing={t('Finding not found.')} backTo={list} backLabel={t('Open Findings')} /></div>;

  const { finding, events } = found;
  const { dispute } = record.value;
  const mine = (userId: string | null) => !!userId && userId === user?.user?.id;
  const mayAct = isAdmin || isTenantAdmin || mine(finding.authorUserId) || mine(finding.addresseeUserId);
  const canAnswer = mayAct && (finding.state === 'Open' || finding.state === 'Reopened');
  const canCheck = mayAct && finding.state === 'Answered';
  const check = findingCheckText(finding);
  const upheld = findingUpheldText(finding);
  const done = (text: string) => { setOpen(null); pushToast('success', text); void record.reload(); };

  return (
    <div className="agent-card-tab">
      <PageHeader breadcrumb={breadcrumb} title={title} subtitle={t(FINDING_STATE_HELP_TEXT[finding.state] ?? '')}
        actions={(
          <>
            {canAnswer && <button type="button" className="btn btn-sm btn-primary" onClick={() => setOpen('answer')}>{t('Answer this finding')}</button>}
            {canCheck && <button type="button" className="btn btn-sm btn-primary" onClick={() => setOpen('accept')}>{t('Accept the answer')}</button>}
            {canCheck && <button type="button" className="btn btn-sm" onClick={() => setOpen('reopen')}>{t('Still wrong')}</button>}
          </>
        )} />
      {record.problem && <ErrorState message={record.problem} onRetry={() => void record.reload()} />}
      <section className="card" aria-labelledby="finding-what">
        <h3 id="finding-what" className="kind-heading"><KindMark kind="finding" signOnly />{t('What is wrong')}</h3>
        {finding.scenario.trim() !== title && <p className="feedback-text">{finding.scenario}</p>}
        {finding.requiredFix && <><h4>{t('What would settle it')}</h4><p className="feedback-text">{finding.requiredFix}</p></>}
        {finding.evidence && <details className="ask-confirm-details"><summary>{t('What it points to')}</summary><pre className="feedback-text is-code">{finding.evidence}</pre></details>}
        <dl className="approval-facts">
          <div><dt>{t('Status')}</dt><dd><FindingStateTag state={finding.state} /> {t(FINDING_SEVERITY_TEXT[finding.severity])}</dd></div>
          <div><dt>{t('About')}</dt><dd>{t(FINDING_SUBJECT_TEXT[finding.subjectKind] ?? finding.subjectKind)}{findingPlace(finding) && <> · <code>{findingPlace(finding)}</code></>}{finding.subjectMissionId && <> · <Link to={`/missions/${encodeURIComponent(finding.subjectMissionId)}`}>{t('Open Mission')}</Link></>}</dd></div>
          <div><dt>{t('Raised by')}</dt><dd><Actor employeeId={finding.authorEmployeeId} name={finding.authorEmployeeName} userId={finding.authorUserId} names={names} />, <span title={formatDateTime(finding.createdUtc)}>{formatRelativeTime(finding.createdUtc)}</span></dd></div>
          <div><dt>{t('Addressed to')}</dt><dd><Actor employeeId={finding.addresseeEmployeeId} name={finding.addresseeEmployeeName} userId={finding.addresseeUserId} names={names} /></dd></div>
          {finding.lineageId && <div><dt>{t('Part of')}</dt><dd><Link to={lineageHref(finding.lineageId)}>{t('Everything this piece of work caused')}</Link></dd></div>}
        </dl>
      </section>
      {finding.disposition && (
        <section className="card" aria-labelledby="finding-answer">
          <h3 id="finding-answer">{t('What was done about it')}</h3>
          <dl className="approval-facts">
            <div><dt>{t('Answer')}</dt><dd><strong>{t(FINDING_DISPOSITION_TEXT[finding.disposition])}</strong></dd></div>
            {finding.dispositionReason && <div><dt>{t('Why')}</dt><dd className="feedback-text">{finding.dispositionReason}</dd></div>}
            {finding.commitHash && <div><dt>{t('Commit that fixes it')}</dt><dd className="mono">{finding.commitHash}</dd></div>}
            {finding.deferredObjectiveId && <div><dt>{t('Kept for later')}</dt><dd><Link to={`/objectives/${encodeURIComponent(finding.deferredObjectiveId)}`}>{t('Open the objective')}</Link></dd></div>}
            {finding.duplicateOfFindingId && <div><dt>{t('Says the same')}</dt><dd><Link to={findingHref(finding.duplicateOfFindingId)}>{t('Open the other finding')}</Link></dd></div>}
            {finding.amendmentMissionId && <div><dt>{t('Plan change')}</dt><dd><Link to={`/missions/${encodeURIComponent(finding.amendmentMissionId)}`}>{t('Open Mission')}</Link></dd></div>}
            <div><dt>{t('Check')}</dt><dd>{check ? t(check) : t('Not yet')}</dd></div>
            {finding.verificationEvidence && <div><dt>{t('What was checked')}</dt><dd className="feedback-text">{finding.verificationEvidence}</dd></div>}
            {upheld && <div><dt>{t('In the end')}</dt><dd>{t(upheld)}</dd></div>}
          </dl>
        </section>
      )}
      {dispute && (
        <section className="card" aria-labelledby="finding-dispute">
          <h3 id="finding-dispute" className="kind-heading"><KindMark kind="dispute" signOnly />{t('The two sides')}</h3>
          <DisputeView dispute={dispute} onDecided={() => done(t('Your decision is sent to both.'))} />
        </section>
      )}
      <section aria-labelledby="finding-history">
        <h3 id="finding-history">{t('History')}</h3>
        <ol className="lineage-timeline">
          {events.map((event) => (
            <li key={event.id}>
              <time dateTime={event.createdUtc} title={formatDateTime(event.createdUtc)}>{formatRelativeTime(event.createdUtc)}</time>
              <div>
                <strong>{t(FINDING_ACT_TEXT[event.act] ?? event.act)}</strong>
                {event.act === 'Disposed' && event.disposition && <span>{t(FINDING_DISPOSITION_TEXT[event.disposition])}</span>}
                {(event.actorEmployeeId || event.actorUserId) && <Actor employeeId={event.actorEmployeeId} userId={event.actorUserId} names={names} />}
                {event.missionId && <Link to={`/missions/${encodeURIComponent(event.missionId)}`}>{t('Mission')}</Link>}
                {event.text && <p className="feedback-text" style={{ flexBasis: '100%' }}>{event.text}</p>}
              </div>
            </li>
          ))}
        </ol>
      </section>
      {open === 'answer' && <FindingAnswerDialog finding={finding} onClose={() => setOpen(null)} onAnswered={() => done(t('The answer is saved.'))} />}
      {(open === 'accept' || open === 'reopen') && <FindingCheckDialog finding={finding} accept={open === 'accept'} onClose={() => setOpen(null)} onChecked={() => done(open === 'accept' ? t('The finding is settled.') : t('It is sent back.'))} />}
    </div>
  );
}
