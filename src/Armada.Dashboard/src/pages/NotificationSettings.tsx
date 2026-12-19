import { useCallback, useState } from 'react';
import { apiErrorMessage, deleteNotificationEndpoint, enumerateNotificationEndpoints, testNotificationEndpoint, updateNotificationEndpoint } from 'armada-ai-client';
import type { NotificationEndpoint, PageParams } from 'armada-ai-client/types/models';
import TokenValueDialog from '../components/credentials/TokenValueDialog';
import DeliveryLogDialog from '../components/notifications/DeliveryLogDialog';
import DeliveryPreferencesCard from '../components/notifications/DeliveryPreferencesCard';
import EndpointFormDialog from '../components/notifications/EndpointFormDialog';
import ActionMenu from '../components/shared/ActionMenu';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import ErrorModal from '../components/shared/ErrorModal';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import StatusBadge from '../components/shared/StatusBadge';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { SEVERITY_TEXT } from '../lib/deliveryPreferences';
import { useServerTable } from '../lib/useServerTable';

/** The addresses of the tenant that Armada tells what happens. Administrators only. */
function Endpoints() {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const read = useCallback((page: PageParams) => enumerateNotificationEndpoints(page), []);
  const table = useServerTable(read, 'notification-endpoints', t('The addresses could not be read.'));
  const [editing, setEditing] = useState<NotificationEndpoint | 'new' | null>(null);
  const [log, setLog] = useState<NotificationEndpoint | null>(null);
  const [asking, setAsking] = useState<{ act: 'delete' | 'rotate'; endpoint: NotificationEndpoint } | null>(null);
  const [secret, setSecret] = useState<{ name: string; value: string } | null>(null);
  const [error, setError] = useState('');

  async function run(act: () => Promise<void>) {
    setAsking(null);
    try {
      await act();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The address could not be changed.')));
    }
    void table.reload();
  }
  const test = (row: NotificationEndpoint) => run(async () => {
    const { delivery } = await testNotificationEndpoint(row.id);
    if (delivery.state === 'Delivered') pushToast('success', t('{{name}} took the test.', { name: row.name }));
    else setError(t('{{name}} did not take the test: {{message}}', { name: row.name, message: delivery.error ?? String(delivery.statusCode ?? '') }));
  });
  const columns: DataTableColumn<NotificationEndpoint>[] = [
    { key: 'name', label: t('Name'), required: true, render: (row) => <button type="button" className="btn-link" onClick={(event) => { event.stopPropagation(); setEditing(row); }}>{row.name}</button> },
    { key: 'url', label: t('Address'), cellClassName: 'mono text-dim truncate-cell', render: (row) => <span className="truncate-text" title={row.url}>{row.url}</span> },
    { key: 'events', label: t('What it is told'), cellTitle: (row) => row.events.join(', '), render: (row) => (row.events.includes('*') ? t('Everything') : t('{count, plural, one {# event} other {# events}}', { count: row.events.length })) },
    { key: 'severity', label: t('How serious'), render: (row) => t(SEVERITY_TEXT[row.minSeverity] ?? row.minSeverity) },
    { key: 'state', label: t('Status'), render: (row) => <StatusBadge status={row.active ? 'Active' : 'Disabled'} title={row.active ? t('Armada sends to it.') : t('Armada sends nothing to it until somebody turns it on.')} /> },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (row) => (
        <ActionMenu id={`endpoint-${row.id}`} items={[
          { label: 'Send a test', onClick: () => void test(row) },
          { label: 'What was sent', onClick: () => setLog(row) },
          { label: 'Edit', onClick: () => setEditing(row) },
          { label: row.active ? 'Turn off' : 'Turn on', onClick: () => void run(async () => { await updateNotificationEndpoint(row.id, { active: !row.active }); }) },
          { label: 'New signing secret', onClick: () => setAsking({ act: 'rotate', endpoint: row }) },
          { label: 'Delete', danger: true, onClick: () => setAsking({ act: 'delete', endpoint: row }) },
        ]} />
      ),
    },
  ];
  return (
    <section aria-labelledby="notification-addresses">
      <div className="authority-sections-head"><h3 id="notification-addresses">{t('Addresses that Armada tells')}</h3><button type="button" className="btn btn-primary btn-sm" onClick={() => setEditing('new')}>+ {t('Address')}</button></div>
      <p className="text-dim">{t('For a chat channel, an on-call service or a script of your own. This is for the whole tenant.')} <a href="https://github.com/jchristn/Armada/blob/main/docs/NOTIFICATIONS.md" target="_blank" rel="noopener noreferrer">{t('What a request looks like')}</a></p>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="notification-endpoints" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={setEditing} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Addresses that Armada tells')} emptyMessage={t('No addresses yet. Armada tells nobody outside.')} />
      {editing && <EndpointFormDialog endpoint={editing === 'new' ? null : editing} onClose={() => setEditing(null)} onSaved={(saved, value) => { setEditing(null); pushToast('success', t('{{name}} is saved.', { name: saved.name })); if (value) setSecret({ name: saved.name, value }); void table.reload(); }} />}
      {log && <DeliveryLogDialog endpoint={log} onClose={() => setLog(null)} />}
      {secret && <TokenValueDialog title={t('Signing secret of {{name}}', { name: secret.name })} message={t('Copy it now and give it to the service behind the address, which uses it to check that a request comes from Armada. It is not shown again.')} value={secret.value} onClose={() => setSecret(null)} />}
      <ConfirmDialog open={asking?.act === 'delete'} title={t('Delete {{name}}?', { name: asking?.endpoint.name ?? '' })} message={t('Armada stops sending to this address.')} confirmLabel={t('Delete')} danger onCancel={() => setAsking(null)} onConfirm={() => asking && void run(() => deleteNotificationEndpoint(asking.endpoint.id))} />
      <ConfirmDialog open={asking?.act === 'rotate'} title={t('Make a new signing secret?')} message={t('Armada signs with the new one at once. Give it to the service behind the address.')} confirmLabel={t('New signing secret')} danger onCancel={() => setAsking(null)}
        onConfirm={() => asking && void run(async () => { const result = await updateNotificationEndpoint(asking.endpoint.id, { rotateSecret: true }); if (result.signingSecret) setSecret({ name: result.endpoint.name, value: result.signingSecret }); })} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </section>
  );
}

/** Settings > Notifications: what is pushed to the person who is signed in, and the addresses of the tenant. */
export default function NotificationSettings() {
  const { t } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  return (
    <div className="authority-sections">
      <PageHeader title={t('Notifications')} subtitle={t('What is pushed to your phone and when, and the addresses that Armada tells what happens.')} />
      <DeliveryPreferencesCard />
      {(isAdmin || isTenantAdmin) && <Endpoints />}
    </div>
  );
}
