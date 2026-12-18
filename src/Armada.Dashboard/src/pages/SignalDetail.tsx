import Breadcrumbs from '../components/shared/Breadcrumbs';
import { useEffect, useState, useCallback } from 'react';
import { useParams, useNavigate, Link } from 'react-router-dom';
import {
  getSignal,
  markSignalRead,
  deleteSignalsBatch,
  listCaptains,
} from 'armada-ai-client';
import { useDeleteProgress } from '../lib/useDeleteProgress';
import { listAll } from 'armada-ai-client/paging';
import type { Signal, Captain } from 'armada-ai-client/types/models';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import JsonViewer from '../components/shared/JsonViewer';
import CopyButton from '../components/shared/CopyButton';
import ErrorModal from '../components/shared/ErrorModal';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { formatSignalPayload } from '../lib/signals';

// The API may return missionId on signals even though the base type doesn't include it
interface SignalWithMission extends Signal {
  missionId?: string | null;
}

export default function SignalDetail() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const deletion = useDeleteProgress();
  const { pushToast } = useNotifications();
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const [signal, setSignal] = useState<SignalWithMission | null>(null);
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [error, setError] = useState('');
  const [jsonView, setJsonView] = useState<{ title: string; data: unknown } | null>(null);
  const [confirmAction, setConfirmAction] = useState<{ message: string; action: () => void } | null>(null);

  const captainName = useCallback((captainId: string | null) => {
    if (!captainId) return t('Admiral');
    const c = captains.find(c => c.id === captainId);
    return c?.name || captainId;
  }, [captains, t]);

  useEffect(() => {
    if (!id) return;
    getSignal(id).then(setSignal).catch(() => setError(t('Failed to load signal.')));
    listAll(listCaptains).then(r => setCaptains(r.objects || [])).catch(() => {});
  }, [id, t]);

  async function handleMarkRead() {
    if (!id) return;
    try {
      await markSignalRead(id);
      const updated = await getSignal(id);
      setSignal(updated);
      pushToast('success', t('Signal marked as read.'));
    } catch {
      setError(t('Failed to mark signal as read.'));
    }
  }

  function handleDelete() {
    setConfirmAction({
      message: t('Delete {{entity}} {{name}}?', { entity: t('Signal').toLowerCase(), name: id ?? '' }),
      action: async () => {
        setConfirmAction(null);
        if (!(await deletion.run({ kind: 'signal', action: () => deleteSignalsBatch([id!]) }))) return;
        pushToast('warning', t('Signal {{id}} deleted.', { id: id ?? '' }));
        navigate('/activity?source=signals');
      }
    });
  }

  if (error && !signal) {
    return (
      <div>
        <ErrorModal error={error} onClose={() => setError('')} />
        <button className="btn-sm" onClick={() => navigate('/activity?source=signals')} title={t('Return to the signal list.')}>&larr; {t('Back to Signals')}</button>
      </div>
    );
  }

  if (!signal) return <p className="text-muted">{t('Loading...')}</p>;

  const { isJson, formatted } = formatSignalPayload(signal.payload, t('(empty)'));

  return (
    <div>
      {/* Breadcrumb */}
      <Breadcrumbs items={[
        { label: t('Signals'), to: '/activity?source=signals' },
        { label: signal.id },
      ]} />

      <ErrorModal error={error} onClose={() => setError('')} />

      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 20 }}>
        <h2>{t('Signal Details')}</h2>
        <div style={{ display: 'flex', gap: 8 }}>
          {!signal.read && <button className="btn-sm" onClick={handleMarkRead} title={t('Mark this signal as read so it no longer counts as unread.')}>{t('Mark Read')}</button>}
          <button className="btn-sm" onClick={() => setJsonView({ title: t('Signal: {{id}}', { id: signal.id }), data: signal })} title={t('Show the raw signal record as the API returns it.')}>{t('View JSON')}</button>
          <button className="btn-sm btn-danger" onClick={handleDelete} title={t('Permanently delete this signal. You confirm first.')}>{t('Delete')}</button>
        </div>
      </div>

      {/* Detail grid */}
      <div className="card" style={{ marginBottom: 20 }}>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(250px, 1fr))', gap: 16 }}>
          <div>
            <div className="text-muted" style={{ fontSize: 11, fontWeight: 600, textTransform: 'uppercase', marginBottom: 4 }} title={t('Unique signal ID (sig_ prefix).')}>{t('ID')}</div>
            <div className="mono" style={{ display: 'flex', alignItems: 'center', gap: 4 }}>
              {signal.id}
              <CopyButton text={signal.id} />
            </div>
          </div>
          <div>
            <div className="text-muted" style={{ fontSize: 11, fontWeight: 600, textTransform: 'uppercase', marginBottom: 4 }} title={t('Kind of signal. Nudge and Mail are sent by people; Assignment, Progress, Completion, Error and Heartbeat are sent by Armada as missions progress.')}>{t('Type')}</div>
            <span className={`status status-${(signal.type || '').toLowerCase()}`}>{signal.type}</span>
          </div>
          <div>
            <div className="text-muted" style={{ fontSize: 11, fontWeight: 600, textTransform: 'uppercase', marginBottom: 4 }} title={t('Whether the signal has been marked read.')}>{t('Read')}</div>
            <div>{signal.read ? t('Yes') : t('No')}</div>
          </div>
          <div>
            <div className="text-muted" style={{ fontSize: 11, fontWeight: 600, textTransform: 'uppercase', marginBottom: 4 }} title={t('Captain that sent the signal, or Admiral when Armada or a person sent it.')}>{t('From')}</div>
            {signal.fromCaptainId
              ? <Link to={`/captains/${signal.fromCaptainId}`}>{captainName(signal.fromCaptainId)}</Link>
              : <span>{t('Admiral')}</span>}
          </div>
          <div>
            <div className="text-muted" style={{ fontSize: 11, fontWeight: 600, textTransform: 'uppercase', marginBottom: 4 }} title={t('Captain the signal is addressed to, or Admiral when it went to the Admiral or was a broadcast.')}>{t('To')}</div>
            {signal.toCaptainId
              ? <Link to={`/captains/${signal.toCaptainId}`}>{captainName(signal.toCaptainId)}</Link>
              : <span>{t('Admiral')}</span>}
          </div>
          {signal.missionId && (
            <div>
              <div className="text-muted" style={{ fontSize: 11, fontWeight: 600, textTransform: 'uppercase', marginBottom: 4 }} title={t('Mission this signal is about.')}>{t('Mission')}</div>
              <Link to={`/missions/${signal.missionId}`} className="mono">{signal.missionId}</Link>
            </div>
          )}
          <div>
            <div className="text-muted" style={{ fontSize: 11, fontWeight: 600, textTransform: 'uppercase', marginBottom: 4 }} title={t('Tenant (organization) that owns this signal.')}>{t('Tenant ID')}</div>
            <div className="mono">{signal.tenantId || '-'}</div>
          </div>
          <div>
            <div className="text-muted" style={{ fontSize: 11, fontWeight: 600, textTransform: 'uppercase', marginBottom: 4 }} title={t('When the signal was sent.')}>{t('Created')}</div>
            <div>{formatRelativeTime(signal.createdUtc)} <span className="text-muted">({formatDateTime(signal.createdUtc)})</span></div>
          </div>
        </div>
      </div>

      {/* Payload */}
      <div className="card">
        <h3 title={t('Message content of the signal. JSON payloads are shown formatted.')}>{t('Payload')}</h3>
        <pre style={{
          background: 'var(--bg-hover)',
          padding: 16,
          borderRadius: 'var(--radius)',
          overflow: 'auto',
          fontSize: 12,
          fontFamily: isJson ? 'var(--mono)' : 'inherit',
          whiteSpace: 'pre-wrap',
          wordBreak: 'break-word',
          maxHeight: '50vh',
        }}>
          {formatted}
        </pre>
      </div>

      {/* JSON Viewer */}
      <JsonViewer open={jsonView !== null} title={jsonView?.title ?? ''} data={jsonView?.data ?? null} onClose={() => setJsonView(null)} />

      {/* Confirm Dialog */}
      {deletion.dialog}
      <ConfirmDialog open={confirmAction !== null} message={confirmAction?.message ?? ''} onConfirm={() => confirmAction?.action()} onCancel={() => setConfirmAction(null)} />
    </div>
  );
}
