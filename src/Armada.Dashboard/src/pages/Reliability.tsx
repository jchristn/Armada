import { useCallback, useEffect, useState } from 'react';
import { apiErrorMessage, getGateReport, getReliabilitySummary } from 'armada-ai-client';
import { pageAt, pageCount } from 'armada-ai-client/paging';
import type { GateReport, ReliabilitySort, ReliabilitySummary, ReliabilitySummaryRow } from 'armada-ai-client/types/reliability';
import type { Employee } from 'armada-ai-client/types/models';
import DutyBadges from '../components/employees/DutyBadges';
import EmployeeRef from '../components/employees/EmployeeRef';
import { listWorkingEmployees } from '../lib/employees';
import DataTable, { type DataTableColumn, type DataTableSort } from '../components/shared/DataTable';
import CaptainTierBadge from '../components/shared/CaptainTierBadge';
import LoadingIndicator from '../components/shared/LoadingIndicator';
import PageHeader from '../components/shared/PageHeader';
import ErrorModal from '../components/shared/ErrorModal';
import { useLocale } from '../context/LocaleContext';
import { CAPTAIN_TIERS } from '../lib/tierMix';
import { usePersistedPageSize } from '../lib/usePersistedPageSize';
import { formatDurationMs, formatRate, summarizeKinds, windowStartUtc } from '../lib/reliability';
import { statusName } from '../lib/statusDescriptions';

/** Days the summary covers; the server allows at most 90. */
export const RELIABILITY_WINDOWS = [7, 14, 30, 90];

const SORT_KEYS: Record<string, ReliabilitySort> = {
  model: 'Model', employee: 'Employee', attempts: 'Attempts', completion: 'CompletionRate', unclassified: 'UnclassifiedRate',
  repairs: 'Repairs', tierUps: 'TierUps', failed: 'Failures',
};

/**
 * Reliability per model and employee: completion rate, failure kinds, repairs, tier-ups and the Unclassified rate
 * over a recent window, from recorded stage outcomes. The Admiral filters, sorts and pages. The latest acceptance gate
 * report is shown above the table for administrators. A Captains hub tab.
 */
export default function Reliability() {
  const { t, formatDateTime } = useLocale();
  const [summary, setSummary] = useState<ReliabilitySummary | null>(null);
  const [gate, setGate] = useState<GateReport | null>(null);
  const [gateState, setGateState] = useState<'loading' | 'none' | 'forbidden' | 'ready'>('loading');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize, setPageSize] = usePersistedPageSize('reliability', 50);
  const [model, setModel] = useState('');
  const [employee, setEmployee] = useState('');
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [days, setDays] = useState(14);
  const [includeEvaluation, setIncludeEvaluation] = useState(false);
  const [sortField, setSortField] = useState('attempts');
  const [sortDir, setSortDir] = useState<'asc' | 'desc'>('desc');

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const result = await getReliabilitySummary({
        model: model.trim() || undefined, employee: employee.trim() || undefined, includeEvaluation,
        fromUtc: windowStartUtc(days), sort: SORT_KEYS[sortField], descending: sortDir === 'desc', ...pageAt(pageNumber, pageSize),
      });
      setSummary(result);
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Failed to load the reliability summary.')));
    } finally {
      setLoading(false);
    }
  }, [model, employee, includeEvaluation, days, sortField, sortDir, pageNumber, pageSize, t]);

  useEffect(() => { void load(); }, [load]);

  useEffect(() => {
    let cancelled = false;
    getGateReport('latest')
      .then((report) => { if (!cancelled) { setGate(report); setGateState('ready'); } })
      .catch((err: unknown) => {
        if (cancelled) return;
        const status = (err as { status?: number } | null)?.status;
        setGateState(status === 403 || status === 401 ? 'forbidden' : 'none');
      });
    return () => { cancelled = true; };
  }, []);

  // Only for the duties and the links: a summary row carries just the name, also of an employee that is gone.
  useEffect(() => { listWorkingEmployees().then(setEmployees).catch(() => {}); }, []);

  const sort: DataTableSort = {
    field: sortField,
    dir: sortDir,
    onSort: (field) => {
      if (field === sortField) setSortDir(sortDir === 'asc' ? 'desc' : 'asc');
      else { setSortField(field); setSortDir(field === 'model' || field === 'employee' ? 'asc' : 'desc'); }
      setPageNumber(1);
    },
  };

  const columns: DataTableColumn<ReliabilitySummaryRow>[] = [
    {
      key: 'model', label: t('Model'), required: true, sortKey: 'model', cellClassName: 'cell-ident',
      headerTitle: t('Model as served. Type in the box below to filter every page.'),
      clearFilter: () => { setModel(''); setPageNumber(1); },
      filter: <input type="text" className="col-filter" aria-label={t('Model')} value={model} onChange={e => { setModel(e.target.value); setPageNumber(1); }} placeholder={t('Filter...')} />,
      render: (r) => <strong>{r.model || '-'}</strong>,
    },
    {
      key: 'employee', label: t('Employee'), sortKey: 'employee', cellClassName: 'cell-nowrap',
      headerTitle: t('Employee the stage ran as.'),
      clearFilter: () => { setEmployee(''); setPageNumber(1); },
      filter: <input type="text" className="col-filter" aria-label={t('Employee')} value={employee} onChange={e => { setEmployee(e.target.value); setPageNumber(1); }} placeholder={t('Filter...')} />,
      render: (r) => {
        const known = employees.find((e) => e.name === r.employeeName);
        return <><EmployeeRef name={r.employeeName} id={known?.id} />{known && <> <DutyBadges duties={known.duties} /></>}</>;
      },
    },
    {
      key: 'tier', label: t('Tier'), cellClassName: 'cell-nowrap', headerTitle: t('The capability tier of the captains that ran the attempts, with the number of attempts.'),
      render: (r) => { const tiers = CAPTAIN_TIERS.filter((tier) => r.tiers?.[tier]); return tiers.length === 0 ? '-' : <span className="voyage-tier-path">{tiers.map((tier) => <span key={tier}><CaptainTierBadge tier={tier} />{tiers.length > 1 && <> {r.tiers![tier]!.toLocaleString()}</>}</span>)}</span>; },
    },
    { key: 'attempts', label: t('Attempts'), sortKey: 'attempts', cellClassName: 'cell-nowrap', headerTitle: t('Stage attempts recorded in the window.'), render: (r) => r.attempts.toLocaleString() },
    {
      key: 'completion', label: t('Completion'), sortKey: 'completion', cellClassName: 'cell-nowrap',
      headerTitle: t('Share of attempts that completed.'),
      cellTitle: (r) => t('{{completed}} of {{attempts}} completed', { completed: r.completed, attempts: r.attempts }),
      render: (r) => formatRate(r.completionRate, r.attempts),
    },
    { key: 'failed', label: t('Failed'), sortKey: 'failed', cellClassName: 'cell-nowrap', headerTitle: t('Attempts that failed.'), render: (r) => r.failed.toLocaleString() },
    { key: 'repairs', label: t('Repairs'), sortKey: 'repairs', cellClassName: 'cell-nowrap', headerTitle: t('Attempts Armada repaired: contract repairs and output repair reruns.'), render: (r) => r.repairs.toLocaleString() },
    { key: 'tierUps', label: t('Tier-ups'), sortKey: 'tierUps', cellClassName: 'cell-nowrap', headerTitle: t('Attempts that ended in a move to a stronger captain (a tier-up).'), render: (r) => r.tierUps.toLocaleString() },
    {
      key: 'unclassified', label: t('Unclassified'), sortKey: 'unclassified', cellClassName: 'cell-nowrap',
      headerTitle: t('Share of attempts whose failure Armada could not classify. A high rate means the failure taxonomy is missing a case.'),
      cellTitle: (r) => t('{{count}} unclassified', { count: r.unclassified }),
      render: (r) => formatRate(r.unclassifiedRate, r.attempts),
    },
    {
      key: 'kinds', label: t('Failure kinds'),
      headerTitle: t('Most frequent failure kinds, with counts. Hover for runtime failure kinds.'),
      cellTitle: (r) => summarizeKinds(r.runtimeFailureKinds, 10) || undefined,
      render: (r) => summarizeKinds(r.failureKinds) || '-',
    },
    { key: 'duration', label: t('Median duration'), cellClassName: 'cell-nowrap', defaultHidden: true, headerTitle: t('Median attempt duration.'), render: (r) => formatDurationMs(r.medianDurationMs) },
  ];

  const totals = summary?.totals;

  return (
    <div>
      <PageHeader
        title={t('Reliability')}
        subtitle={t('How each model does per employee: completion, failure kinds, repairs, tier-ups and the Unclassified rate, from recorded stage outcomes.')}
      />
      <ErrorModal error={error} onClose={() => setError('')} />

      {gateState === 'ready' && gate && (
        <div className="card" style={{ marginBottom: '1rem' }} data-testid="gate-report">
          <h3 style={{ marginTop: 0 }} title={t('The newest acceptance gate report uploaded to this Admiral.')}>
            {t('Latest gate report')} <span className={`tag ${gate.passed ? 'passed' : 'failed'}`}>{gate.passed ? t('Passed') : t('Failed')}</span>
          </h3>
          <p className="text-dim" style={{ margin: '0.25rem 0' }}>
            {t('Finished {{time}}', { time: formatDateTime(gate.finishedUtc) })}
            {gate.armadaVersion ? ` · ${t('Armada {{version}}', { version: gate.armadaVersion })}` : ''}
            {gate.pipelines.length > 0 ? ` · ${t('{{count}} pipelines', { count: gate.pipelines.length })}` : ''}
          </p>
          {gate.measures.length > 0 && (
            <div className="table-wrap">
              <table className="table">
                <thead><tr><th>{t('Measure')}</th><th>{t('Value')}</th><th>{t('Threshold')}</th><th>{t('Status')}</th></tr></thead>
                <tbody>
                  {gate.measures.map(m => (
                    <tr key={m.id} title={m.detail || undefined}>
                      <td>{m.name}</td>
                      <td className="cell-nowrap">{m.value}</td>
                      <td className="cell-nowrap text-dim">{m.threshold}</td>
                      <td className="cell-nowrap"><span className={`tag ${m.status.toLowerCase()}`}>{t(statusName(m.status))}</span></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
      {gateState === 'none' && (
        <p className="text-dim" data-testid="gate-report-none">{t('No gate report has been uploaded yet. The gate runner uploads one after each run.')}</p>
      )}

      {totals && (
        <p style={{ margin: '0.5rem 0' }} data-testid="reliability-totals">
          {t('{{attempts}} attempts, {{completion}} completed, {{repairs}} repairs, {{tierUps}} tier-ups, {{unclassified}} unclassified', {
            attempts: totals.attempts.toLocaleString(), completion: formatRate(totals.completionRate, totals.attempts),
            repairs: totals.repairs.toLocaleString(), tierUps: totals.tierUps.toLocaleString(), unclassified: formatRate(totals.unclassifiedRate, totals.attempts),
          })}
          {summary?.truncated && <span className="text-dim" title={t('The window held more outcomes than the Admiral reads at once; narrow the window or filters for exact totals.')}> {t('(partial)')}</span>}
        </p>
      )}

      <DataTable
        tableKey="reliability"
        columns={columns}
        rows={summary?.rows ?? []}
        rowKey={(r) => `${r.model}|${r.employeeName}`}
        sort={sort}
        pagination={{
          pageNumber, pageSize, totalPages: pageCount(summary?.totalRecords, pageSize), totalRecords: summary?.totalRecords || 0,
          onPageChange: (p) => setPageNumber(p),
          onPageSizeChange: (size) => { setPageSize(size); setPageNumber(1); },
        }}
        onRefresh={load}
        refreshTitle={t('Reload the reliability summary now.')}
        loading={loading}
        ariaLabel={t('Reliability per model and employee')}
        toolbarExtra={(
          <>
            <label className="cell-nowrap" style={{ display: 'inline-flex', alignItems: 'center', gap: '0.35rem' }} title={t('How far back the summary reads outcomes.')}>
              {t('Window')}{' '}
              <select aria-label={t('Window')} value={days} onChange={e => { setDays(Number(e.target.value)); setPageNumber(1); }}>
                {RELIABILITY_WINDOWS.map(d => <option key={d} value={d}>{t('{{count}} days', { count: d })}</option>)}
              </select>
            </label>
            <label className="cell-nowrap" style={{ display: 'inline-flex', alignItems: 'center', gap: '0.35rem' }} title={t('Include captain evaluation and battery runs, which are left out by default.')}>
              <input type="checkbox" checked={includeEvaluation} onChange={e => { setIncludeEvaluation(e.target.checked); setPageNumber(1); }} /> {t('Include evaluations')}
            </label>
          </>
        )}
        emptyMessage={t('No stage outcomes match the current filters.')}
        placeholder={summary || error ? undefined : <LoadingIndicator compact label={t('Loading...')} />}
      />
    </div>
  );
}
