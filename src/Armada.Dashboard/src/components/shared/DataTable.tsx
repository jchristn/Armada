import { Fragment, useLayoutEffect, useRef, type ReactNode } from 'react';
import { useIsMember } from '../../context/MemberContext';
import { useLocale } from '../../context/LocaleContext';
import { isGeneratedTitle } from '../../i18n/tooltipBackfill';
import { useColumnVisibility } from '../../lib/useColumnVisibility';
import AutoRefreshSelect from './AutoRefreshSelect';
import ColumnChooser from './ColumnChooser';
import Pagination from './Pagination';
import RefreshButton from './RefreshButton';
import LoadingIndicator from './LoadingIndicator';

export interface DataTableColumn<T> {
  /** Stable key: persisted in the column choice and set as `data-col` on the header and cells. */
  key: string;
  /** Already-translated label, shown in the header (unless `header` is set) and in the column chooser. */
  label: string;
  /** Custom header content (defaults to `label`). */
  header?: ReactNode;
  /** Already-translated header tooltip. */
  headerTitle?: string;
  /** Sort field passed to `sort.onSort`; the header becomes a sort button with aria-sort. */
  sortKey?: string;
  /** Identity column (name, ID, or the table's primary identifier): always shown, locked in the chooser. */
  required?: boolean;
  /** Hidden until the user turns it on in the chooser. */
  defaultHidden?: boolean;
  /** Utility column (row actions, expanders, unlabeled controls): always shown and not listed in the chooser. */
  fixed?: boolean;
  /** Content of this column's cell in the filter row (the row appears when any visible column has one). */
  filter?: ReactNode;
  /** Called when the user hides this column, so a filter it holds stops applying invisibly. */
  clearFilter?: () => void;
  render: (row: T, index: number) => ReactNode;
  /** Class on both the header and the cells. */
  className?: string;
  headerClassName?: string;
  cellClassName?: string | ((row: T) => string | undefined);
  cellTitle?: (row: T) => string | undefined;
  /** Clicks inside the cell do not trigger `onRowClick` (buttons, links, menus). */
  interactive?: boolean;
}

export interface DataTablePagination {
  pageNumber: number;
  pageSize: number;
  totalPages: number;
  totalRecords: number;
  totalMs?: number;
  onPageChange: (page: number) => void;
  onPageSizeChange: (size: number) => void;
  /** True while the first page loads (the table's own `loading` with no rows also counts). */
  loading?: boolean;
}

export interface DataTableSort {
  field: string;
  dir: 'asc' | 'desc';
  onSort: (field: string) => void;
}

export interface DataTableSelection<T> {
  /** The actions on the chosen rows need administrator rights, so a member gets no boxes to tick. */
  adminOnly?: boolean;
  isSelected: (row: T) => boolean;
  onToggle: (row: T) => void;
  allSelected: boolean;
  onToggleAll: (checked: boolean) => void;
  /** Already-translated label for the select-all checkbox. */
  selectAllLabel: string;
  /** Already-translated label for a row checkbox. */
  rowLabel: (row: T) => string;
  /** Rows for which this returns false get a disabled checkbox. Default: every row. */
  isSelectable?: (row: T) => boolean;
}

export interface DataTableProps<T> {
  /** Persistence key for the column choice (`armada_columns_<tableKey>`); unique per table. */
  tableKey: string;
  columns: DataTableColumn<T>[];
  rows: T[];
  rowKey: (row: T) => string;
  onRowClick?: (row: T) => void;
  /** Rows for which this returns false are not clickable (no pointer, no onRowClick). Default: all rows. */
  isRowClickable?: (row: T) => boolean;
  rowClassName?: (row: T) => string | undefined;
  rowTitle?: (row: T) => string | undefined;
  /** Extra content rendered after a row (an expanded detail row); receives the visible column count. */
  renderRowDetail?: (row: T, colSpan: number) => ReactNode;
  selection?: DataTableSelection<T>;
  sort?: DataTableSort;
  /** Shown in a full-width row when `rows` is empty. */
  emptyMessage?: ReactNode;
  /** Replaces the table (the toolbar stays), e.g. a loading indicator or an empty-state card. */
  placeholder?: ReactNode;
  /**
   * True while the rows are being loaded. With no rows yet the table shows a loading indicator instead of its empty
   * message, and the record count waits; with rows (a refresh) the rows stay and the table is marked busy.
   */
  loading?: boolean;
  /** Pager in the toolbar; without it the toolbar shows the record count only. */
  pagination?: DataTablePagination;
  /** Record count shown when there is no pager (defaults to rows.length); null hides it. */
  recordCount?: number | null;
  autoRefresh?: { seconds: number; onChange: (seconds: number) => void };
  onRefresh?: () => Promise<void>;
  /** Refresh button tooltip (a catalog key; RefreshButton translates it). */
  refreshTitle?: string;
  /** Extra toolbar content shown before the column chooser. */
  toolbarExtra?: ReactNode;
  /** Bump when the table's default-hidden columns change (see resolveHiddenColumns). */
  columnsVersion?: number;
  className?: string;
  wrapClassName?: string;
  /** Already-translated accessible name for the table. */
  ariaLabel?: string;
  busy?: boolean;
}

/** Marks a title DataTable set itself (so it can keep it in step with the text, and never touches a page's own). */
const AUTO_TITLE_ATTR = 'data-auto-title';

/**
 * Names and links rendered directly in a cell (`td > a`, `td > strong`) are kept on one line and truncate with an
 * ellipsis (App.css, `.data-table td > a`). Give each one a title holding its full text so a truncated value is
 * always available as a tooltip. Elements that already carry a title keep it.
 */
export function syncNameTitles(root: HTMLElement | null): void {
  if (!root) return;
  for (const el of Array.from(root.querySelectorAll<HTMLElement>('td > a, td > strong'))) {
    const text = (el.textContent ?? '').trim();
    const auto = el.hasAttribute(AUTO_TITLE_ATTR);
    // A title the global tooltip backfill generated (data-tooltip-generated) is replaceable; a page's own is not.
    if (el.hasAttribute('title') && !auto && !isGeneratedTitle(el)) continue;
    if (!text) {
      if (auto) { el.removeAttribute('title'); el.removeAttribute(AUTO_TITLE_ATTR); }
      continue;
    }
    if (el.getAttribute('title') !== text) el.setAttribute('title', text);
    el.setAttribute(AUTO_TITLE_ATTR, '');
  }
}

function sortIndicator(active: boolean, dir: 'asc' | 'desc'): string {
  if (!active) return '\u21C5';
  return dir === 'asc' ? '\u25B2' : '\u25BC';
}

/**
 * The dashboard's table. Every tabular view renders through it so they share one toolbar and one set of rules:
 *
 * - Toolbar (one row): record count on the left; extra tools, the column chooser, auto-refresh, refresh, and the
 *   pager on the right.
 * - Column chooser: users show or hide columns; the choice persists per `tableKey` (see useColumnVisibility).
 *   Required (identity) columns and fixed utility columns are always shown.
 * - Sortable headers are buttons with aria-sort; an optional filter row and selection column.
 */
export default function DataTable<T>(props: DataTableProps<T>) {
  const {
    tableKey, columns, rows, rowKey, onRowClick, isRowClickable, rowClassName, rowTitle, renderRowDetail, selection: offered, sort,
    emptyMessage, placeholder, pagination, recordCount, autoRefresh, onRefresh, refreshTitle, toolbarExtra,
    columnsVersion = 0, className, wrapClassName, ariaLabel, busy: busyProp, loading = false,
  } = props;
  const { t } = useLocale();
  const member = useIsMember();
  const selection = offered?.adminOnly && member ? undefined : offered;
  const tableRef = useRef<HTMLTableElement>(null);
  // After every render: cell contents may change without the row set changing (live refresh).
  useLayoutEffect(() => { syncNameTitles(tableRef.current); });
  const visibility = useColumnVisibility(
    tableKey,
    columns.map((c) => ({ key: c.key, required: c.required || c.fixed, defaultHidden: c.defaultHidden })),
    columnsVersion,
  );

  const visible = columns.filter((c) => visibility.isVisible(c.key));
  const choosable = columns.filter((c) => !c.fixed);
  const showChooser = choosable.some((c) => !c.required);
  const colSpan = visible.length + (selection ? 1 : 0);
  const hasFilters = visible.some((c) => c.filter !== undefined);

  function toggleColumn(key: string) {
    const column = columns.find((c) => c.key === key);
    if (column && visibility.isVisible(key)) column.clearFilter?.();
    visibility.toggle(key);
  }

  function resetColumns() {
    for (const column of columns) {
      if (column.defaultHidden && visibility.isVisible(column.key)) column.clearFilter?.();
    }
    visibility.reset();
  }

  const tools = (
    <>
      {toolbarExtra}
      {showChooser && (
        <ColumnChooser
          options={choosable.map((c) => ({ key: c.key, label: c.label, required: c.required }))}
          isVisible={visibility.isVisible}
          onToggle={toggleColumn}
          onReset={resetColumns}
          isDefault={visibility.isDefault}
        />
      )}
      {autoRefresh && <AutoRefreshSelect seconds={autoRefresh.seconds} onChange={autoRefresh.onChange} />}
      {onRefresh && <RefreshButton onRefresh={onRefresh} title={refreshTitle} />}
    </>
  );
  const hasTools = Boolean(toolbarExtra || showChooser || autoRefresh || onRefresh);
  const firstLoad = loading && rows.length === 0;
  const busy = busyProp || loading;
  // While the first page loads there is no count to show yet (a 0 would read as "nothing here").
  const count = firstLoad ? null : recordCount === undefined ? rows.length : recordCount;

  const toolbar = pagination ? (
    <Pagination {...pagination} tools={hasTools ? tools : undefined} loading={firstLoad || pagination.loading} />
  ) : (count !== null || hasTools) ? (
    <div className="pagination-bar data-table-toolbar">
      <div className="pagination-info">
        {count !== null && (
          <span className="pagination-records" title={t('Number of rows in this list, after any filters.')}>
            {t(count === 1 ? '{{count}} record' : '{{count}} records', { count: count.toLocaleString() })}
          </span>
        )}
      </div>
      {hasTools && <div className="pagination-controls"><div className="table-tools">{tools}</div></div>}
    </div>
  ) : null;

  function cellClass(column: DataTableColumn<T>, row: T): string | undefined {
    const extra = typeof column.cellClassName === 'function' ? column.cellClassName(row) : column.cellClassName;
    const joined = [column.className, extra].filter(Boolean).join(' ');
    return joined || undefined;
  }

  function headerContent(column: DataTableColumn<T>): ReactNode {
    const content = column.header ?? column.label;
    if (!column.sortKey || !sort) return content;
    const active = sort.field === column.sortKey;
    const sortHint = active
      ? (sort.dir === 'asc' ? t('Sorted ascending; click to sort descending.') : t('Sorted descending; click to sort ascending.'))
      : t('Click to sort by this column.');
    return (
      <button type="button" className="th-sort-btn" title={column.headerTitle ? `${column.headerTitle} ${sortHint}` : sortHint} onClick={() => sort.onSort(column.sortKey!)}>
        {content}
        <span aria-hidden="true" className={`th-sort-icon${active ? ' th-sort-active' : ''}`}>{sortIndicator(active, sort.dir)}</span>
      </button>
    );
  }

  function ariaSort(column: DataTableColumn<T>): 'ascending' | 'descending' | 'none' | undefined {
    if (!column.sortKey || !sort) return undefined;
    if (sort.field !== column.sortKey) return 'none';
    return sort.dir === 'asc' ? 'ascending' : 'descending';
  }

  return (
    <div className="data-table" data-table={tableKey}>
      {toolbar}
      {placeholder ?? (
        <div className={`table-wrap${wrapClassName ? ` ${wrapClassName}` : ''}`} aria-busy={busy || undefined}>
          <table ref={tableRef} className={className} aria-label={ariaLabel}>
            <thead>
              <tr>
                {selection && (
                  <th className="col-checkbox" scope="col">
                    <input
                      type="checkbox"
                      checked={selection.allSelected}
                      aria-label={selection.selectAllLabel}
                      title={selection.selectAllLabel}
                      onChange={(e) => selection.onToggleAll(e.target.checked)}
                    />
                  </th>
                )}
                {visible.map((column) => (
                  <th
                    key={column.key}
                    scope="col"
                    data-col={column.key}
                    aria-sort={ariaSort(column)}
                    title={column.sortKey && sort ? undefined : column.headerTitle}
                    className={[column.className, column.headerClassName].filter(Boolean).join(' ') || undefined}
                  >
                    {headerContent(column)}
                  </th>
                ))}
              </tr>
              {hasFilters && (
                <tr className="column-filter-row">
                  {selection && <td />}
                  {visible.map((column) => <td key={column.key} data-col={column.key} data-label={column.filter ? column.label : undefined}>{column.filter}</td>)}
                </tr>
              )}
            </thead>
            <tbody>
              {rows.map((row, index) => {
                const id = rowKey(row);
                const clickable = Boolean(onRowClick) && (isRowClickable ? isRowClickable(row) : true);
                const rowClasses = [clickable ? 'clickable' : '', rowClassName?.(row) ?? ''].filter(Boolean).join(' ');
                return (
                  <Fragment key={id}>
                    <tr className={rowClasses || undefined} title={rowTitle?.(row)} onClick={clickable ? () => onRowClick!(row) : undefined}>
                      {selection && (
                        <td className="col-checkbox" onClick={(e) => e.stopPropagation()}>
                          <input
                            type="checkbox"
                            disabled={selection.isSelectable ? !selection.isSelectable(row) : undefined}
                            checked={selection.isSelected(row)}
                            aria-label={selection.rowLabel(row)}
                            title={selection.rowLabel(row)}
                            onChange={() => selection.onToggle(row)}
                          />
                        </td>
                      )}
                      {visible.map((column) => (
                        <td
                          key={column.key}
                          data-col={column.key}
                          data-label={column.label || undefined}
                          className={cellClass(column, row)}
                          title={column.cellTitle?.(row)}
                          onClick={column.interactive ? (e) => e.stopPropagation() : undefined}
                        >
                          {column.render(row, index)}
                        </td>
                      ))}
                    </tr>
                    {renderRowDetail?.(row, colSpan)}
                  </Fragment>
                );
              })}
              {firstLoad && (
                <tr className="data-table-loading"><td colSpan={colSpan}><LoadingIndicator compact label={t('Loading...')} /></td></tr>
              )}
              {!firstLoad && rows.length === 0 && emptyMessage !== undefined && (
                <tr className="data-table-empty"><td colSpan={colSpan} className="text-dim">{emptyMessage}</td></tr>
              )}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
