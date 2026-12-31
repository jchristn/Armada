import { useCallback, useState } from 'react';
import { enumerateStandingOrderRevisions } from 'armada-ai-client';
import type { PageParams, StandingOrder, StandingOrderRevision } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { ORDER_CHANGE_TEXT, ORDER_ORIGIN_TEXT, orderChanges, orderFields } from '../../lib/standingOrders';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import { usePlaceNames } from '../../lib/usePlaceNames';
import DefinitionDiff from '../employees/DefinitionDiff';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import DialogShell from '../shared/DialogShell';
import { ErrorState } from '../shared/StateBlocks';
import StatusBadge from '../shared/StatusBadge';

/** Every change to a standing order, newest first, and what each one changed. */
export default function OrderRevisions({ order }: { order: StandingOrder }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  // A new revision number means that the list grew.
  const read = useCallback((page: PageParams) => enumerateStandingOrderRevisions(order.id, page), [order.id, order.revision]); // eslint-disable-line react-hooks/exhaustive-deps
  const table = useServerTable(read, 'standing-order-revisions', t('Failed to load the revisions.'), 10);
  const [shown, setShown] = useState<{ revision: StandingOrderRevision; previous: StandingOrderRevision | null } | null>(null);
  const userName = useUserNames();
  const employeeName = useEmployeeNames([...table.rows.map((row) => row.employeeId), shown?.revision.definition.workEmployeeId, shown?.previous?.definition.workEmployeeId]);
  const vesselIds = [shown?.revision, shown?.previous].flatMap((row) => (row?.definition.vesselId ? [row.definition.vesselId] : []));
  const placeName = usePlaceNames(vesselIds.map((value) => ({ kind: 'Vessel' as const, value })));
  const vesselName = (id: string) => placeName({ kind: 'Vessel', value: id });
  const author = (row: StandingOrderRevision) => {
    const name = row.employeeId ? employeeName(row.employeeId) ?? row.employeeId : row.userId ? userName(row.userId) ?? row.userId : null;
    return name ?? t(ORDER_ORIGIN_TEXT[row.origin] ?? row.origin);
  };

  async function open(revision: StandingOrderRevision) {
    let previous = table.rows.find((row) => row.number === revision.number - 1) ?? null;
    // The one before it can be on the next page. Revisions come newest first.
    if (!previous && revision.number > 1) previous = (await enumerateStandingOrderRevisions(order.id, { maxResults: 1, skip: order.revision - revision.number + 1 }).catch(() => null))?.objects[0] ?? null;
    setShown({ revision, previous: previous?.number === revision.number - 1 ? previous : null });
  }

  const columns: DataTableColumn<StandingOrderRevision>[] = [
    { key: 'number', label: t('Revision'), required: true, cellClassName: 'cell-nowrap', render: (row) => <button type="button" className="btn-link" onClick={(event) => { event.stopPropagation(); void open(row); }} aria-label={t('Revision {{number}}', { number: row.number })}>{row.number}</button> },
    { key: 'change', label: t('Change'), render: (row) => t(ORDER_CHANGE_TEXT[row.change] ?? row.change) },
    { key: 'who', label: t('Changed by'), cellTitle: (row) => t(ORDER_ORIGIN_TEXT[row.origin] ?? row.origin), render: (row) => author(row) },
    { key: 'reason', label: t('Reason'), cellClassName: 'truncate-cell', render: (row) => (row.reason ? <span className="truncate-text" title={row.reason}>{row.reason}</span> : <span className="text-dim">-</span>) },
    { key: 'when', label: t('When'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => formatRelativeTime(row.createdUtc) },
  ];
  const changes = shown?.previous ? orderChanges(shown.previous.definition, shown.revision.definition, t, vesselName, employeeName) : [];

  return (
    <>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="standing-order-revisions" columns={columns} rows={table.rows} rowKey={(row) => String(row.number)} onRowClick={(row) => void open(row)} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Revisions')} emptyMessage={t('No revisions.')} />
      {shown && (
        <DialogShell open size="lg" title={t('Revision {{number}}', { number: shown.revision.number })} subtitle={`${formatDateTime(shown.revision.createdUtc)} \u00b7 ${t(ORDER_CHANGE_TEXT[shown.revision.change] ?? shown.revision.change)}`} onClose={() => setShown(null)}>
          <dl className="approval-facts">
            <div><dt>{t('Changed by')}</dt><dd>{author(shown.revision)}</dd></div>
            <div><dt>{t('Reason')}</dt><dd>{shown.revision.reason || <span className="text-dim">{t('No reason was given.')}</span>}</dd></div>
            <div><dt>{t('Status')}</dt><dd><StatusBadge status={shown.revision.state} /></dd></div>
          </dl>
          <section className="revision-section" aria-labelledby="order-changes">
            <h4 id="order-changes">{t('What changed')}</h4>
            {!shown.previous ? <p className="text-dim">{shown.revision.number === 1 ? t('This is the first revision.') : t('The revision before this one could not be loaded.')}</p>
              : changes.length === 0 ? <p className="text-dim">{t('Only its state changed. The text and the schedule are the same.')}</p>
                : <DefinitionDiff changes={changes} />}
          </section>
          <details className="revision-section">
            <summary>{t('The whole order')}</summary>
            <dl className="revision-definition">
              {orderFields(shown.revision.definition, t, vesselName, employeeName).map(({ field, text, long }) => <div key={field} className={long ? 'revision-definition-long' : undefined}><dt>{t(field)}</dt><dd>{long ? <pre tabIndex={0} aria-label={t(field)}>{text}</pre> : text}</dd></div>)}
            </dl>
          </details>
        </DialogShell>
      )}
    </>
  );
}
