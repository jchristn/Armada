import { useCallback, useState } from 'react';
import { apiErrorMessage, listToolchains, probeToolchains } from 'armada-ai-client';
import type { HostToolchain, PageParams } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { PUBLISHING_HOST_ID } from '../../lib/releases';
import { useServerTable } from '../../lib/useServerTable';
import CodeStatusBadge from '../shared/CodeStatusBadge';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState } from '../shared/StateBlocks';

/** The tools that publishing needs, as each computer reported them last. */
export default function HostTools() {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const { pushToast } = useNotifications();
  const read = useCallback((page: PageParams) => listToolchains(page), []);
  const table = useServerTable(read, 'host-tools', t('The tools could not be read.'));
  const [asking, setAsking] = useState(false);

  async function ask() {
    setAsking(true);
    try {
      await probeToolchains();
      pushToast('success', t('Every connected computer was asked.'));
      await table.reload();
    } catch (err: unknown) {
      pushToast('error', apiErrorMessage(err, t('The computers could not be asked.')));
    } finally {
      setAsking(false);
    }
  }

  const columns: DataTableColumn<HostToolchain>[] = [
    { key: 'host', label: t('Computer'), required: true, render: (row) => (row.hostId === PUBLISHING_HOST_ID ? <>{t('The Admiral\'s computer')}<div className="text-dim">{t('Releases are built and published here.')}</div></> : row.hostName) },
    { key: 'tool', label: t('Tool'), required: true, render: (row) => <code>{row.tool}</code> },
    { key: 'there', label: t('Found'), render: (row) => (row.available ? <CodeStatusBadge label={t('Yes')} tone="success" icon="check" /> : <CodeStatusBadge label={t('No')} tone="skipped" icon="x" title={row.message ?? undefined} />) },
    { key: 'version', label: t('Version'), render: (row) => (row.version ? <code>{row.version}</code> : '-') },
    { key: 'asked', label: t('Asked'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.probedUtc), render: (row) => formatRelativeTime(row.probedUtc) },
  ];
  return (
    <section id="tools" className="vault-section" aria-labelledby="host-tools">
      <div className="authority-sections-head">
        <h3 id="host-tools">{t('Tools on each computer')}</h3>
        {(isAdmin || isTenantAdmin) && <button type="button" className="btn btn-sm" onClick={() => void ask()} disabled={asking}>{asking ? t('Asking...') : t('Ask again now')}</button>}
      </div>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="host-tools" columns={columns} rows={table.rows} rowKey={(row) => `${row.hostId}:${row.tool}`} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Tools on each computer')} emptyMessage={t('No computer was asked yet.')} />
    </section>
  );
}
