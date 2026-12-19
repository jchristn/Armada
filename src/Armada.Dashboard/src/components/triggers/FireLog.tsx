import { useCallback, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateTriggerFires, getTriggerFire } from 'armada-ai-client';
import type { PageParams, TriggerFire, TriggerFireOutcome } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { formatBytes } from '../../lib/format';
import { lineageHref } from '../../lib/lineages';
import { FIRE_OUTCOME_TEXT, FIRE_RESULT_TEXT, startedHref } from '../../lib/triggers';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import DialogShell from '../shared/DialogShell';
import { ErrorState, LoadingState } from '../shared/StateBlocks';

/** Everything that arrived at a trigger: how it was answered and what it started. `version` reloads it. */
export default function FireLog({ triggerId, version }: { triggerId: string; version: number }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const [outcome, setOutcome] = useState<TriggerFireOutcome | ''>('');
  const read = useCallback((page: PageParams) => enumerateTriggerFires(triggerId, page, outcome ? { outcome } : undefined), [triggerId, outcome, version]); // eslint-disable-line react-hooks/exhaustive-deps
  const table = useServerTable(read, 'trigger-fires', t('The log could not be read.'));
  useLiveRefresh(['trigger.', 'wake.'], () => void table.reload());
  const [shown, setShown] = useState<TriggerFire | null>(null);
  const [problem, setProblem] = useState('');

  function open(fire: TriggerFire) {
    setShown(fire);
    setProblem('');
    getTriggerFire(triggerId, fire.id).then((full) => setShown((current) => (current?.id === full.id ? { ...full, payload: full.payload ?? '' } : current))).catch((err: unknown) => setProblem(apiErrorMessage(err, t('What arrived could not be read.'))));
  }

  const outcomeName = (fire: TriggerFire) => t(FIRE_OUTCOME_TEXT[fire.outcome]?.name ?? fire.outcome);
  const result = (fire: TriggerFire) => (fire.result ? t(FIRE_RESULT_TEXT[fire.result] ?? fire.result) : '-');
  const columns: DataTableColumn<TriggerFire>[] = [
    { key: 'when', label: t('When'), required: true, cellClassName: 'cell-nowrap', cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => <><button type="button" className="btn-link" onClick={(event) => { event.stopPropagation(); open(row); }}>{formatRelativeTime(row.createdUtc)}</button>{row.isTest && <> <span className="tag">{t('Test')}</span></>}</> },
    { key: 'what', label: t('What arrived'), cellClassName: 'truncate-cell', render: (row) => <><span className="truncate-text" title={row.summary ?? undefined}>{row.summary || row.eventName || '-'}</span>{row.summary && row.eventName && <div className="text-dim mono">{[row.eventName, row.action].filter(Boolean).join(' ')}</div>}</> },
    { key: 'outcome', label: t('Answer'), cellTitle: (row) => t(FIRE_OUTCOME_TEXT[row.outcome]?.detail ?? ''), render: (row) => <span className={`tag fire-${row.outcome.toLowerCase()}`}>{outcomeName(row)}</span> },
    { key: 'result', label: t('Result'), cellTitle: (row) => row.resultMessage ?? undefined, interactive: true, render: (row) => { const href = startedHref(row); return href ? <Link to={href}>{result(row)}</Link> : result(row); } },
    { key: 'lineage', label: t('Lineage'), interactive: true, defaultHidden: true, cellClassName: 'mono table-id-cell', render: (row) => (row.lineageId ? <Link to={lineageHref(row.lineageId)}>{row.lineageId}</Link> : '-') },
  ];
  const started = shown ? startedHref(shown) : null;

  return (
    <>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="trigger-fires" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={open} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Log')}
        toolbarExtra={(
          <label className="table-toolbar-check">{t('Show')}{' '}
            <select className="filter-select" value={outcome} onChange={(event) => setOutcome(event.target.value as TriggerFireOutcome | '')}>
              <option value="">{t('All')}</option>
              {(Object.keys(FIRE_OUTCOME_TEXT) as TriggerFireOutcome[]).map((value) => <option key={value} value={value}>{t(FIRE_OUTCOME_TEXT[value].name)}</option>)}
            </select>
          </label>
        )}
        emptyMessage={outcome ? t('Nothing matches this filter.') : t('Nothing has arrived yet. Use Test to try it.')} />
      {shown && (
        <DialogShell open size="lg" title={t('What arrived')} subtitle={formatDateTime(shown.createdUtc)} onClose={() => setShown(null)} footer={<button type="button" className="btn" onClick={() => setShown(null)}>{t('Close')}</button>}>
          <dl className="approval-facts">
            <div><dt>{t('Answer')}</dt><dd><strong>{outcomeName(shown)}</strong>. {t(FIRE_OUTCOME_TEXT[shown.outcome]?.detail ?? '')}</dd></div>
            <div><dt>{t('Result')}</dt><dd>{result(shown)}{shown.resultMessage && `: ${shown.resultMessage}`} {started && <Link to={started}>{t('Open what it started')}</Link>}</dd></div>
            {shown.eventName && <div><dt>{t('Event')}</dt><dd className="mono">{[shown.eventName, shown.action].filter(Boolean).join(' ')}</dd></div>}
            {shown.sourceId && <div><dt>{t('Source')}</dt><dd>{shown.sourceId}</dd></div>}
            <div><dt>{t('Size')}</dt><dd>{formatBytes(shown.payloadBytes)}</dd></div>
            {shown.lineageId && <div><dt>{t('Lineage')}</dt><dd><Link className="mono" to={lineageHref(shown.lineageId)}>{shown.lineageId}</Link></dd></div>}
          </dl>
          {problem ? <ErrorState message={problem} onRetry={() => open(shown)} /> : shown.payload == null ? <LoadingState /> : shown.payload === '' ? <p className="text-dim">{t('The text was not kept.')}</p> : <pre className="text-diff" tabIndex={0} aria-label={t('What arrived')}>{shown.payload}</pre>}
        </DialogShell>
      )}
    </>
  );
}
