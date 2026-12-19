import { useCallback, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { enumerateWakes } from 'armada-ai-client';
import type { PageParams, Wake, WakeOutcome } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { intervalText, WAKE_OUTCOME_NAME, wakeCauseText, wakeHref } from '../../lib/standingOrders';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState } from '../shared/StateBlocks';
import OutcomeBadge from './OutcomeBadge';

interface WakeTableProps {
  orderId: string;
  /** The name of the trigger behind a wake, by its id. */
  triggerName: (id: string | null) => string | null;
}

/** The wakes of an order, newest first: why each started, what came of it, and how long it waited after. */
export default function WakeTable({ orderId, triggerName }: WakeTableProps) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const navigate = useNavigate();
  const userName = useUserNames();
  const [outcome, setOutcome] = useState<WakeOutcome | ''>('');
  const read = useCallback((page: PageParams) => enumerateWakes({ ...page, standingOrderId: orderId, outcome: outcome || null }), [orderId, outcome]);
  const table = useServerTable(read, 'wakes', t('The wakes could not be read.'));
  useLiveRefresh(['wake.'], () => void table.reload(), (message) => (message.data as { standingOrderId?: string } | undefined)?.standingOrderId === orderId);

  const columns: DataTableColumn<Wake>[] = [
    { key: 'when', label: t('When'), required: true, cellClassName: 'cell-nowrap', cellTitle: (row) => formatDateTime(row.startedUtc ?? row.dueUtc), render: (row) => <Link to={wakeHref(row.id)} onClick={(event) => event.stopPropagation()}>{formatRelativeTime(row.startedUtc ?? row.dueUtc)}</Link> },
    { key: 'why', label: t('Why it woke'), render: (row) => wakeCauseText(t, row, { person: userName(row.requestedByUserId), trigger: triggerName(row.sourceReference) }) },
    { key: 'outcome', label: t('Outcome'), render: (row) => <OutcomeBadge wake={row} /> },
    { key: 'summary', label: t('What it said'), cellClassName: 'truncate-cell', render: (row) => (row.summary ? <span className="truncate-text" title={row.summary}>{row.summary}</span> : <span className="text-dim">-</span>) },
    { key: 'wait', label: t('Wait after it'), headerTitle: t('How long the order waited after this wake.'), cellClassName: 'text-dim cell-nowrap', render: (row) => (row.intervalMinutes == null ? '-' : intervalText(t, row.intervalMinutes)) },
  ];
  return (
    <>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="wakes" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(wakeHref(row.id))} rowClassName={(row) => (row.outcome === 'Quiet' ? 'is-quiet-row' : undefined)} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Wakes')}
        toolbarExtra={(
          <label className="table-toolbar-check">{t('Show')}{' '}
            <select className="filter-select" value={outcome} onChange={(event) => setOutcome(event.target.value as WakeOutcome | '')}>
              <option value="">{t('All')}</option>
              {(Object.keys(WAKE_OUTCOME_NAME) as WakeOutcome[]).map((value) => <option key={value} value={value}>{t(WAKE_OUTCOME_NAME[value])}</option>)}
            </select>
          </label>
        )}
        emptyMessage={outcome ? t('Nothing matches this filter.') : t('It has not woken yet.')} />
    </>
  );
}
