import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, enumerateEmployees, getPeer, removePeer, updatePeer } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { A2APeer, Employee } from 'armada-ai-client/types/models';
import PeerFormDialog from '../components/a2a/PeerFormDialog';
import PeerScopeText from '../components/a2a/PeerScopeText';
import DutyBadges from '../components/employees/DutyBadges';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import ErrorModal from '../components/shared/ErrorModal';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import StatusBadge from '../components/shared/StatusBadge';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { PEER_STATE_TEXT, PEERS_PATH } from '../lib/peers';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useUserNames } from '../lib/useUserNames';

/** One peer: whom it can send tasks to now, its limits, its credential, and the ways to hold it back. */
export default function PeerDetail() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { id = '' } = useParams();
  const { isAdmin, isTenantAdmin } = useAuth();
  const { pushToast } = useNotifications();
  const userName = useUserNames();
  const [peer, setPeer] = useState<A2APeer | null>(null);
  const [employees, setEmployees] = useState<Employee[] | null>(null);
  const [employeesError, setEmployeesError] = useState('');
  const [problem, setProblem] = useState<'missing' | string | null>(null);
  const [editing, setEditing] = useState(false);
  const [asking, setAsking] = useState<'suspend' | 'remove' | null>(null);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    try {
      setPeer(await getPeer(id));
      setProblem(null);
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : apiErrorMessage(err, t('The peer could not be read.')));
    }
    listAll(enumerateEmployees, { excludeRetired: true }).then((page) => { setEmployees(page.objects); setEmployeesError(''); })
      .catch((err: unknown) => setEmployeesError(apiErrorMessage(err, t('The employees could not be read.'))));
  }, [id, t]);
  useEffect(() => { setPeer(null); void load(); }, [load]);
  useLiveRefresh(['peer.', 'employee.'], () => void load());

  const breadcrumb = [{ label: t('Peers'), to: PEERS_PATH }, { label: peer?.name ?? id }];
  if (!peer) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={t('Peer')} />
        {problem === 'missing' ? <EmptyState title={t('Peer not found.')} actions={<Link className="btn btn-primary" to={PEERS_PATH}>{t('Open Peers')}</Link>}>{t('It does not exist, or you may not see it.')}</EmptyState>
          : problem ? <ErrorState message={problem} onRetry={() => void load()} /> : <LoadingState />}
      </div>
    );
  }

  const canChange = (isAdmin || isTenantAdmin) && peer.state !== 'Removed';
  async function run(act: () => Promise<A2APeer>, done: string) {
    setAsking(null);
    try {
      setPeer(await act());
      pushToast('success', done);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The peer could not be saved.')));
    }
  }

  return (
    <div className="agent-card-tab">
      <PageHeader breadcrumb={breadcrumb} title={peer.name} subtitle={peer.description ?? undefined}
        actions={canChange && (
          <>
            <button type="button" className="btn btn-primary btn-sm" onClick={() => setEditing(true)}>{t('Edit')}</button>
            {peer.state === 'Active'
              ? <button type="button" className="btn btn-sm" onClick={() => setAsking('suspend')}>{t('Suspend')}</button>
              : <button type="button" className="btn btn-sm" onClick={() => void run(() => updatePeer(peer.id, { state: 'Active' }), t('{{name}} may send tasks again.', { name: peer.name }))}>{t('Let it send tasks again')}</button>}
            <button type="button" className="btn btn-sm btn-danger" onClick={() => setAsking('remove')}>{t('Remove')}</button>
          </>
        )} />
      {problem && <ErrorState message={problem} onRetry={() => void load()} />}
      <div className="card">
        <dl className="approval-facts">
          <div><dt>{t('Status')}</dt><dd><StatusBadge status={peer.state} title={t(PEER_STATE_TEXT[peer.state] ?? '')} /> <span className="text-dim">{t(PEER_STATE_TEXT[peer.state] ?? '')}</span></dd></div>
          <div><dt>{t('Limits')}</dt><dd>{t('{{hour}} an hour, {{day}} a day, {{once}} at once', { hour: peer.tasksPerHour, day: peer.tasksPerDay, once: peer.tasksAtOnce })}</dd></div>
          <div><dt>{t('Credential')}</dt><dd><code>{peer.credentialPreview ?? '-'}</code></dd></div>
          <div><dt>{t('Last seen')}</dt><dd title={formatDateTime(peer.lastSeenUtc)}>{peer.lastSeenUtc ? formatRelativeTime(peer.lastSeenUtc) : t('Never')}</dd></div>
          <div><dt>{t('Added by')}</dt><dd>{userName(peer.createdByUserId) ?? peer.createdByUserId ?? '-'}, {formatDateTime(peer.createdUtc)}</dd></div>
        </dl>
      </div>
      <section className="card" aria-labelledby="peer-reach">
        <h3 id="peer-reach">{t('Who it can reach')}</h3>
        {peer.state !== 'Active' ? <p>{t(PEER_STATE_TEXT[peer.state] ?? '')}</p> : employees === null ? (employeesError ? <ErrorState message={employeesError} onRetry={() => void load()} /> : <LoadingState />) : <PeerScopeText scope={peer} employees={employees} />}
        {peer.state === 'Active' && peer.duties.length > 0 && <p>{t('It also reaches every employee you expose later that has one of these duties:')} <DutyBadges duties={peer.duties} /></p>}
      </section>
      {editing && <PeerFormDialog peer={peer} employees={employees ?? []} onClose={() => setEditing(false)} onSaved={(saved) => { setEditing(false); setPeer(saved); pushToast('success', t('{{name}} is saved.', { name: saved.name })); }} />}
      <ConfirmDialog open={asking === 'suspend'} title={t('Suspend {{name}}?', { name: peer.name })} message={t('It can send no tasks until you let it again. Tasks it already sent go on.')} confirmLabel={t('Suspend')} danger
        onCancel={() => setAsking(null)} onConfirm={() => void run(() => updatePeer(peer.id, { state: 'Suspended' }), t('{{name}} is suspended.', { name: peer.name }))} />
      <ConfirmDialog open={asking === 'remove'} title={t('Remove {{name}}?', { name: peer.name })} message={t('Its credential stops working at once, and the peer does not come back. To work with it again you add a new one.')} confirmLabel={t('Remove')} danger
        onCancel={() => setAsking(null)} onConfirm={() => void run(() => removePeer(peer.id), t('{{name}} is removed.', { name: peer.name }))} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
