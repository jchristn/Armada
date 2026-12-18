import { useCallback, useEffect, useMemo, useRef, useState, type KeyboardEvent } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { apiErrorMessage, getOrganizationTree } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { OrganizationTreeNode } from 'armada-ai-client/types/models';
import DutyBadges from '../components/employees/DutyBadges';
import PageHeader from '../components/shared/PageHeader';
import RefreshButton from '../components/shared/RefreshButton';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import StatusBadge from '../components/shared/StatusBadge';
import { useLocale } from '../context/LocaleContext';
import { DUTY_EXPLANATION } from '../lib/duties';
import { EMPLOYEE_STATUS_TEXT, employeeHref, managerIds, organizationRows, teamSize } from '../lib/employees';
import { useLiveRefresh } from '../lib/useLiveRefresh';

/** Ids of the managers above an employee, or an empty list when it is not in the trees. */
function managersAbove(trees: readonly OrganizationTreeNode[], employeeId: string): string[] {
  for (const node of trees) {
    if (node.employee.id === employeeId) return [];
    const below = managersAbove(node.reports, employeeId);
    if (below.length > 0 || node.reports.some((report) => report.employee.id === employeeId)) return [node.employee.id, ...below];
  }
  return [];
}

/**
 * Organization > Org Chart: who reports to whom, read-only. It is a tree for the keyboard and for screen readers: the
 * up and down keys move, left and right close and open a team, Enter opens the employee.
 */
export default function OrgChart() {
  const { t } = useLocale();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const wanted = searchParams.get('employee');
  const [trees, setTrees] = useState<OrganizationTreeNode[]>([]);
  const [collapsed, setCollapsed] = useState<ReadonlySet<string>>(new Set());
  const [focusedId, setFocusedId] = useState<string | null>(null);
  const [showRetired, setShowRetired] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const rowRefs = useRef(new Map<string, HTMLLIElement>());
  const shownRef = useRef<string | null>(null);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const result = await listAll(getOrganizationTree, { includeRetired: showRetired });
      setTrees(result.objects);
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Failed to load the org chart.')));
    } finally {
      setLoading(false);
    }
  }, [showRetired, t]);

  useEffect(() => { void load(); }, [load]);
  useLiveRefresh(['employee.'], () => void load());

  const rows = useMemo(() => organizationRows(trees, collapsed), [trees, collapsed]);
  const total = useMemo(() => trees.reduce((sum, node) => sum + 1 + teamSize(node), 0), [trees]);
  const activeId = rows.some((row) => row.node.employee.id === focusedId) ? focusedId : rows[0]?.node.employee.id ?? null;

  const focusRow = useCallback((id: string) => {
    setFocusedId(id);
    const row = rowRefs.current.get(id);
    row?.focus();
    row?.scrollIntoView?.({ block: 'nearest' });
  }, []);

  // "Show in Org Chart" names an employee: open the teams above it, then move to it once.
  useEffect(() => {
    if (!wanted || shownRef.current === wanted || trees.length === 0) return;
    const above = managersAbove(trees, wanted);
    if (above.some((id) => collapsed.has(id))) {
      setCollapsed(new Set([...collapsed].filter((id) => !above.includes(id))));
      return;
    }
    if (!rowRefs.current.has(wanted)) return;
    shownRef.current = wanted;
    focusRow(wanted);
  }, [collapsed, focusRow, rows, trees, wanted]);

  function toggle(id: string) {
    const next = new Set(collapsed);
    if (!next.delete(id)) next.add(id);
    setCollapsed(next);
  }

  function handleKey(event: KeyboardEvent<HTMLUListElement>) {
    const index = rows.findIndex((row) => row.node.employee.id === activeId);
    const row = rows[index];
    if (!row || event.altKey || event.ctrlKey || event.metaKey) return;
    const id = row.node.employee.id;
    const move = (target: string | null | undefined) => { if (target) focusRow(target); };
    switch (event.key) {
      case 'ArrowDown': move(rows[index + 1]?.node.employee.id); break;
      case 'ArrowUp': move(rows[index - 1]?.node.employee.id); break;
      case 'Home': move(rows[0].node.employee.id); break;
      case 'End': move(rows[rows.length - 1].node.employee.id); break;
      case 'ArrowRight':
        if (row.node.reports.length === 0) break;
        if (row.expanded) move(rows[index + 1]?.node.employee.id);
        else toggle(id);
        break;
      case 'ArrowLeft':
        if (row.expanded) toggle(id);
        else move(row.parentId);
        break;
      case 'Enter': case ' ': navigate(employeeHref(id)); break;
      default: return;
    }
    event.preventDefault();
  }

  const managers = useMemo(() => managerIds(trees), [trees]);
  return (
    <div>
      <PageHeader title={t('Org Chart')} subtitle={t('Who reports to whom. Work goes down the chart; questions and reports go up it. Change an employee\'s manager on its own page.')}
        actions={(
          <>
            <label className="table-toolbar-check" title={t('Also show employees that are retired and take no new work.')}><input type="checkbox" checked={showRetired} onChange={(e) => setShowRetired(e.target.checked)} /> {t('Show retired')}</label>
            <button type="button" className="btn btn-sm" disabled={managers.length === 0 || collapsed.size === 0} onClick={() => setCollapsed(new Set())}>{t('Expand all')}</button>
            <button type="button" className="btn btn-sm" disabled={managers.length === 0 || managers.every((id) => collapsed.has(id))} onClick={() => setCollapsed(new Set(managers))}>{t('Collapse all')}</button>
            <RefreshButton onRefresh={load} title={t('Load the org chart again.')} />
          </>
        )} />
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      {loading && trees.length === 0 && !error ? <LoadingState />
        : trees.length === 0 && !error
          ? <EmptyState title={t('No employees yet')} actions={<Link className="btn btn-primary" to="/organization?tab=employees">{t('Open Employees')}</Link>}>{t('Create an employee, then give it a manager to place it in the chart.')}</EmptyState>
          : trees.length > 0 && (
            <div className="card org-chart">
              <p className="text-dim org-chart-summary">{t('{count, plural, one {# employee} other {# employees}}', { count: total })}. {t(DUTY_EXPLANATION)}</p>
              <ul role="tree" aria-label={t('Org Chart')} className="org-chart-tree" onKeyDown={handleKey}>
                {rows.map((row) => {
                  const { employee } = row.node;
                  const team = teamSize(row.node);
                  return (
                    <li key={employee.id} role="treeitem" aria-level={row.depth + 1} aria-posinset={row.position} aria-setsize={row.siblings}
                      aria-expanded={row.node.reports.length > 0 ? row.expanded : undefined} aria-selected={employee.id === activeId} tabIndex={employee.id === activeId ? 0 : -1}
                      ref={(element) => { if (element) rowRefs.current.set(employee.id, element); else rowRefs.current.delete(employee.id); }}
                      className={`org-chart-row${employee.id === wanted ? ' org-chart-wanted' : ''}`} style={{ paddingInlineStart: `${0.5 + row.depth * 1.5}rem` }}
                      onFocus={() => setFocusedId(employee.id)} onClick={() => navigate(employeeHref(employee.id))}>
                      {row.node.reports.length > 0
                        ? (
                          <span className={`org-chart-toggle${row.expanded ? ' open' : ''}`} aria-hidden="true" title={t(row.expanded ? 'Close this team' : 'Open this team')}
                            onClick={(event) => { event.stopPropagation(); focusRow(employee.id); toggle(employee.id); }}>
                            <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round"><path d="m9 6 6 6-6 6" /></svg>
                          </span>
                        )
                        : <span className="org-chart-toggle" aria-hidden="true" />}
                      <Link to={employeeHref(employee.id)} tabIndex={-1} onClick={(event) => event.stopPropagation()}>{employee.name}</Link>
                      {employee.title && <span className="text-dim">{employee.title}</span>}
                      <span className="sr-only">{t('Duties')}: </span>
                      <DutyBadges duties={employee.duties} />
                      {employee.status !== 'Active' && <StatusBadge status={employee.status} title={t(EMPLOYEE_STATUS_TEXT[employee.status] ?? '')} />}
                      {row.depth === 0 && !employee.parentEmployeeId && <span className="text-dim">{t('answers to a person')}</span>}
                      {row.depth === 0 && employee.parentEmployeeId && <span className="text-dim">{t('reports to somebody you may not see')}</span>}
                      {team > 0 && !row.expanded && <span className="text-dim">{t('{count, plural, one {# below} other {# below}}', { count: team })}</span>}
                    </li>
                  );
                })}
              </ul>
            </div>
          )}
    </div>
  );
}
