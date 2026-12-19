import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import type { InsightRow, InsightTable } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { insightPart, insightRowHref, insightRowName, insightText, RELEASE_END_LABEL, TIER_END_LABEL, WINDOW_LABEL } from '../../lib/insights';
import type { InsightWords } from '../../lib/useInsights';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { useBucketLabel } from './chartParts';

interface InsightsTableProps {
  table: InsightTable;
  words: InsightWords;
  /** Already translated. */
  label: string;
  /** What the rows are, already translated, such as "Employee". */
  rowLabel: string;
  /** Columns that start hidden. */
  hidden?: readonly string[];
  /** Names of ids that a row's group holds, such as a login or a manager. */
  nameOf?: (id: string) => string | null;
}

/** Any table of Insights, with every value in words: its counts, its interval, or why there is none. */
export default function InsightsTable({ table, words, label, rowLabel, hidden = [], nameOf }: InsightsTableProps) {
  const { t } = useLocale();
  const bucketLabel = useBucketLabel();
  const [sort, setSort] = useState<{ field: string; dir: 'asc' | 'desc' } | null>(null);
  const [showIdle, setShowIdle] = useState(false);
  // A long list of people of whom most did nothing hides the few who did. The count stays, and one press shows them.
  const idle = useMemo(() => (PEOPLE_TABLES.has(table.id) ? table.rows.filter(isIdle).length : 0), [table]);
  const foldable = idle >= FOLD_FROM && idle < table.rows.length;
  const folded = foldable && !showIdle;
  const rows = useMemo(() => {
    const shown = folded ? table.rows.filter((row) => !isIdle(row)) : table.rows;
    if (!sort) return shown;
    const side = sort.dir === 'asc' ? 1 : -1;
    const read = (row: InsightRow) => row.values[sort.field]?.value ?? null;
    return [...shown].sort((a, b) => {
      if (sort.field === 'name') return side * (a.name ?? a.key).localeCompare(b.name ?? b.key);
      const [left, right] = [read(a), read(b)];
      // A row without a number goes last either way: it is not the lowest.
      if (left === null || right === null) return left === right ? 0 : left === null ? 1 : -1;
      return side * (left - right);
    });
  }, [table.rows, sort, folded]);
  const stacked = table.rows.some((row) => row.bucket && row.group && row.bucket === row.key);
  const timed = table.rows.some((row) => row.bucket);
  const grouped = !stacked && table.rows.some((row) => row.group);
  const measure = table.columns[0] ?? '';
  const heat = table.id === 'heatmap';

  const group = (row: InsightRow) => {
    const id = row.group ?? '';
    if (!id) return '-';
    if (table.id === 'releases') return t(RELEASE_END_LABEL[id] ?? id);
    if (table.id === 'allowance') return t(WINDOW_LABEL[id] ?? id);
    const name = nameOf?.(id) ?? null;
    const href = insightRowHref(table.id, id);
    return name ? (href ? <Link to={href}>{name}</Link> : name) : t(id);
  };
  const first = (row: InsightRow) => {
    if (stacked || (timed && !row.name)) return bucketLabel(row.bucket!);
    if (heat) return `${row.key}:00`;
    const name = table.id === 'tier_regret' ? t(TIER_END_LABEL[row.key] ?? row.key) : insightRowName(t, table, row);
    const href = table.id === 'retunes' ? (row.group ? `/employees/${encodeURIComponent(row.group)}?tab=history` : null) : insightRowHref(table.id, row.key);
    return href && row.name ? <Link to={href}>{name}</Link> : name;
  };

  const columns: DataTableColumn<InsightRow>[] = [
    { key: 'name', label: stacked ? t('Date') : heat ? t('Hour') : rowLabel, required: true, sortKey: stacked || (timed && !table.rows[0]?.name) ? undefined : 'name', render: first },
    ...(stacked ? [{ key: 'part', label: t('Part'), render: (row: InsightRow) => (row.name ? insightRowName(t, table, row) : insightPart(t, measure, row.group ?? '')) }] : []),
    ...(grouped ? [{ key: 'group', label: GROUP_LABEL[table.id] ? t(GROUP_LABEL[table.id]) : t('Group'), render: group }] : []),
    ...(timed && !stacked && table.rows[0]?.name ? [{ key: 'day', label: t('Date'), cellClassName: 'cell-nowrap', render: (row: InsightRow) => (row.bucket ? bucketLabel(row.bucket) : '-') }] : []),
    ...table.columns.map((id) => ({
      key: id, label: words.name(id), headerTitle: words.text(id) || undefined, sortKey: id, defaultHidden: hidden.includes(id),
      cellClassName: (row: InsightRow) => (row.values[id]?.value == null ? 'text-dim' : undefined), render: (row: InsightRow) => insightText(t, row.values[id]),
    })),
  ];

  return (
    <>
      <DataTable
        tableKey={`insights-${table.id}-${table.columns.join('-').length}`} columns={columns} rows={rows} rowKey={(row) => `${row.key}|${row.group ?? ''}|${row.bucket ?? ''}`} ariaLabel={label} recordCount={table.totalRows}
        sort={{ field: sort?.field ?? '', dir: sort?.dir ?? 'desc', onSort: (field) => setSort((held) => ({ field, dir: held?.field === field ? (held.dir === 'asc' ? 'desc' : 'asc') : field === 'name' ? 'asc' : 'desc' })) }}
        emptyMessage={t('Nothing in this time.')}
      />
      {foldable && (
        <p className="insight-note"><button type="button" className="btn btn-sm" aria-expanded={!folded} onClick={() => setShowIdle(folded)}>
          {folded ? t('{count, plural, one {Show one more with nothing in this time} other {Show # more with nothing in this time}}', { count: idle }) : t('Hide those with nothing in this time')}
        </button></p>
      )}
      {table.dropped > 0 && <p className="text-dim insight-note">{t('{count, plural, one {One more row is not shown.} other {# more rows are not shown.}} Filter, or save the table as a file to see all.', { count: table.dropped })}</p>}
    </>
  );
}

/** Tables with a row for everybody, also for who did nothing. */
const PEOPLE_TABLES = new Set(['by_employee', 'by_author', 'by_subtree']);
const FOLD_FROM = 3;

/** Whether everything that was counted in a row is zero. A row that only lacks numbers is not idle: nobody knows. */
function isIdle(row: InsightRow): boolean {
  const counted = Object.values(row.values).filter((value) => !value.unavailable);
  return counted.length > 0 && counted.every((value) => !value.numerator && !value.denominator && !value.value);
}

/** What the group of a row is, by table. */
const GROUP_LABEL: Record<string, string> = { by_employee: 'Manager', by_author: 'Manager', by_subtree: 'Reports to', allowance: 'Window', allowance_share: 'Login', releases: 'Result', tier_regret: 'First sent to', retunes: 'Employee', heatmap: 'Day' };
