import { useCallback, useState } from 'react';
import { enumerateNotificationDeliveries } from 'armada-ai-client';
import type { NotificationDelivery, NotificationDeliveryState, NotificationEndpoint, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { DELIVERY_STATE_TEXT, NOTIFICATION_EVENT_TEXT } from '../../lib/deliveryPreferences';
import { useServerTable } from '../../lib/useServerTable';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import DialogShell from '../shared/DialogShell';
import { ErrorState } from '../shared/StateBlocks';
import StatusBadge from '../shared/StatusBadge';

/** What Armada sent to one address, and how each attempt went. */
export default function DeliveryLogDialog({ endpoint, onClose }: { endpoint: NotificationEndpoint; onClose: () => void }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const [state, setState] = useState<NotificationDeliveryState | ''>('');
  const read = useCallback((page: PageParams) => enumerateNotificationDeliveries(endpoint.id, { ...page, ...(state ? { status: state } : {}) }), [endpoint.id, state]);
  const table = useServerTable(read, 'notification-deliveries', t('The log could not be read.'), 10);
  const columns: DataTableColumn<NotificationDelivery>[] = [
    { key: 'when', label: t('When'), required: true, cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => formatRelativeTime(row.createdUtc) },
    { key: 'event', label: t('Event'), cellTitle: (row) => row.eventName, render: (row) => <>{t(NOTIFICATION_EVENT_TEXT[row.eventName] ?? row.eventName)}{row.isTest && <> <span className="tag">{t('Test')}</span></>}</> },
    { key: 'state', label: t('Status'), render: (row) => <StatusBadge status={row.state} title={t(DELIVERY_STATE_TEXT[row.state] ?? '')} /> },
    { key: 'answer', label: t('Answer'), cellClassName: 'truncate-cell', render: (row) => { const text = [row.statusCode, row.error].filter(Boolean).join(': '); return text ? <span className="truncate-text" title={text}>{text}</span> : '-'; } },
    { key: 'attempts', label: t('Attempts'), render: (row) => row.attempts },
  ];
  return (
    <DialogShell open size="lg" title={t('Sent to {{name}}', { name: endpoint.name })} onClose={onClose} footer={<button type="button" className="btn" onClick={onClose}>{t('Close')}</button>}>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="notification-deliveries" columns={columns} rows={table.rows} rowKey={(row) => row.id} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Sent to {{name}}', { name: endpoint.name })}
        toolbarExtra={(
          <label className="table-toolbar-check">{t('Show')}{' '}
            <select className="filter-select" value={state} onChange={(event) => setState(event.target.value as NotificationDeliveryState | '')}><option value="">{t('All')}</option>{(Object.keys(DELIVERY_STATE_TEXT) as NotificationDeliveryState[]).map((value) => <option key={value} value={value}>{t(value)}</option>)}</select>
          </label>
        )}
        emptyMessage={state ? t('Nothing matches this filter.') : t('Nothing was sent yet.')} />
    </DialogShell>
  );
}
