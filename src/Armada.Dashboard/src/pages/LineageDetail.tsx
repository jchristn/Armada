import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, closeLineage, getLineage } from 'armada-ai-client';
import type { LineageDetail as Detail } from 'armada-ai-client/types/models';
import ArtifactsCard from '../components/artifacts/ArtifactsCard';
import ChatLinksCard from '../components/chat/ChatLinksCard';
import LineageFeedbackSections from '../components/lineages/LineageFeedbackSections';
import LineageTimelineChart from '../components/lineages/LineageTimelineChart';
import PlaceFreezeDialog from '../components/freezes/PlaceFreezeDialog';
import EmployeeRef from '../components/employees/EmployeeRef';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import ErrorModal from '../components/shared/ErrorModal';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import StatusBadge from '../components/shared/StatusBadge';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { GUARD_ACTION_TEXT, guardTripText } from '../lib/guards';
import { FREEZES_PATH } from '../lib/freezes';
import { lineageLogsUrl, traceUrl } from '../lib/observability';
import { lineageHref, LINEAGES_PATH, lineageSteps, lineageTitle, ROOT_KIND_TEXT, rootHref, type LineageStep } from '../lib/lineages';
import { useEmployeeNames } from '../lib/useEmployeeNames';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useUserNames } from '../lib/useUserNames';

/** One piece of work from its start to its last mission, oldest step first. */
export default function LineageDetail() {
  const { t, formatDateTime, formatRelativeTime, locale } = useLocale();
  const { id = '' } = useParams();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const { pushToast } = useNotifications();
  const userName = useUserNames();
  const [detail, setDetail] = useState<Detail | null>(null);
  const [problem, setProblem] = useState<'missing' | string | null>(null);
  const [freezing, setFreezing] = useState(false);
  const [closing, setClosing] = useState(false);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    try {
      setDetail(await getLineage(id));
      setProblem(null);
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : apiErrorMessage(err, t('The lineage could not be read.')));
    }
  }, [id, t]);
  useEffect(() => { setDetail(null); void load(); }, [load]);
  useLiveRefresh(['lineage.', 'mission.', 'freeze.'], () => { void load(); });

  const employeeName = useEmployeeNames(detail ? [detail.lineage.rootEmployeeId, ...detail.missions.map((mission) => mission.employeeId)] : []);
  const breadcrumb = [{ label: t('Lineages'), to: LINEAGES_PATH }, { label: id }];
  if (!detail) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={t('Lineage')} />
        {problem === 'missing' ? <EmptyState title={t('Lineage not found.')} actions={<Link className="btn btn-primary" to={LINEAGES_PATH}>{t('Open Lineages')}</Link>}>{t('It does not exist, or you may not see it.')}</EmptyState>
          : problem ? <ErrorState message={problem} onRetry={() => void load()} /> : <LoadingState />}
      </div>
    );
  }

  const { lineage, rootTotals, hold } = detail;
  const mine = lineage.people.some((person) => person.userId === user?.user?.id);
  const canFreeze = lineage.state === 'Open' && (isTenantAdmin || mine);
  const start = rootHref(lineage);
  const trace = traceUrl(lineage.traceParent, lineage.createdUtc, lineage.closedUtc);
  const person = (userId: string | null) => userName(userId) ?? userId ?? '';

  const starters = lineage.people.map((entry) => person(entry.userId)).filter(Boolean).join(', ');
  const rootTitle = t(ROOT_KIND_TEXT[lineage.rootKind] ?? lineage.rootKind) + (starters ? `: ${starters}` : '');

  async function close() {
    setClosing(false);
    try {
      await closeLineage(id);
      pushToast('success', t('The lineage is closed.'));
      void load();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The lineage was not closed.')));
    }
  }

  function describe(step: LineageStep): ReactNode {
    if (step.kind === 'started') return <><strong>{t('Started')}</strong> <span>{t(ROOT_KIND_TEXT[lineage.rootKind] ?? lineage.rootKind)}{lineage.people.length > 0 && `: ${lineage.people.map((entry) => person(entry.userId)).join(', ')}`}</span>{start && <Link to={start}>{t('Open|verb')}</Link>}</>;
    if (step.kind === 'closed') return <><strong>{t('Closed')}</strong>{lineage.closedByUserId && <span>{t('By {{who}}', { who: person(lineage.closedByUserId) })}</span>}</>;
    if (step.kind === 'mission') {
      const { mission } = step;
      return <><strong>{t('Mission')}</strong> <Link to={`/missions/${encodeURIComponent(mission.id)}`}>{mission.title || mission.id}</Link> <StatusBadge status={mission.status} />{mission.employeeId && <EmployeeRef name={employeeName(mission.employeeId) ?? mission.employeeId} id={mission.employeeId} />}</>;
    }
    if (step.kind === 'caused') return <><strong>{t('Started more work')}</strong> <Link to={lineageHref(step.lineage.id)}>{lineageTitle(step.lineage, t)}</Link> <StatusBadge status={step.lineage.state} /></>;
    return <><strong>{t('Stopped by a limit')}</strong> <span>{guardTripText(t, step.event, (value) => value.toLocaleString(locale))} {t(GUARD_ACTION_TEXT[step.event.action] ?? step.event.action)}.</span></>;
  }

  return (
    <div>
      <PageHeader breadcrumb={breadcrumb} title={lineageTitle(lineage, t)} subtitle={t('Everything that one piece of work caused, from its start.')}
        actions={(
          <>
            {canFreeze && <button type="button" className="btn btn-sm btn-danger" onClick={() => setFreezing(true)}>{t('Freeze')}</button>}
            {lineage.state !== 'Closed' && (isTenantAdmin || mine) && <button type="button" className="btn btn-sm" onClick={() => setClosing(true)} title={t('Let nothing new start from this work. What runs now finishes.')}>{t('Close')}</button>}
          </>
        )} />
      {hold && <p className="alert alert-warning" role="note">{t('This work is frozen.')} {hold.reason} <Link to={FREEZES_PATH}>{t('See freezes')}</Link></p>}
      <div className="card lineage-facts">
        <dl className="approval-facts">
          <div><dt>{t('Status')}</dt><dd><StatusBadge status={lineage.state} /></dd></div>
          <div><dt>{t('Started by')}</dt><dd>{start ? <Link to={start}>{rootTitle}</Link> : rootTitle}</dd></div>
          <div><dt>{t('Executive')}</dt><dd><EmployeeRef name={employeeName(lineage.rootEmployeeId) ?? lineage.rootEmployeeId} id={lineage.rootEmployeeId} empty={t('None, a person sent it directly')} /></dd></div>
          <div><dt>{t('Work so far')}</dt><dd>{t('{missions, plural, one {# mission} other {# missions}}, {turns, plural, one {# answer} other {# answers}}, {lineages, plural, one {# lineage} other {# lineages}}', { missions: rootTotals.missions, turns: rootTotals.turns, lineages: rootTotals.lineages })}</dd></div>
          {lineage.causedByLineageId && <div><dt>{t('Caused by')}</dt><dd><Link to={lineageHref(lineage.causedByLineageId)}>{lineage.causedByLineageId}</Link></dd></div>}
          <div><dt>{t('Last activity')}</dt><dd title={formatDateTime(lineage.lastActivityUtc)}>{formatRelativeTime(lineage.lastActivityUtc)}</dd></div>
          <div><dt>{t('Records')}</dt><dd><Link to={`/activity?source=agent-acts&lineage=${encodeURIComponent(lineage.id)}`}>{t('What employees did here')}</Link></dd></div>
          {isAdmin && trace && (
            <div><dt>{t('In Grafana')}</dt><dd><a href={trace} target="_blank" rel="noopener noreferrer">{t('Trace')}</a><span aria-hidden="true"> · </span><a href={lineageLogsUrl(lineage.id, lineage.createdUtc, lineage.closedUtc)} target="_blank" rel="noopener noreferrer">{t('Log lines')}</a></dd></div>
          )}
        </dl>
      </div>
      <ArtifactsCard of={{ lineageId: lineage.id }} />
      <ChatLinksCard lineage={{ id: lineage.id, name: lineageTitle(lineage, t) }} />
      <LineageTimelineChart lineageId={lineage.id} />
      <LineageFeedbackSections detail={detail} people={starters} />
      <h3>{t('Step by step')}</h3>
      <ol className="lineage-timeline">
        {lineageSteps(detail).map((step) => (
          <li key={step.key} className={`is-${step.kind}`}><time dateTime={step.utc} title={formatDateTime(step.utc)}>{formatRelativeTime(step.utc)}</time><div>{describe(step)}</div></li>
        ))}
      </ol>
      {lineage.missionCount > detail.missions.length && <p className="text-dim">{t('Showing {{shown}} of {{total}} missions.', { shown: detail.missions.length, total: lineage.missionCount })}</p>}
      {freezing && <PlaceFreezeDialog scopes={['Lineage']} scopeId={id} name={t('this work')} onClose={() => setFreezing(false)} onPlaced={() => { setFreezing(false); void load(); }} />}
      <ConfirmDialog open={closing} title={t('Close this lineage?')} message={t('Nothing new can start from this work. What runs now finishes.')} confirmLabel={t('Close')} onConfirm={() => void close()} onCancel={() => setClosing(false)} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
