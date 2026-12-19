import { useCallback, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, listFleetDependencies, scanFleetDependencies } from 'armada-ai-client';
import type { FleetDependency, FleetDependencyScanResult, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { ECOSYSTEM_TEXT } from '../../lib/publishing';
import { useServerTable } from '../../lib/useServerTable';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState } from '../shared/StateBlocks';
import '../vault/Vault.css';

const vesselHref = (id: string) => `/vessels/${encodeURIComponent(id)}`;

/** Which repository of a fleet uses a package that another one publishes: the order in which a release reaches them. */
export default function FleetDependencies({ fleetId }: { fleetId: string }) {
  const { t, formatDateTime } = useLocale();
  const read = useCallback((page: PageParams) => listFleetDependencies(fleetId, page), [fleetId]);
  const table = useServerTable(read, 'fleet-dependencies', t('The dependencies could not be read.'));
  const [scanning, setScanning] = useState(false);
  const [found, setFound] = useState<FleetDependencyScanResult | null>(null);
  const [error, setError] = useState('');

  async function scan() {
    setScanning(true);
    setError('');
    try {
      setFound(await scanFleetDependencies(fleetId));
      await table.reload();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The repositories could not be read.')));
    } finally {
      setScanning(false);
    }
  }

  const columns: DataTableColumn<FleetDependency>[] = [
    { key: 'user', label: t('Repository'), required: true, render: (row) => <Link to={vesselHref(row.vesselId)}>{row.vesselName ?? row.vesselId}</Link> },
    { key: 'package', label: t('What it uses'), required: true, render: (row) => <><code>{row.packageName}</code> <span className="text-dim">{ECOSYSTEM_TEXT[row.ecosystem]}</span></> },
    { key: 'publisher', label: t('From'), required: true, render: (row) => <>{row.publisherVesselId ? <Link to={vesselHref(row.publisherVesselId)}>{row.publisherVesselName ?? row.publisherVesselId}</Link> : '-'}{row.inCycle && <div className="text-dim">{t('Each needs the other, so a person updates it.')}</div>}</> },
    { key: 'version', label: t('Version'), render: (row) => (row.versionSpec ? <code>{row.versionSpec}</code> : '-') },
    { key: 'file', label: t('File'), defaultHidden: true, cellClassName: 'mono', render: (row) => row.manifestPath },
    { key: 'scanned', label: t('Read'), defaultHidden: true, cellClassName: 'text-dim cell-nowrap', render: (row) => formatDateTime(row.scannedUtc) },
  ];
  return (
    <section className="vault-section" aria-labelledby="fleet-dependencies">
      <div className="authority-sections-head">
        <h3 id="fleet-dependencies">{t('Dependencies')}</h3>
        <button type="button" className="btn btn-sm" onClick={() => void scan()} disabled={scanning} title={t('Read the package files of every repository in this fleet again.')}>{scanning ? t('Reading...') : t('Read them again')}</button>
      </div>
      <p className="text-dim">{t('What these repositories use of each other. After a release, Armada updates them in this order.')}</p>
      {(error || table.error) && <ErrorState message={error || table.error} onRetry={() => void (error ? scan() : table.reload())} />}
      {found && <p className="text-dim" role="status">{t('{count, plural, one {# repository was read.} other {# repositories were read.}}', { count: found.scanned })}</p>}
      {found && found.unread.length > 0 && <div className="alert alert-warning"><strong>{t('These could not be read:')}</strong><ul className="plain-list">{found.unread.map((line) => <li key={line}>{line}</li>)}</ul></div>}
      <DataTable tableKey="fleet-dependencies" columns={columns} rows={table.rows} rowKey={(row) => `${row.vesselId}:${row.ecosystem}:${row.packageName}:${row.manifestPath}`} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Dependencies')} emptyMessage={t('No repository here uses a package that another one publishes. Read them again after a package file changed.')} />
    </section>
  );
}
