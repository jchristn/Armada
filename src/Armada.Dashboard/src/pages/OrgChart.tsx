import { useCallback, useEffect, useMemo, useRef, useState, type CSSProperties, type KeyboardEvent } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { apiErrorMessage, getOrganizationAdvice, getOrganizationTree, listMissions } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee, OrganizationAdvice, OrganizationTreeNode } from 'armada-ai-client/types/models';
import DutyBadges from '../components/employees/DutyBadges';
import RetireEmployeeDialog from '../components/employees/RetireEmployeeDialog';
import EmployeeFocusBar from '../components/organization/EmployeeFocusBar';
import HireEmployeeDialog from '../components/organization/HireEmployeeDialog';
import ManifestApplyDialog from '../components/organization/ManifestApplyDialog';
import ManifestExportDialog from '../components/organization/ManifestExportDialog';
import MoveEmployeeDialog from '../components/organization/MoveEmployeeDialog';
import NextWakeLine from '../components/orders/NextWakeLine';
import NodeHealth, { HealthDot } from '../components/organization/NodeHealth';
import OrgChartCanvas from '../components/organization/OrgChartCanvas';
import { useProvenance } from '../components/organization/useProvenance';
import PageHeader from '../components/shared/PageHeader';
import RefreshButton from '../components/shared/RefreshButton';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { DUTY_EXPLANATION } from '../lib/duties';
import { employeeHref, jobTitle, managerIds, organizationRows, teamSize } from '../lib/employees';
import { freezeByEmployee } from '../lib/freezes';
import { adviceByEmployee, treeEmployees } from '../lib/organization';
import { allOpen, collapsedIds, managersAbove, OPEN_STORAGE_KEY, parseOpenChoices, withOpen, workingEmployeeIds, type OpenChoices } from '../lib/orgChartLayout';
import { useActiveFreezes } from '../lib/useActiveFreezes';
import { useLiveRefresh } from '../lib/useLiveRefresh';

/**
 * Which drawing of the tree a person chose last, in this browser. The chart is the default; the key is new in 2.0 because
 * the outline, the old default, was written under the old key on every visit.
 */
const VIEW_STORAGE_KEY = 'armada_org_chart_layout';
type ChartView = 'chart' | 'outline';

/** Below this width the chart does not fit, and the page shows the outline whatever was chosen. */
const NARROW_QUERY = '(max-width: 768px)';

function readView(): ChartView {
  try { return localStorage.getItem(VIEW_STORAGE_KEY) === 'outline' ? 'outline' : 'chart'; } catch { return 'chart'; }
}

function readChoices(): OpenChoices {
  try { return parseOpenChoices(localStorage.getItem(OPEN_STORAGE_KEY)); } catch { return {}; }
}

function narrowQuery(): MediaQueryList | null {
  return typeof window !== 'undefined' && typeof window.matchMedia === 'function' ? window.matchMedia(NARROW_QUERY) : null;
}

function useNarrow(): boolean {
  const [narrow, setNarrow] = useState(() => !!narrowQuery()?.matches);
  useEffect(() => {
    const query = narrowQuery();
    if (!query) return undefined;
    const changed = () => setNarrow(query.matches);
    changed();
    query.addEventListener?.('change', changed);
    return () => query.removeEventListener?.('change', changed);
  }, []);
  return narrow;
}

/**
 * Organization > Org Chart, the working view of the organization: who reports to whom, how each employee is doing, the
 * advice about it and where it came from, and Move To. The chart (the default) draws each team as a row of cards below
 * its manager on a canvas that pans and zooms (OrgChartCanvas). The outline is an indented list: the up and down keys
 * move, left and right close and open a team, Enter opens the employee and M moves it. Both are trees for a screen
 * reader, share which teams are open (kept in this browser) and the bar about the chosen employee. A phone gets the
 * outline.
 */
export default function OrgChart() {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const wanted = searchParams.get('employee');
  const [trees, setTrees] = useState<OrganizationTreeNode[]>([]);
  const [choices, setChoices] = useState<OpenChoices>(readChoices);
  const [frameKey, setFrameKey] = useState(0);
  const [working, setWorking] = useState<ReadonlySet<string>>(new Set());
  const [focusedId, setFocusedId] = useState<string | null>(null);
  const [showRetired, setShowRetired] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [advice, setAdvice] = useState<OrganizationAdvice[]>([]);
  const [chosenView, setChosenView] = useState<ChartView>(readView);
  const narrow = useNarrow();
  const view: ChartView = narrow ? 'outline' : chosenView;
  const [moving, setMoving] = useState<{ employee: Employee; managerId?: string } | null>(null);
  const [hiring, setHiring] = useState<{ managerId: string | null } | null>(null);
  const [retiring, setRetiring] = useState<Employee | null>(null);
  const [exporting, setExporting] = useState(false);
  const [applying, setApplying] = useState(false);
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
    // Advice is a suggestion: the chart stands without it.
    listAll(getOrganizationAdvice).then((result) => setAdvice(result.objects)).catch(() => setAdvice([]));
  }, [showRetired, t]);

  // Which employees have a mission running now, for the Working status of the cards; the chart stands without it.
  const loadWorking = useCallback(() => {
    listAll(listMissions, { filters: { status: 'InProgress' } }).then((result) => setWorking(workingEmployeeIds(result.objects ?? []))).catch(() => setWorking(new Set()));
  }, []);

  useEffect(() => { void load(); }, [load]);
  useEffect(() => { loadWorking(); }, [loadWorking]);
  useEffect(() => { try { localStorage.setItem(OPEN_STORAGE_KEY, JSON.stringify(choices)); } catch { /* storage unavailable */ } }, [choices]);
  const chooseView = (next: ChartView) => {
    setChosenView(next);
    try { localStorage.setItem(VIEW_STORAGE_KEY, next); } catch { /* storage unavailable */ }
  };
  const employees = useMemo(() => treeEmployees(trees), [trees]);
  const adviceOf = useMemo(() => adviceByEmployee(advice), [advice]);
  const freezes = useActiveFreezes();
  const freezeOf = useMemo(() => freezeByEmployee(freezes, employees), [freezes, employees]);
  const provenance = useProvenance(employees);
  useLiveRefresh(['employee.'], () => void load());
  useLiveRefresh(['mission.'], loadWorking);
  const collapsed = useMemo(() => collapsedIds(trees, choices), [trees, choices]);

  const rows = useMemo(() => organizationRows(trees, collapsed), [trees, collapsed]);
  const total = useMemo(() => trees.reduce((sum, node) => sum + 1 + teamSize(node), 0), [trees]);
  const activeId = rows.some((row) => row.node.employee.id === focusedId) ? focusedId : rows[0]?.node.employee.id ?? null;

  const focusRow = useCallback((id: string) => {
    setFocusedId(id);
    const row = rowRefs.current.get(id);
    // In the chart an item holds its whole team: scroll its own card into sight, not the team.
    const card = row?.querySelector<HTMLElement>(':scope > .org-card') ?? row;
    row?.focus({ preventScroll: true });
    card?.scrollIntoView?.({ block: 'nearest', inline: 'nearest' });
  }, []);

  // "Show in Org Chart" names an employee: open the teams above it, then move to it once.
  useEffect(() => {
    if (!wanted || shownRef.current === wanted || trees.length === 0) return;
    const above = managersAbove(trees, wanted);
    if (above.some((id) => collapsed.has(id))) {
      setChoices(withOpen(choices, above, true));
      return;
    }
    if (!rowRefs.current.has(wanted)) return;
    shownRef.current = wanted;
    focusRow(wanted);
  }, [choices, collapsed, focusRow, rows, trees, wanted, view]);

  /** Open (true), close (false) or toggle (undefined) a team. */
  function toggle(id: string, open?: boolean) {
    setChoices((current) => withOpen(current, [id], open ?? collapsed.has(id)));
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
      case 'm': case 'M':
        if (row.node.employee.status === 'Retired') return;
        setMoving({ employee: row.node.employee });
        break;
      default: return;
    }
    event.preventDefault();
  }

  const managers = useMemo(() => managerIds(trees), [trees]);
  const focusedNode = rows.find((row) => row.node.employee.id === activeId)?.node ?? null;
  const focused = focusedNode?.employee ?? null;
  const { ask } = provenance;
  useEffect(() => { if (focused) ask(focused); }, [focused, ask]);
  const moved = (name: string) => {
    setMoving(null);
    pushToast('success', t('{{name}} moved.', { name }));
    void load();
  };

  return (
    <div>
      <PageHeader title={t('Org Chart')} subtitle={t('Who reports to whom, who needs attention and where each employee came from. Work goes down the chart; questions and reports go up it.')}
        actions={(
          <>
            <button type="button" className="btn btn-primary btn-sm" onClick={() => setHiring({ managerId: null })} title={t('Hire an employee, from a template or with duties you choose.')}>{t('Hire')}</button>
            {!narrow && (
              <div className="segmented org-view-switch" role="group" aria-label={t('How to show the chart')}>
                <button type="button" className={`segmented-option${view === 'chart' ? ' active' : ''}`} aria-pressed={view === 'chart'} onClick={() => chooseView('chart')} title={t('Each team in a row of cards below its manager. Drag a card onto another to move it.')}>{t('Chart')}</button>
                <button type="button" className={`segmented-option${view === 'outline' ? ' active' : ''}`} aria-pressed={view === 'outline'} onClick={() => chooseView('outline')} title={t('An indented list, also for the keyboard and a screen reader.')}>{t('Outline')}</button>
              </div>
            )}
            <label className="table-toolbar-check" title={t('Also show employees that are retired and take no new work.')}><input type="checkbox" checked={showRetired} onChange={(e) => setShowRetired(e.target.checked)} /> {t('Show retired')}</label>
            <button type="button" className="btn btn-sm" disabled={managers.length === 0 || collapsed.size === 0} onClick={() => { setChoices(allOpen(trees, true)); setFrameKey((key) => key + 1); }}>{t('Expand all')}</button>
            <button type="button" className="btn btn-sm" disabled={managers.length === 0 || managers.every((id) => collapsed.has(id))} onClick={() => { setChoices(allOpen(trees, false)); setFrameKey((key) => key + 1); }}>{t('Collapse all')}</button>
            <button type="button" className="btn btn-sm" onClick={() => setExporting(true)} title={t('Write the organization to a manifest file that another Admiral can apply.')}>{t('Export')}</button>
            <button type="button" className="btn btn-sm" onClick={() => setApplying(true)} title={t('Apply a manifest. You see what it would change before anything changes.')}>{t('Apply a manifest')}</button>
            <RefreshButton onRefresh={load} title={t('Load the org chart again.')} />
          </>
        )} />
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      {loading && trees.length === 0 && !error ? <LoadingState />
        : trees.length === 0 && !error
          ? <EmptyState title={t('No employees yet')} actions={<Link className="btn btn-primary" to="/organization?tab=employees">{t('Open Employees')}</Link>}>{t('Create an employee, then give it a manager to place it in the chart.')}</EmptyState>
          : trees.length > 0 && (
            <div className={`card org-chart is-${view}`}>
              <p className="text-dim org-chart-summary">{t('{count, plural, one {# employee} other {# employees}}', { count: total })}. {t(DUTY_EXPLANATION)}</p>
              {view === 'chart'
                ? (
                  <>
                    <p className="text-dim org-chart-keys" id="org-chart-keys">{t('Arrow keys move between the cards as they stand, Enter opens an employee, Space opens or closes its team, M moves it. Drag the background to pan.')}</p>
                    <OrgChartCanvas trees={trees} rows={rows} employees={employees} advice={adviceOf} freezes={freezeOf} working={working} provenance={provenance.text} activeId={activeId} wanted={wanted}
                      onActive={(employee) => setFocusedId(employee.id)} onPoint={provenance.ask} onOpen={(employee) => navigate(employeeHref(employee.id))} onToggle={toggle}
                      onMove={(employee, managerId) => setMoving({ employee, managerId })} onHire={(manager) => setHiring({ managerId: manager.id })} onRetire={setRetiring} frameKey={frameKey} cardRefs={rowRefs.current} />
                  </>
                )
                : (
                  <>
                    <p className="text-dim org-chart-keys" id="org-chart-keys">{t('Arrow keys move through the tree, Enter opens an employee, M moves it.')}</p>
                    <ul role="tree" aria-label={t('Org Chart')} aria-describedby="org-chart-keys" className="org-chart-tree" onKeyDown={handleKey}>
                      {rows.map((row) => {
                        const { employee } = row.node;
                        const team = teamSize(row.node);
                        const health = { employee, advice: adviceOf.get(employee.id) ?? [], freeze: freezeOf.get(employee.id) };
                        const describedBy = `org-provenance-${employee.id}`;
                        return (
                          <li key={employee.id} role="treeitem" aria-level={row.depth + 1} aria-posinset={row.position} aria-setsize={row.siblings} aria-describedby={describedBy}
                            aria-expanded={row.node.reports.length > 0 ? row.expanded : undefined} aria-selected={employee.id === activeId} tabIndex={employee.id === activeId ? 0 : -1}
                            ref={(element) => { if (element) rowRefs.current.set(employee.id, element); else rowRefs.current.delete(employee.id); }}
                            className={`org-chart-row${employee.id === wanted ? ' org-chart-wanted' : ''}`} style={{ '--org-depth': row.depth } as CSSProperties}
                            title={provenance.text(employee)} onMouseEnter={() => provenance.ask(employee)}
                            onFocus={() => setFocusedId(employee.id)} onClick={() => navigate(employeeHref(employee.id))}>
                            {row.node.reports.length > 0
                              ? (
                                <span className={`org-chart-toggle${row.expanded ? ' open' : ''}`} aria-hidden="true" title={t(row.expanded ? 'Close this team' : 'Open this team')}
                                  onClick={(event) => { event.stopPropagation(); focusRow(employee.id); toggle(employee.id); }}>
                                  <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round"><path d="m9 6 6 6-6 6" /></svg>
                                </span>
                              )
                              : <span className="org-chart-toggle" aria-hidden="true" />}
                            <span className="org-chart-node">
                              <Link data-i18n-skip="true" to={employeeHref(employee.id)} tabIndex={-1} onClick={(event) => event.stopPropagation()}>{employee.name}</Link>
                              {jobTitle(employee) && <span className="text-dim" data-i18n-skip="true">{employee.title}</span>}
                              <span className="sr-only">{t('Duties')}: </span>
                              <DutyBadges duties={employee.duties} />
                              <HealthDot {...health} />
                              <NodeHealth {...health} />
                              {employee.status !== 'Retired' && row.node.nextWake && (employee.hasOffice || row.node.nextWake.dueUtc) && <NextWakeLine next={row.node.nextWake} />}
                              {row.depth === 0 && !employee.parentEmployeeId && <span className="text-dim">{t('answers to a person')}</span>}
                              {row.depth === 0 && employee.parentEmployeeId && <span className="text-dim">{t('reports to somebody you may not see')}</span>}
                              {team > 0 && !row.expanded && <span className="text-dim">{t('{count, plural, one {# below} other {# below}}', { count: team })}</span>}
                              <span id={describedBy} className="sr-only">{provenance.text(employee)}</span>
                            </span>
                          </li>
                        );
                      })}
                    </ul>
                  </>
                )}
              {focused && <EmployeeFocusBar employee={focused} provenance={provenance.text(focused)} advice={adviceOf.get(focused.id) ?? []} freeze={freezeOf.get(focused.id)} nextWake={focusedNode?.nextWake}
                onMove={() => setMoving({ employee: focused })} onHire={() => setHiring({ managerId: focused.id })} onRetire={() => setRetiring(focused)} />}
            </div>
          )}
      {moving && <MoveEmployeeDialog employee={moving.employee} managerId={moving.managerId} onClose={() => setMoving(null)} onMoved={() => moved(moving.employee.name)} />}
      {hiring && <HireEmployeeDialog managerId={hiring.managerId} onClose={() => setHiring(null)} onHired={(result, name) => {
        setHiring(null);
        if (result.outcome === 'Hired') pushToast('success', t('{{name}} is hired.', { name }));
        else pushToast('info', t('The hire waits in Needs You for a person to approve it.'));
        void load();
      }} />}
      <RetireEmployeeDialog employee={retiring} onClose={() => setRetiring(null)} onRetired={(saved) => {
        setRetiring(null);
        pushToast('warning', t('{{name}} is retired.', { name: saved.name }));
        void load();
      }} />
      {exporting && <ManifestExportDialog onClose={() => setExporting(false)} />}
      {applying && <ManifestApplyDialog onClose={() => setApplying(false)} onApplied={() => { setApplying(false); void load(); }} />}
    </div>
  );
}
