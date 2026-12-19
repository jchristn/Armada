import { useCallback, useEffect, useState } from 'react';
import { Link, Navigate, useLocation, useNavigate, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, enumerateExecutives, getEmployee, getExecutive } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee } from 'armada-ai-client/types/models';
import ExecutiveDesk from '../components/executives/ExecutiveDesk';
import StandingOrdersPanel from '../components/orders/StandingOrdersPanel';
import ReportsPanel from '../components/reports/ReportsPanel';
import ExecutiveMembers from '../components/executives/ExecutiveMembers';
import { useDashboardBreadcrumbs } from '../components/shared/BreadcrumbContext';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { conversationPath, executivePath, EXECUTIVES_PATH, type ExecutiveTab } from '../lib/askNavigation';
import { employeeHref, employeeLabel } from '../lib/employees';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import AskArmada from './AskArmada';

/** The executive the person opened last, by user, so that one person never lands in another's office in a shared browser. */
const LAST_EXECUTIVE_STORAGE_KEY = 'armada_last_executive';

const TABS: readonly { key: ExecutiveTab; label: string; tooltip: string }[] = [
  { key: 'conversations', label: 'Conversations', tooltip: 'Talk to this executive, and read what you talked about.' },
  { key: 'desk', label: 'Desk', tooltip: 'What it asks you, what it works on, its team and whether its work is frozen.' },
  { key: 'orders', label: 'Standing Orders', tooltip: 'The duties it keeps without being asked, and what else can wake it.' },
  { key: 'reports', label: 'Reports', tooltip: 'Its briefs to you, and the reports of its team.' },
  { key: 'members', label: 'Members', tooltip: 'Who may talk to it, and who may answer its requests.' },
];

function readLast(userId: string): string {
  try { return localStorage.getItem(`${LAST_EXECUTIVE_STORAGE_KEY}:${userId}`) ?? ''; } catch { return ''; }
}

function writeLast(userId: string, executiveId: string) {
  try { localStorage.setItem(`${LAST_EXECUTIVE_STORAGE_KEY}:${userId}`, executiveId); } catch { /* storage unavailable */ }
}

/**
 * The executives: the agents a person talks to. One element serves /executives, /executives/{id} and /conversations/{id},
 * so a conversation stays on screen while its address changes.
 */
export default function Executives() {
  const { t } = useLocale();
  const { user } = useAuth();
  const userId = user?.user?.id ?? '';
  const navigate = useNavigate();
  const location = useLocation();
  const { executiveId: routeExecutiveId, conversationId } = useParams();
  const [executives, setExecutives] = useState<Employee[] | null>(null);
  const [error, setError] = useState('');
  // The executive of the open conversation, which its address does not name.
  const [talkingTo, setTalkingTo] = useState<string | null>(null);
  // An executive the list does not hold, such as a retired one.
  const [other, setOther] = useState<Employee | null>(null);
  const [missing, setMissing] = useState(false);
  const [otherError, setOtherError] = useState('');
  const [attempt, setAttempt] = useState(0);
  // The open conversation could not be read, so it names no executive: the list is the one of the usual executive.
  const [unknown, setUnknown] = useState(false);

  const load = useCallback(async () => {
    try {
      const page = await listAll(enumerateExecutives, { excludeRetired: true });
      setExecutives([...page.objects].sort((a, b) => Number(b.isBuiltIn) - Number(a.isBuiltIn) || a.name.localeCompare(b.name)));
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The executives could not be read.')));
    }
  }, [t]);
  useEffect(() => { void load(); }, [load]);
  useLiveRefresh(['employee.'], () => { void load(); });

  const usual = executives?.find((candidate) => candidate.id === readLast(userId)) ?? executives?.[0] ?? null;
  const executiveId = routeExecutiveId ?? talkingTo ?? (unknown ? usual?.id ?? null : null);
  useEffect(() => {
    if (routeExecutiveId) setTalkingTo(routeExecutiveId);
  }, [routeExecutiveId]);
  useEffect(() => {
    if (executiveId && userId) writeLast(userId, executiveId);
  }, [executiveId, userId]);

  const listed = executives?.find((candidate) => candidate.id === executiveId) ?? null;
  const executive = listed ?? (other?.id === executiveId ? other : null);
  const unlisted = executives !== null && !!executiveId && !listed;
  useEffect(() => {
    setMissing(false);
    setOtherError('');
    if (!unlisted || !executiveId) return undefined;
    let active = true;
    getExecutive(executiveId).then((found) => { if (active) setOther(found); }).catch((err: unknown) => {
      if (!active) return;
      if (!(err instanceof ApiError && (err.status === 404 || err.status === 403))) { setOtherError(apiErrorMessage(err, t('Failed to load employee.'))); return; }
      // A conversation can be with any employee (Talk on its page), which has no office of its own.
      if (conversationId) getEmployee(executiveId).then((found) => { if (active) setOther(found); }).catch(() => { if (active) setMissing(true); });
      else setMissing(true);
    });
    return () => { active = false; };
  }, [unlisted, executiveId, conversationId, attempt, t]);

  const requested = new URLSearchParams(location.search).get('tab');
  const tab: ExecutiveTab = conversationId ? 'conversations' : TABS.find((entry) => entry.key === requested)?.key ?? 'conversations';
  useDashboardBreadcrumbs(executive ? [
    { label: t('Executives'), to: EXECUTIVES_PATH },
    { label: executive.name, to: conversationId || tab !== 'conversations' ? executivePath(executive.id) : undefined },
    ...(tab === 'conversations' ? [] : [{ label: t(TABS.find((entry) => entry.key === tab)!.label) }]),
  ] : undefined);

  if (!executiveId && !conversationId) {
    if (error) return <ErrorState message={error} onRetry={() => void load()} />;
    if (!executives) return <LoadingState />;
    // The query and the state go along: they can carry the text of a first message.
    if (usual) return <Navigate to={executivePath(usual.id) + location.search} state={location.state} replace />;
    return <EmptyState title={t('No executives yet')} actions={<Link className="btn btn-primary" to="/executives/new">{t('New executive')}</Link>}>{t('An executive is an agent you talk to. It answers, plans and sends out work for you.')}</EmptyState>;
  }
  if (!routeExecutiveId && !conversationId && executiveId) return <Navigate to={executivePath(executiveId) + location.search} state={location.state} replace />;
  if (missing && routeExecutiveId) return <EmptyState title={t('Executive not found.')} actions={<button type="button" className="btn btn-primary" onClick={() => { setTalkingTo(null); writeLast(userId, ''); navigate(EXECUTIVES_PATH); }}>{t('Open Executives')}</button>}>{t('It does not exist, or you may not see it.')}</EmptyState>;
  // Without the executive a tab has nothing to show. What went wrong stands above, with its retry.
  const waiting = error || otherError ? null : <LoadingState />;

  return (
    <>
      <header className="executive-bar">
        <label>
          <span className="sr-only">{t('Executive')}</span>
          <select className="executive-switch" value={executiveId ?? ''} title={t('Choose whom you talk to.')} onChange={(e) => { if (e.target.value) navigate(executivePath(e.target.value, tab)); }}>
            {!executive && <option value={executiveId ?? ''}>{executives && !executiveId ? t('Choose whom you talk to.') : error || otherError ? t('Unknown') : t('Loading...')}</option>}
            {executive && !listed && <option value={executive.id} data-i18n-skip>{executive.name}</option>}
            {executives?.map((candidate) => <option key={candidate.id} value={candidate.id} data-i18n-skip>{employeeLabel(candidate)}</option>)}
          </select>
        </label>
        <nav className="executive-tabs" aria-label={t('Executive sections')}>
          {TABS.map((entry) => (
            <Link key={entry.key} className={`page-tab${entry.key === tab ? ' active' : ''}`} aria-current={entry.key === tab ? 'page' : undefined} title={t(entry.tooltip)}
              to={entry.key === 'conversations' && conversationId ? conversationPath(conversationId) : executiveId ? executivePath(executiveId, entry.key) : EXECUTIVES_PATH}>{t(entry.label)}</Link>
          ))}
        </nav>
        <span className="executive-bar-links">
          {executive && <Link className="btn btn-sm" to={employeeHref(executive.id)} title={t('Its instructions, permissions and history.')}>{t('Open employee page')}</Link>}
          <Link className="btn btn-sm" to="/executives/new" title={t('Create an agent you talk to, and choose what it may do without asking.')}>+ {t('Executive')}</Link>
        </span>
      </header>
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      {!error && otherError && <ErrorState message={otherError} onRetry={() => setAttempt((count) => count + 1)} />}
      {tab === 'conversations' && <AskArmada executiveId={executiveId} executiveName={executive?.name ?? null} onExecutive={setTalkingTo} onUnknownExecutive={() => setUnknown(true)} />}
      {tab === 'desk' && (executive ? <ExecutiveDesk key={executive.id} executive={executive} /> : waiting)}
      {tab === 'orders' && (executive ? <StandingOrdersPanel key={executive.id} employee={executive} /> : waiting)}
      {tab === 'reports' && (executive ? <ReportsPanel key={executive.id} executive={executive} /> : waiting)}
      {tab === 'members' && (executive ? <ExecutiveMembers key={executive.id} executive={executive} /> : waiting)}
    </>
  );
}
