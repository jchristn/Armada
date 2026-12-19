import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, enumerateSecrets, getToolServer, listHarbors, probeToolServer, removeToolServer } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Harbor, Secret, ToolServer } from 'armada-ai-client/types/models';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import ErrorModal from '../components/shared/ErrorModal';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import { EffectBadge, HealthBadge } from '../components/toolServers/ToolServerBadges';
import ToolServerFormDialog from '../components/toolServers/ToolServerFormDialog';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { ADMIRAL_HOST, grantNotes, TOOL_SERVER_TRANSPORT_TEXT, TOOL_SERVERS_PATH } from '../lib/toolServers';
import { useUserNames } from '../lib/useUserNames';
import '../components/toolServers/ToolServers.css';
import '../components/artifacts/Artifacts.css';

/** One tool server: what it is, whether it works, the tools it has and what giving it to an employee means. */
export default function ToolServerDetail() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { id = '' } = useParams();
  const navigate = useNavigate();
  const { isAdmin, isTenantAdmin } = useAuth();
  const { pushToast } = useNotifications();
  const userName = useUserNames();
  const admin = isAdmin || isTenantAdmin;
  const [server, setServer] = useState<ToolServer | null>(null);
  const [harbors, setHarbors] = useState<Harbor[]>([]);
  const [secrets, setSecrets] = useState<Secret[]>([]);
  const [problem, setProblem] = useState<'missing' | string | null>(null);
  const [editing, setEditing] = useState(false);
  const [removing, setRemoving] = useState(false);
  const [testing, setTesting] = useState(false);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    try {
      setServer(await getToolServer(id));
      setProblem(null);
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : apiErrorMessage(err, t('The tool server could not be read.')));
    }
  }, [id, t]);
  useEffect(() => { setServer(null); void load(); }, [load]);
  useEffect(() => {
    listHarbors().then(setHarbors).catch(() => undefined);
    listAll(enumerateSecrets).then((page) => setSecrets(page.objects)).catch(() => undefined);
  }, []);

  const breadcrumb = [{ label: t('Tool Servers'), to: TOOL_SERVERS_PATH }, { label: server?.name ?? id }];
  if (!server) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={t('Tool server')} />
        {problem === 'missing' ? <EmptyState title={t('Tool server not found.')} actions={<Link className="btn btn-primary" to={TOOL_SERVERS_PATH}>{t('Open Tool Servers')}</Link>}>{t('It does not exist, or you may not see it.')}</EmptyState>
          : problem ? <ErrorState message={problem} onRetry={() => void load()} /> : <LoadingState />}
      </div>
    );
  }

  async function test() {
    if (!server) return;
    try {
      setTesting(true);
      const found = await probeToolServer(server.id);
      pushToast(found.health === 'Healthy' ? 'success' : 'warning', found.health === 'Healthy' ? t('{count, plural, one {It works and has # tool.} other {It works and has # tools.}}', { count: found.tools.length }) : found.message);
      await load();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The tool server could not be tested.')));
    } finally {
      setTesting(false);
    }
  }
  async function remove() {
    if (!server) return;
    setRemoving(false);
    try {
      await removeToolServer(server.id);
      pushToast('warning', t('{{name}} is removed.', { name: server.name }));
      navigate(TOOL_SERVERS_PATH);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The tool server could not be removed.')));
    }
  }

  const host = (name: string) => (name === ADMIRAL_HOST ? t('The Admiral\'s machine') : harbors.find((harbor) => harbor.id === name)?.name ?? name);
  const notes = grantNotes(server);
  const references = server.transport === 'Http' ? server.headers : server.environment;
  const tools = [...new Set([...server.probedTools, ...server.allowedTools])].sort();
  return (
    <div>
      <PageHeader breadcrumb={breadcrumb} title={server.name} subtitle={server.description ?? undefined}
        actions={admin && (
          <>
            <button type="button" className="btn btn-primary btn-sm" onClick={() => void test()} disabled={testing} title={t('Start or call it as a run would and list its tools. It takes at most 20 seconds.')}>{testing ? t('Testing...') : t('Test it')}</button>
            <button type="button" className="btn btn-sm" onClick={() => setEditing(true)}>{t('Edit')}</button>
            <button type="button" className="btn btn-sm btn-danger" onClick={() => setRemoving(true)}>{t('Remove')}</button>
          </>
        )} />
      {problem && <ErrorState message={problem} onRetry={() => void load()} />}
      <div className="card artifact-card">
        <dl className="approval-facts">
          <div><dt>{t('What its tools do')}</dt><dd><EffectBadge effectClass={server.effectClass} /></dd></div>
          <div><dt>{t('Last test')}</dt><dd><HealthBadge server={server} /> <span className="text-dim">{server.lastProbeUtc ? <time dateTime={server.lastProbeUtc} title={formatDateTime(server.lastProbeUtc)}>{formatRelativeTime(server.lastProbeUtc)}</time> : ''} {server.health !== 'Healthy' ? server.healthMessage : ''}</span></dd></div>
          <div><dt>{t(TOOL_SERVER_TRANSPORT_TEXT[server.transport] ?? server.transport)}</dt><dd><code>{server.url ?? [server.command, ...server.arguments].filter(Boolean).join(' ')}</code></dd></div>
          <div><dt>{t('Where it may run')}</dt><dd>{server.hosts.map(host).join(', ')}</dd></div>
          {references.length > 0 && <div><dt>{t('From the vault')}</dt><dd>{references.map((entry) => `${entry.name}: ${secrets.find((secret) => secret.id === entry.secret)?.name ?? entry.secret}`).join(', ')}</dd></div>}
          <div><dt>{t('Added by')}</dt><dd>{userName(server.createdByUserId) ?? server.createdByUserId ?? '-'}, {formatDateTime(server.createdUtc)}</dd></div>
        </dl>
      </div>
      <section className="card artifact-card" aria-labelledby="tool-server-tools">
        <h3 id="tool-server-tools">{t('Tools')}</h3>
        {tools.length === 0 ? <p className="text-dim">{t('A test lists the tools it has.')}</p> : (
          <ul className="tool-server-tools" data-i18n-skip="true">{tools.map((tool) => {
            const allowed = server.allowedTools.length === 0 || server.allowedTools.includes(tool);
            return <li key={tool}><span className={`tag${allowed ? '' : ' cancelled'}`} title={allowed ? undefined : t('Runs may not use it.')}>{allowed ? tool : `${tool} (${t('not allowed')})`}</span></li>;
          })}</ul>
        )}
      </section>
      <section className="card artifact-card" aria-labelledby="tool-server-giving">
        <h3 id="tool-server-giving">{t('Giving it to an employee')}</h3>
        {notes.length > 0 ? <ul className="tool-server-notes">{notes.map((note) => <li key={note}>{t(note)}</li>)}</ul> : <p>{t('An employee that has it can use it in every run, a shadow run too.')}</p>}
        <p className="text-dim">{t('Open an employee and choose Definition to give it there.')} <Link to="/organization?tab=employees">{t('Open Employees')}</Link></p>
      </section>
      {editing && <ToolServerFormDialog server={server} onClose={() => setEditing(false)} onSaved={(saved) => { setEditing(false); setServer(saved); pushToast('success', t('{{name}} is saved.', { name: saved.name })); }} />}
      <ConfirmDialog open={removing} title={t('Remove {{name}}?', { name: server.name })} message={t('Every employee that has it loses it. Runs under way keep it until they end.')} confirmLabel={t('Remove')} danger onConfirm={() => void remove()} onCancel={() => setRemoving(false)} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
