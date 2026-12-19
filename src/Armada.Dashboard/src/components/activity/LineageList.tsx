import { useCallback, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { enumerateLineages } from 'armada-ai-client';
import type { Lineage, LineageState, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { lineageHref, lineageTitle, ROOT_KIND_TEXT } from '../../lib/lineages';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import EmployeeRef from '../employees/EmployeeRef';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import PageHeader from '../shared/PageHeader';
import { ErrorState } from '../shared/StateBlocks';
import StatusBadge from '../shared/StatusBadge';

/** Activity > Lineages: each piece of work with everything it caused. */
export default function LineageList() {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const navigate = useNavigate();
  const [state, setState] = useState<LineageState | ''>('');
  const [wanted, setWanted] = useState('');
  const userName = useUserNames();
  const read = useCallback((page: PageParams) => enumerateLineages({ ...page, status: state || null }), [state]);
  const table = useServerTable(read, 'lineages', t('The lineages could not be read.'));
  useLiveRefresh(['lineage.', 'freeze.'], () => { void table.reload(); });
  const employeeName = useEmployeeNames(table.rows.map((row) => row.rootEmployeeId));

  const columns: DataTableColumn<Lineage>[] = [
    {
      key: 'title', label: t('Lineage'), required: true, cellTitle: (row) => lineageTitle(row, t), headerTitle: t('One piece of work with everything it caused.'),
      render: (row) => <Link to={lineageHref(row.id)} onClick={(e) => e.stopPropagation()}>{lineageTitle(row, t)}</Link>,
    },
    { key: 'id', label: t('ID'), defaultHidden: true, cellClassName: 'mono table-id-cell', render: (row) => row.id },
    { key: 'root', label: t('Started by'), render: (row) => t(ROOT_KIND_TEXT[row.rootKind] ?? row.rootKind) },
    { key: 'people', label: t('For'), render: (row) => row.people.map((person) => userName(person.userId) ?? person.userId).join(', ') || '-' },
    { key: 'executive', label: t('Executive'), render: (row) => <EmployeeRef name={employeeName(row.rootEmployeeId) ?? row.rootEmployeeId} id={row.rootEmployeeId} empty={t('None, a person sent it directly')} /> },
    { key: 'missions', label: t('Missions'), render: (row) => row.missionCount },
    { key: 'turns', label: t('Answers'), headerTitle: t('How many times an employee was asked for an answer.'), render: (row) => row.turnCount },
    { key: 'state', label: t('Status'), render: (row) => <StatusBadge status={row.state} /> },
    { key: 'activity', label: t('Last activity'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.lastActivityUtc), render: (row) => formatRelativeTime(row.lastActivityUtc) },
    { key: 'created', label: t('Created'), cellClassName: 'text-dim cell-nowrap', defaultHidden: true, cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => formatRelativeTime(row.createdUtc) },
  ];

  return (
    <div>
      <PageHeader title={t('Lineages')} subtitle={t('A lineage is one piece of work with everything it caused, so you can follow it from the first request to the last mission.')} />
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable
        tableKey="lineages" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(lineageHref(row.id))}
        pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Lineages')}
        toolbarExtra={(
          <>
          <form className="table-toolbar-check" onSubmit={(e) => { e.preventDefault(); if (wanted.trim()) navigate(lineageHref(wanted.trim())); }}>
            <input type="text" className="filter-input" value={wanted} onChange={(e) => setWanted(e.target.value)} placeholder="lin_..." aria-label={t('Open a lineage by its ID')} title={t('Paste an ID from a log line or an event and press Enter.')} />
          </form>
          <label className="table-toolbar-check">{t('Show')}{' '}
            <select className="filter-select" value={state} onChange={(e) => setState(e.target.value as LineageState | '')}>
              <option value="">{t('All')}</option><option value="Open">{t('Open')}</option><option value="Frozen">{t('Frozen')}</option><option value="Closed">{t('Closed')}</option>
            </select>
          </label>
          </>
        )}
        emptyMessage={t('No lineages match. Every piece of work that an employee starts appears here.')}
      />
    </div>
  );
}
