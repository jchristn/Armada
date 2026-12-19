import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { enumerateConversations, enumerateFreezes, enumerateLineages, getEmployeeDesk, getInbox, getObjective, getOrganizationSubtree } from 'armada-ai-client';
import type { Desk as ServerDesk, Employee, Freeze, InboxItem, Objective, OrganizationTreeNode, WakeOutcome } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { executivePath } from '../../lib/askNavigation';
import { canRelease, FREEZE_SCOPE_TEXT, FREEZES_PATH } from '../../lib/freezes';
import { healthReasonText, reportHref } from '../../lib/reports';
import { WAKE_OUTCOME_NAME, WAKE_OUTCOME_TEXT, wakeHref } from '../../lib/standingOrders';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import PendingApprovals, { isCardItem } from '../approvals/PendingApprovals';
import ChatLinksCard from '../chat/ChatLinksCard';
import EmployeeRef from '../employees/EmployeeRef';
import PlaceFreezeDialog from '../freezes/PlaceFreezeDialog';
import ReleaseFreezeDialog from '../freezes/ReleaseFreezeDialog';
import ReportHealth from '../reports/ReportHealth';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import StatusBadge from '../shared/StatusBadge';

const OBJECTIVE_LIMIT = 10;
const TEAM_LIMIT = 15;

function everybody(node: OrganizationTreeNode): Employee[] {
  return [node.employee, ...node.reports.flatMap(everybody)];
}

/** The objectives that the conversations and the open work of an executive are about, newest first. */
async function readObjectives(executiveId: string): Promise<Objective[]> {
  const [conversations, lineages] = await Promise.all([
    enumerateConversations({ employeeId: executiveId, maxResults: 100 }),
    enumerateLineages({ rootEmployeeId: executiveId, rootKind: 'Objective', maxResults: 100 }),
  ]);
  const ids = [...new Set([...conversations.objects.map((row) => row.objectiveId), ...lineages.objects.map((row) => row.rootReference)].filter((id): id is string => !!id))];
  const read = await Promise.all(ids.slice(0, OBJECTIVE_LIMIT).map((id) => getObjective(id).catch(() => null)));
  return read.filter((objective): objective is Objective => !!objective);
}

interface Desk {
  requests: InboxItem[];
  freezes: Freeze[];
  objectives: Objective[];
  team: Employee[];
  /** The desk the server builds for the executive itself; null when the viewer may not read it. */
  own: ServerDesk | null;
}

function Panel({ title, action, children }: { title: string; action?: ReactNode; children: ReactNode }) {
  return <section className="card"><div className="authority-sections-head"><h3>{title}</h3>{action}</div>{children}</section>;
}

/** An executive's desk: what waits for an answer, whether its work is frozen, its objectives and its team. */
export default function ExecutiveDesk({ executive }: { executive: Employee }) {
  const { t, formatRelativeTime } = useLocale();
  const viewer = useAuth();
  const { pushToast } = useNotifications();
  const [desk, setDesk] = useState<Desk | null>(null);
  const [failed, setFailed] = useState(false);
  const [placing, setPlacing] = useState(false);
  const [releasing, setReleasing] = useState<Freeze | null>(null);

  const load = useCallback(async () => {
    try {
      const [inbox, freezes, objectives, tree, own] = await Promise.all([
        getInbox(), enumerateFreezes({ status: 'Active', maxResults: 100 }), readObjectives(executive.id), getOrganizationSubtree(executive.id), getEmployeeDesk(executive.id).catch(() => null),
      ]);
      const team = everybody(tree);
      const ids = new Set(team.map((employee) => employee.id));
      setDesk({
        requests: inbox.filter((item) => isCardItem(item) && item.executiveId === executive.id),
        freezes: freezes.objects.filter((freeze) => freeze.scope === 'Tenant' || freeze.scope === 'Server' || (!!freeze.scopeId && ids.has(freeze.scopeId))),
        objectives,
        team: team.slice(1),
        own,
      });
      setFailed(false);
    } catch {
      setFailed(true);
    }
  }, [executive.id]);
  useEffect(() => { setDesk(null); void load(); }, [load]);
  useLiveRefresh(['proposal.', 'cli_permission.', 'freeze.', 'employee.', 'wake.', 'report.'], () => { void load(); });

  const names = useMemo(() => new Map([executive, ...(desk?.team ?? [])].map((employee) => [employee.id, employee.name])), [executive, desk]);
  if (!desk) return failed ? <ErrorState message={t('The desk could not be read.')} onRetry={() => void load()} /> : <LoadingState />;
  const canFreeze = viewer.isTenantAdmin || executive.ownerUserId === viewer.user?.user?.id;

  return (
    <div className="executive-desk">
      {failed && <ErrorState message={t('The desk could not be read.')} onRetry={() => void load()} />}
      <Panel title={`${t('Waiting for an answer')} (${desk.requests.length})`}>
        {desk.requests.length > 0 ? <PendingApprovals items={desk.requests} onChanged={() => void load()} /> : <p className="text-dim">{t('Nothing waits for you here.')}</p>}
      </Panel>
      {desk.own && (
        <Panel title={t('How it goes')} action={<ReportHealth health={desk.own.health} />}>
          <ul>{desk.own.healthReasons.map((reason, index) => <li key={index}>{healthReasonText(t, reason)}</li>)}</ul>
          <p>{desk.own.lastBrief ? <>{t('Latest brief')}: <Link to={reportHref({ id: desk.own.lastBrief.id, employeeId: executive.id })}>{desk.own.lastBrief.text}</Link> <span className="text-dim">{formatRelativeTime(desk.own.lastBrief.utc)}</span></> : <span className="text-dim">{t('No brief yet')}</span>}</p>
        </Panel>
      )}
      {desk.own && (
        <Panel title={t('Recent wakes')} action={<Link className="btn btn-sm" to={executivePath(executive.id, 'orders')}>{t('Open Standing Orders')}</Link>}>
          {desk.own.wakes.length === 0 ? <p className="text-dim">{t('No wakes yet')}</p> : (
            <ul className="executive-rows">
              {desk.own.wakes.map((wake) => <li key={wake.id} className={wake.state === 'Quiet' ? 'is-quiet-row' : undefined}><span><Link to={wakeHref(wake.id)}>{formatRelativeTime(wake.utc)}</Link>{wake.text && ` ${wake.text}`}</span>{wake.state && <StatusBadge status={wake.state} text={WAKE_OUTCOME_NAME[wake.state as WakeOutcome]} title={t(WAKE_OUTCOME_TEXT[wake.state as WakeOutcome] ?? '')} />}</li>)}
            </ul>
          )}
        </Panel>
      )}
      <Panel title={t('Freezes')} action={canFreeze && <button type="button" className="btn btn-sm" onClick={() => setPlacing(true)} title={t('Hold its work back until a person releases it.')}>{t('Freeze')}</button>}>
        {desk.freezes.length === 0 ? <p className="text-dim">{t('Not frozen. Its work goes on.')}</p> : (
          <ul className="executive-rows">
            {desk.freezes.map((freeze) => (
              <li key={freeze.id}>
                <span><strong>{t(FREEZE_SCOPE_TEXT[freeze.scope])}</strong>{freeze.scopeId && ` (${names.get(freeze.scopeId) ?? freeze.scopeId})`}: {freeze.reason}</span>
                {canRelease(freeze, viewer) && <button type="button" className="btn btn-sm" onClick={() => setReleasing(freeze)}>{t('Release Freeze')}</button>}
              </li>
            ))}
          </ul>
        )}
        {desk.freezes.length > 0 && <Link to={FREEZES_PATH}>{t('See freezes')}</Link>}
      </Panel>
      <Panel title={t('Objectives')}>
        {desk.objectives.length === 0 ? <p className="text-dim">{t('None yet. Open a conversation about an objective, and it appears here.')} <Link to={executivePath(executive.id)}>{t('Open Conversations')}</Link></p> : (
          <ul className="executive-rows">{desk.objectives.map((objective) => <li key={objective.id}><Link to={`/objectives/${encodeURIComponent(objective.id)}`}>{objective.title}</Link><StatusBadge status={objective.status} /></li>)}</ul>
        )}
      </Panel>
      <Panel title={`${t('Team')} (${desk.team.length})`} action={<Link className="btn btn-sm" to={`/organization?tab=chart&employee=${encodeURIComponent(executive.id)}`}>{t('Open Org Chart')}</Link>}>
        {desk.team.length === 0 ? <p className="text-dim">{t('Nobody reports to it yet.')}</p> : (
          <ul className="executive-rows">{desk.team.slice(0, TEAM_LIMIT).map((employee) => <li key={employee.id}><EmployeeRef name={employee.name} id={employee.id} /><StatusBadge status={employee.status} /></li>)}</ul>
        )}
        {desk.team.length > TEAM_LIMIT && <p className="text-dim">{t('and {{count}} more', { count: desk.team.length - TEAM_LIMIT })}</p>}
      </Panel>
      <ChatLinksCard employee={executive} />
      {placing && <PlaceFreezeDialog scopes={['Subtree', 'Employee']} scopeId={executive.id} name={executive.name} onClose={() => setPlacing(false)} onPlaced={() => { setPlacing(false); pushToast('warning', t('Work is frozen.')); void load(); }} />}
      {releasing && <ReleaseFreezeDialog freeze={releasing} onClose={() => setReleasing(null)} onReleased={() => { setReleasing(null); void load(); }} />}
    </div>
  );
}
