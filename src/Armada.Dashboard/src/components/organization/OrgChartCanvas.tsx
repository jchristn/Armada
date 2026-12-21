import { useCallback, useEffect, useLayoutEffect, useRef, useState, type CSSProperties, type DragEvent, type KeyboardEvent, type PointerEvent } from 'react';
import { Link } from 'react-router-dom';
import type { Employee, Freeze, OrganizationAdvice, OrganizationTreeNode } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { employeeHref, jobTitle, teamSize, type OrganizationRow } from '../../lib/employees';
import { canDropOn, ADVICE_KIND_TEXT, ORG_DRAG_TYPE } from '../../lib/organization';
import {
  avatarHue, CARD_STATUS_CLASS, CARD_STATUS_TEXT, cardStatus, chartKeyTarget, chartKeyToggle, clampZoom, fitZoom, initials, MAX_ZOOM, MIN_ZOOM, parseZoom, stepZoom, ZOOM_STORAGE_KEY,
} from '../../lib/orgChartLayout';
import DutyBadges from '../employees/DutyBadges';
import NextWakeLine from '../orders/NextWakeLine';
import ActionMenu from '../shared/ActionMenu';

interface OrgChartCanvasProps {
  trees: readonly OrganizationTreeNode[];
  /** The cards a person sees, managers first, as the outline lists them. */
  rows: readonly OrganizationRow[];
  employees: readonly Employee[];
  advice: Map<string, OrganizationAdvice[]>;
  freezes: Map<string, Freeze>;
  working: ReadonlySet<string>;
  provenance: (employee: Employee) => string;
  activeId: string | null;
  wanted: string | null;
  /** The card that has the keyboard focus. */
  onActive: (employee: Employee) => void;
  /** The pointer is over a card: ask where it came from. */
  onPoint: (employee: Employee) => void;
  onOpen: (employee: Employee) => void;
  /** Open (true), close (false) or toggle (undefined) a team. */
  onToggle: (id: string, open?: boolean) => void;
  /** Move To, with a manager when the employee was dropped on one. */
  onMove: (employee: Employee, managerId?: string) => void;
  onHire: (manager: Employee) => void;
  onRetire: (employee: Employee) => void;
  /** Lets the page move the focus to a card, as "Show in Org Chart" does. */
  cardRefs: Map<string, HTMLLIElement>;
}

function readZoom(): number {
  try { return parseZoom(localStorage.getItem(ZOOM_STORAGE_KEY)); } catch { return 1; }
}

/**
 * The chart: each employee a card, its direct reports in a row below it, joined by a stem, a bar and a stem to each
 * report. A team opens and closes from the button under its manager's card. The canvas scrolls both ways, pans when
 * the background is dragged and zooms from its toolbar (or with Ctrl and the wheel). It is a tree for the keyboard and a
 * screen reader: the arrow keys move as the cards stand, Enter opens the employee, Space, + and - open and close a team,
 * M moves the employee. Dragging a card onto another is a shortcut for Move To.
 */
export default function OrgChartCanvas(props: OrgChartCanvasProps) {
  const { trees, rows, employees, advice, freezes, working, provenance, activeId, wanted, onActive, onPoint, onOpen, onToggle, onMove, onHire, onRetire, cardRefs } = props;
  const { t } = useLocale();
  const [zoom, setZoom] = useState(readZoom);
  const [dragged, setDragged] = useState<Employee | null>(null);
  const [over, setOver] = useState<string | null>(null);
  const viewport = useRef<HTMLDivElement>(null);
  const chart = useRef<HTMLDivElement>(null);
  const shown = new Map(rows.map((row) => [row.node.employee.id, row]));
  const pan = useRef<{ x: number; y: number; left: number; top: number; moved: boolean } | null>(null);

  useEffect(() => { try { localStorage.setItem(ZOOM_STORAGE_KEY, String(zoom)); } catch { /* storage unavailable */ } }, [zoom]);

  // Ctrl or Cmd with the wheel (a pinch on a trackpad) zooms; the wheel alone scrolls as usual. React's wheel handler is
  // passive, so the listener is added by hand to keep the browser from zooming the whole page.
  useEffect(() => {
    const element = viewport.current;
    if (!element) return undefined;
    const onWheel = (event: WheelEvent) => {
      if (!event.ctrlKey && !event.metaKey) return;
      event.preventDefault();
      setZoom((current) => clampZoom(current * Math.exp(-event.deltaY / 300)));
    };
    element.addEventListener('wheel', onWheel, { passive: false });
    return () => element.removeEventListener('wheel', onWheel);
  }, []);

  const fit = useCallback(() => {
    const element = viewport.current;
    const content = chart.current;
    if (!element || !content) return;
    const box = content.getBoundingClientRect();
    const natural = { width: box.width / zoom, height: box.height / zoom };
    setZoom(fitZoom(natural, { width: element.clientWidth - 16, height: element.clientHeight - 16 }));
  }, [zoom]);

  // Keep the chosen card in sight when it changes by keyboard or by "Show in Org Chart".
  useLayoutEffect(() => {
    if (!activeId) return;
    const card = cardRefs.get(activeId);
    if (card && card.contains(document.activeElement)) card.querySelector('.org-card')?.scrollIntoView?.({ block: 'nearest', inline: 'nearest' });
  }, [activeId, cardRefs]);

  function focusCard(id: string | null | undefined) {
    if (!id) return;
    cardRefs.get(id)?.focus();
  }

  function handleKey(event: KeyboardEvent<HTMLUListElement>) {
    if (!(event.target instanceof HTMLElement) || event.target.getAttribute('role') !== 'treeitem') return;
    if (event.altKey || event.ctrlKey || event.metaKey) return;
    const row = activeId ? shown.get(activeId) : undefined;
    if (!row) return;
    const { employee } = row.node;
    const toggle = chartKeyToggle(event.key);
    if (toggle) {
      if (row.node.reports.length > 0) onToggle(employee.id, toggle === 'toggle' ? undefined : toggle === 'open');
    } else if (event.key === 'Enter') {
      onOpen(employee);
    } else if (event.key === 'm' || event.key === 'M') {
      if (employee.status === 'Retired') return;
      onMove(employee);
    } else {
      const target = chartKeyTarget(rows, activeId, event.key);
      if (target === null && !['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End'].includes(event.key)) return;
      focusCard(target);
    }
    event.preventDefault();
  }

  // Dragging the background pans; a drag that starts on a card is the card's own (Move To), and a click opens it.
  function onPointerDown(event: PointerEvent<HTMLDivElement>) {
    if (event.button !== 0 || (event.target as HTMLElement).closest('.org-card, button, a, input')) return;
    const element = viewport.current;
    if (!element) return;
    pan.current = { x: event.clientX, y: event.clientY, left: element.scrollLeft, top: element.scrollTop, moved: false };
    element.setPointerCapture?.(event.pointerId);
  }
  function onPointerMove(event: PointerEvent<HTMLDivElement>) {
    const start = pan.current;
    const element = viewport.current;
    if (!start || !element) return;
    const dx = event.clientX - start.x;
    const dy = event.clientY - start.y;
    if (!start.moved && Math.abs(dx) + Math.abs(dy) < 4) return;
    start.moved = true;
    element.classList.add('is-panning');
    element.scrollLeft = start.left - dx;
    element.scrollTop = start.top - dy;
  }
  function endPan(event: PointerEvent<HTMLDivElement>) {
    if (!pan.current) return;
    pan.current = null;
    viewport.current?.classList.remove('is-panning');
    viewport.current?.releasePointerCapture?.(event.pointerId);
  }

  function branch(node: OrganizationTreeNode, depth: number, position: number, siblings: number) {
    const { employee } = node;
    const expanded = !!shown.get(employee.id)?.expanded;
    const hasReports = node.reports.length > 0;
    const movable = employee.status !== 'Retired';
    const droppable = !!dragged && canDropOn(dragged, employee, employees);
    const entries = advice.get(employee.id) ?? [];
    const freeze = freezes.get(employee.id);
    const status = cardStatus({ employee, freeze, advice: entries, health: node.health, working: working.has(employee.id) });
    const statusTitle = [
      status === 'Frozen' ? freeze?.reason : null,
      ...entries.map((entry) => `${t(ADVICE_KIND_TEXT[entry.kind] ?? entry.kind)}: ${entry.message}`),
      ...(status === 'NeedsAttention' && entries.length === 0 ? node.healthReasons ?? [] : []),
    ].filter(Boolean).join('\n');
    const below = teamSize(node);
    const title = jobTitle(employee);
    const nameId = `org-card-name-${employee.id}`;
    const describedBy = `org-card-about-${employee.id}`;
    const onDragOver = (event: DragEvent) => {
      if (!droppable) return;
      event.preventDefault();
      event.dataTransfer.dropEffect = 'move';
      setOver(employee.id);
    };
    const onDrop = (event: DragEvent) => {
      event.preventDefault();
      setOver(null);
      if (dragged && droppable) onMove(dragged, employee.id);
      setDragged(null);
    };
    return (
      <li key={employee.id} role="treeitem" className={`org-node${expanded ? ' is-open' : ''}`} aria-level={depth + 1} aria-posinset={position} aria-setsize={siblings}
        aria-expanded={hasReports ? expanded : undefined} aria-selected={employee.id === activeId} aria-labelledby={nameId} aria-describedby={describedBy}
        tabIndex={employee.id === activeId ? 0 : -1} data-employee-id={employee.id}
        ref={(element) => { if (element) cardRefs.set(employee.id, element); else cardRefs.delete(employee.id); }}
        onFocus={(event) => { if (event.target === event.currentTarget) onActive(employee); }}>
        <div className={`org-card is-${CARD_STATUS_CLASS[status]}${employee.id === wanted ? ' is-wanted' : ''}${over === employee.id ? ' is-drop-target' : ''}${dragged?.id === employee.id ? ' is-dragged' : ''}`}
          draggable={movable} title={provenance(employee)}
          onMouseEnter={() => onPoint(employee)}
          onClick={(event) => { if (!(event.target as HTMLElement).closest('button, a, [role="menu"]')) onOpen(employee); }}
          onDragStart={(event) => { event.dataTransfer.setData(ORG_DRAG_TYPE, employee.id); event.dataTransfer.effectAllowed = 'move'; setDragged(employee); }}
          onDragEnd={() => { setDragged(null); setOver(null); }}
          onDragOver={onDragOver} onDragLeave={() => setOver((current) => (current === employee.id ? null : current))} onDrop={onDrop}>
          <div className="org-card-head">
            <span className="org-card-avatar" aria-hidden="true" style={{ '--avatar-hue': avatarHue(employee.id) } as CSSProperties} data-i18n-skip="true">{initials(employee.name)}</span>
            <span className="org-card-names">
              <Link id={nameId} to={employeeHref(employee.id)} className="org-card-name" tabIndex={-1} data-i18n-skip="true">{employee.name}</Link>
              {title && <span className="org-card-title text-dim" data-i18n-skip="true">{title}</span>}
            </span>
            {movable && (
              <ActionMenu id={`org-card-${employee.id}`} triggerLabel={t('Actions for {{name}}', { name: employee.name })} items={[
                { label: 'Move to...', title: 'Choose a new manager. You see the authority it would lose before it moves.', onClick: () => onMove(employee) },
                { label: 'Hire under it', title: 'Hire an employee that reports to this one.', onClick: () => onHire(employee) },
                ...(employee.isBuiltIn ? [] : [{ label: 'Retire', danger: true as const, title: 'Stop giving this employee work. Its record and history stay. You confirm first.', onClick: () => onRetire(employee) }]),
              ]} />
            )}
          </div>
          {movable && node.nextWake?.dueUtc && <NextWakeLine next={node.nextWake} className="org-card-wake text-dim" />}
          <div className="org-card-foot">
            <span className="sr-only">{t('Duties')}: </span>
            <DutyBadges duties={employee.duties} />
            <span className={`tag org-card-status ${CARD_STATUS_CLASS[status]}`} title={statusTitle || undefined}>{t(CARD_STATUS_TEXT[status])}</span>
          </div>
          <span id={describedBy} className="sr-only">{[provenance(employee), hasReports && !expanded ? t('{count, plural, one {# below} other {# below}}', { count: below }) : ''].filter(Boolean).join('. ')}</span>
          {hasReports && (
            <span className={`org-card-toggle${expanded ? ' is-open' : ''}`} aria-hidden="true" title={t(expanded ? 'Close this team' : 'Open this team')}
              onClick={(event) => { event.stopPropagation(); focusCard(employee.id); onToggle(employee.id); }}>
              {expanded ? '\u2212' : `+${below}`}
            </span>
          )}
        </div>
        {expanded && (
          <ul role="group" className="org-children">
            {node.reports.map((report, index) => branch(report, depth + 1, index + 1, node.reports.length))}
          </ul>
        )}
      </li>
    );
  }

  return (
    <div className="org-canvas-wrap">
      <div className="org-canvas-tools" role="toolbar" aria-label={t('Zoom')}>
        <button type="button" className="btn btn-sm" onClick={() => setZoom((current) => stepZoom(current, -1))} disabled={zoom <= MIN_ZOOM} aria-label={t('Zoom out')} title={t('Zoom out')}>{'\u2212'}</button>
        <button type="button" className="btn btn-sm org-canvas-zoom" onClick={() => setZoom(1)} title={t('Actual size')} aria-label={`${t('Actual size')} (${Math.round(zoom * 100)}%)`}>{Math.round(zoom * 100)}%</button>
        <button type="button" className="btn btn-sm" onClick={() => setZoom((current) => stepZoom(current, 1))} disabled={zoom >= MAX_ZOOM} aria-label={t('Zoom in')} title={t('Zoom in')}>+</button>
        <button type="button" className="btn btn-sm" onClick={fit} title={t('Zoom so the whole chart fits.')}>{t('Fit to window')}</button>
      </div>
      <div ref={viewport} className="org-canvas" onPointerDown={onPointerDown} onPointerMove={onPointerMove} onPointerUp={endPan} onPointerCancel={endPan}>
        <div ref={chart} className="org-canvas-chart" style={{ zoom } as CSSProperties}>
          <ul role="tree" aria-label={t('Org Chart')} aria-describedby="org-chart-keys" className="org-tree" onKeyDown={handleKey}>
            {trees.map((node, index) => branch(node, 0, index + 1, trees.length))}
          </ul>
        </div>
      </div>
    </div>
  );
}
