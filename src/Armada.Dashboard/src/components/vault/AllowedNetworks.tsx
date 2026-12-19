import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { apiErrorMessage, getOutboundAllowedNetworks, setOutboundAllowedNetworks } from 'armada-ai-client';
import type { OutboundAllowedNetwork, OutboundAllowedNetworks } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { networkError } from '../../lib/secrets';
import { useUserNames } from '../../lib/useUserNames';
import ConfirmDialog from '../shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState, LoadingState } from '../shared/StateBlocks';

/** The private addresses that Armada may reach for this tenant: agents, webhooks and push addresses inside a network. */
export default function AllowedNetworks() {
  const { t, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const userName = useUserNames();
  const [list, setList] = useState<OutboundAllowedNetworks | null>(null);
  const [loadError, setLoadError] = useState('');
  const [error, setError] = useState('');
  const [network, setNetwork] = useState('');
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [removing, setRemoving] = useState<OutboundAllowedNetwork | null>(null);
  const problem = network.trim() ? networkError(network) : null;

  const load = useCallback(async () => {
    try {
      setList(await getOutboundAllowedNetworks());
      setLoadError('');
    } catch (err: unknown) {
      setLoadError(apiErrorMessage(err, t('The allowed networks could not be read.')));
    }
  }, [t]);
  useEffect(() => { void load(); }, [load]);

  /** The server takes the whole list, so it is read again first: what another admin added meanwhile stays. */
  async function change(next: (rows: { network: string; reason?: string }[]) => { network: string; reason?: string }[], done: string): Promise<boolean> {
    try {
      setBusy(true);
      setError('');
      const now = await getOutboundAllowedNetworks();
      setList(await setOutboundAllowedNetworks(next(now.networks.map((row) => ({ network: row.network, ...(row.reason ? { reason: row.reason } : {}) })))));
      pushToast('success', done);
      return true;
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The allowed networks could not be changed.')));
      return false;
    } finally {
      setBusy(false);
    }
  }

  async function add(event: FormEvent) {
    event.preventDefault();
    const entry = { network: network.trim(), ...(reason.trim() ? { reason: reason.trim() } : {}) };
    if (await change((rows) => [...rows.filter((row) => row.network !== entry.network), entry], t('{{network}} is allowed.', { network: entry.network }))) { setNetwork(''); setReason(''); }
  }

  const columns: DataTableColumn<OutboundAllowedNetwork>[] = [
    { key: 'network', label: t('Address or range'), required: true, cellClassName: 'mono', render: (row) => row.network },
    { key: 'reason', label: t('Reason'), render: (row) => row.reason || '-' },
    { key: 'by', label: t('Added by'), render: (row) => userName(row.addedByUserId) ?? row.addedByUserId },
    { key: 'when', label: t('Added'), cellClassName: 'text-dim cell-nowrap', render: (row) => formatDateTime(row.createdUtc) },
    { key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right', render: (row) => <button type="button" className="btn btn-sm" disabled={busy} onClick={() => setRemoving(row)} aria-label={t('Remove {{name}}', { name: row.network })}>{t('Remove')}</button> },
  ];

  return (
    <section className="card" aria-labelledby="allowed-networks">
      <h3 id="allowed-networks">{t('Private networks Armada may reach')}</h3>
      <p className="text-dim">{t('Armada sends work and messages to public addresses only. Allow an address here when an agent or a service of yours is inside your own network.')}</p>
      {loadError ? <ErrorState message={loadError} onRetry={() => void load()} /> : !list ? <LoadingState /> : (
        <>
          {list.ignoredInHostedMode && <p className="alert alert-warning" role="note">{t('This is a hosted server. It reaches public addresses only and ignores this list.')}</p>}
          {error && <div className="alert alert-error" role="alert">{error}</div>}
          <DataTable tableKey="allowed-networks" columns={columns} rows={list.networks} rowKey={(row) => row.network} ariaLabel={t('Private networks Armada may reach')} emptyMessage={t('None. Armada reaches public addresses only.')} />
          <form className="directory-search" onSubmit={(event) => void add(event)}>
            <label className="form-field"><span>{t('Address or range')}</span><input type="text" value={network} onChange={(event) => setNetwork(event.target.value)} placeholder="10.20.0.0/16" disabled={busy} aria-invalid={!!problem} aria-describedby={problem ? 'network-problem' : undefined} /></label>
            <label className="form-field"><span>{t('Reason (optional)')}</span><input type="text" value={reason} onChange={(event) => setReason(event.target.value)} disabled={busy} /></label>
            <button type="submit" className="btn btn-primary" disabled={busy || !network.trim() || !!problem}>{t('Allow')}</button>
          </form>
          {problem && <p id="network-problem" className="form-error" role="status">{t(problem)}</p>}
        </>
      )}
      <ConfirmDialog open={removing !== null} title={t('Stop allowing {{network}}?', { network: removing?.network ?? '' })} message={t('Armada can no longer reach agents and services at these addresses.')} confirmLabel={t('Remove')} danger
        onCancel={() => setRemoving(null)} onConfirm={() => { const gone = removing; setRemoving(null); if (gone) void change((rows) => rows.filter((row) => row.network !== gone.network), t('{{network}} is no longer allowed.', { network: gone.network })); }} />
    </section>
  );
}
