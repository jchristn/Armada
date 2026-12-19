import { useCallback, useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, enumerateReports, getReport } from 'armada-ai-client';
import type { Employee, PageParams, Report, ReportKind } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { REPORT_KIND_TEXT, reportHref } from '../../lib/reports';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import EmployeeRef from '../employees/EmployeeRef';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import PageHeader from '../shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../shared/StateBlocks';
import ReportHealth from './ReportHealth';
import ReportView from './ReportView';

/** The latest brief of an executive in full, and below it every report of the executive or of its team. `?report=` opens one. */
export default function ReportsPanel({ executive }: { executive: Employee }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const [params, setParams] = useSearchParams();
  const wanted = params.get('report');
  const [kind, setKind] = useState<ReportKind | ''>('');
  const [team, setTeam] = useState(false);
  const [shown, setShown] = useState<Report | null | undefined>(undefined);
  const [problem, setProblem] = useState('');
  const read = useCallback((page: PageParams) => enumerateReports({ ...page, ...(team ? { belowEmployeeId: executive.id } : { employeeId: executive.id }), ...(kind ? { kind } : {}) }), [executive.id, kind, team]);
  const table = useServerTable(read, 'reports', t('The reports could not be read.'));

  const employeeName = useEmployeeNames(table.rows.filter((row) => !row.employeeName).map((row) => row.employeeId));

  const load = useCallback(async () => {
    try {
      setShown(wanted ? await getReport(wanted) : (await enumerateReports({ employeeId: executive.id, kind: 'Brief', maxResults: 1 })).objects[0] ?? null);
      setProblem('');
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? t('This report does not exist, or you may not read it.') : apiErrorMessage(err, t('The report could not be read.')));
    }
  }, [executive.id, wanted, t]);
  useEffect(() => { setShown(undefined); void load(); }, [load]);
  useLiveRefresh(['report.'], () => { void load(); void table.reload(); });

  function showLatest() {
    const next = new URLSearchParams(params);
    next.delete('report');
    setParams(next);
  }

  const columns: DataTableColumn<Report>[] = [
    { key: 'title', label: t('Title'), required: true, cellClassName: 'truncate-cell', render: (row) => <Link className="truncate-text" to={reportHref(row)} title={row.title} aria-current={row.id === shown?.id || undefined} onClick={(event) => event.stopPropagation()}>{row.title}</Link> },
    { key: 'kind', label: t('Kind'), render: (row) => t(REPORT_KIND_TEXT[row.kind] ?? row.kind) },
    { key: 'health', label: t('Health'), render: (row) => <ReportHealth health={row.health} /> },
    ...(team ? [{ key: 'employee', label: t('Employee'), interactive: true, render: (row: Report) => <EmployeeRef name={row.employeeName ?? employeeName(row.employeeId) ?? row.employeeId} id={row.employeeId} /> }] : []),
    { key: 'when', label: t('When'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => formatRelativeTime(row.createdUtc) },
  ];

  return (
    <div className="authority-sections">
      <PageHeader title={t('Reports')} subtitle={t('What {{name}} told you, and what its team reported to it.', { name: executive.name })} />
      {problem ? <ErrorState message={problem} onRetry={() => void load()} /> : shown === undefined ? <LoadingState />
        : shown === null ? <EmptyState title={t('No brief yet')} actions={<Link className="btn btn-primary" to={`/executives/${encodeURIComponent(executive.id)}?tab=orders`}>{t('Open Standing Orders')}</Link>}>{t('Ask for one in a standing order, for example: every weekday at 8:00, write me a brief of what happened since the last one.')}</EmptyState>
          : <ReportView report={shown} heading={wanted ? undefined : t('Latest brief')} actions={wanted && <button type="button" className="btn btn-sm" onClick={showLatest}>{t('Show the latest brief')}</button>} />}
      <section aria-labelledby="all-reports">
        <h3 id="all-reports">{t('All reports')}</h3>
        {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
        <DataTable tableKey="reports" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => { const next = new URLSearchParams(params); next.set('report', row.id); setParams(next); }} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Reports')}
          toolbarExtra={(
            <>
              <label className="table-toolbar-check">{t('From')}{' '}
                <select className="filter-select" value={team ? 'team' : 'own'} onChange={(event) => setTeam(event.target.value === 'team')}><option value="own">{executive.name}</option><option value="team">{t('Its team')}</option></select>
              </label>
              <label className="table-toolbar-check">{t('Show')}{' '}
                <select className="filter-select" value={kind} onChange={(event) => setKind(event.target.value as ReportKind | '')}><option value="">{t('All')}</option>{(Object.keys(REPORT_KIND_TEXT) as ReportKind[]).map((value) => <option key={value} value={value}>{t(REPORT_KIND_TEXT[value])}</option>)}</select>
              </label>
            </>
          )}
          emptyMessage={kind ? t('Nothing matches this filter.') : t('No reports yet.')} />
      </section>
    </div>
  );
}
