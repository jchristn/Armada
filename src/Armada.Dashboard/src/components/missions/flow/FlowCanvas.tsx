import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState, type CSSProperties, type KeyboardEvent, type PointerEvent, type ReactNode } from 'react';
import type { MissionFlow } from 'armada-ai-client/types/models';
import type { FlowGraph } from '../../../lib/missionFlow';
import { flowKeyTarget, layoutFlow, roundedPath, type FlowDirection, type FlowLayout } from '../../../lib/missionFlowLayout';
import { clampZoom, fitZoom, MAX_ZOOM, MIN_ZOOM, stepZoom } from '../../../lib/orgChartLayout';
import FlowNodeCard from './FlowNodeCard';
import type { FlowWords } from './useFlowWords';

/** A journey too long to fit starts at this zoom, on the stage being viewed, and is panned. */
const READABLE_ZOOM = 0.85;
/** The smallest zoom at which seeing all of it is worth the smaller text. */
const WHOLE_ZOOM = 0.75;
/** As tall as the canvas grows (MissionFlow.css). */
const VIEW_HEIGHT = 560;

interface FlowCanvasProps {
  flow: MissionFlow;
  graph: FlowGraph;
  direction: FlowDirection;
  words: FlowWords;
  viewedId: string | null;
  selectedId: string | null;
  onSelect: (id: string | null) => void;
  /** Where everything stands, when it is not the plain layout of one mission. */
  layout?: FlowLayout;
  /** What the drawing is, for a screen reader. */
  label?: string;
  fitTitle?: string;
  /** More controls beside the zoom. */
  tools?: ReactNode;
  /** Collapse or expand a mission of a voyage. */
  onToggle?: (missionId: string) => void;
}

/**
 * The drawing: cards on a canvas joined by arrows. It scrolls both ways, pans when the background is dragged and zooms from
 * its toolbar or with Ctrl and the wheel. Tab reaches one card, the arrow keys go from card to card, Enter opens the panel.
 * Reading the journey again changes neither the zoom nor the place.
 */
export default function FlowCanvas({ flow, graph, direction, words, viewedId, selectedId, onSelect, layout: given, label, fitTitle, tools, onToggle }: FlowCanvasProps) {
  const { t } = words;
  const layout = useMemo(() => given ?? layoutFlow(graph, direction), [given, graph, direction]);
  const [zoom, setZoom] = useState(1);
  const [focusId, setFocusId] = useState<string | null>(null);
  const viewport = useRef<HTMLDivElement>(null);
  const pan = useRef<{ x: number; y: number; left: number; top: number; moved: boolean } | null>(null);
  const dragged = useRef(false);
  const pendingScroll = useRef<{ left: number; top: number } | null>(null);
  // A handover is found by the step that made it.
  const selectedNodeId = graph.edges.find((edge) => edge.id === selectedId)?.from ?? selectedId;
  const known = (id: string | null) => (id && layout.boxes.some((box) => box.id === id) ? id : null);
  const tabId = known(focusId) ?? known(selectedId) ?? known(viewedId) ?? layout.boxes[0]?.id ?? null;

  // The whole journey when it stays readable, else a readable size with the viewed stage in the middle.
  const frameKey = `${flow.missionId}|${direction}`;
  const framed = useRef('');
  const fitted = useRef<number | null>(null);
  useLayoutEffect(() => {
    const element = viewport.current;
    if (!element || framed.current === frameKey) return;
    framed.current = frameKey;
    const view = { width: element.clientWidth || layout.width, height: VIEW_HEIGHT };
    const whole = direction === 'down' ? clampZoom(Math.min(1, view.width / layout.width)) : fitZoom(layout, view);
    const next = direction === 'down' || whole >= WHOLE_ZOOM ? whole : READABLE_ZOOM;
    const box = layout.boxes.find((candidate) => candidate.id === (selectedNodeId ?? viewedId)) ?? layout.boxes[0];
    // Close to the start, the start itself is shown rather than half of its first card.
    const middle = (from: number, size: number, room: number) => { const scroll = (from + size / 2) * next - room / 2; return scroll < size * next ? 0 : scroll; };
    if (box) pendingScroll.current = { left: middle(box.x, box.width, view.width), top: middle(box.y, box.height, Math.min(VIEW_HEIGHT, element.clientHeight || VIEW_HEIGHT)) };
    setZoom(next);
  }, [frameKey, layout, direction, viewedId, selectedNodeId]);
  // On a phone the width is fitted. Expanding a mission can make the drawing wider, and it still fits unless the reader chose a zoom.
  useLayoutEffect(() => {
    const element = viewport.current;
    if (!element?.clientWidth || direction !== 'down') return;
    const next = clampZoom(Math.min(1, element.clientWidth / layout.width));
    const before = fitted.current;
    fitted.current = next;
    if (before !== null) setZoom((current) => (current === before ? next : current));
  }, [direction, layout.width]);
  useLayoutEffect(() => {
    const element = viewport.current;
    if (!element || !pendingScroll.current) return;
    element.scrollLeft = pendingScroll.current.left;
    element.scrollTop = pendingScroll.current.top;
    pendingScroll.current = null;
  });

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

  // A step chosen in the list or the time bars, or one that the panel now covers, comes into view. Only the canvas moves.
  useEffect(() => {
    const element = viewport.current;
    const card = selectedNodeId ? Array.from(element?.querySelectorAll<HTMLElement>('[data-flow-node]') ?? []).find((node) => node.dataset.flowNode === selectedNodeId) : null;
    if (!element || !card) return;
    const view = element.getBoundingClientRect();
    const rect = card.getBoundingClientRect();
    if (rect.right > view.right) element.scrollLeft += rect.right - view.right + 16;
    else if (rect.left < view.left) element.scrollLeft -= view.left - rect.left + 16;
    if (rect.bottom > view.bottom) element.scrollTop += rect.bottom - view.bottom + 16;
    else if (rect.top < view.top) element.scrollTop -= view.top - rect.top + 16;
  }, [selectedNodeId]);

  const fit = useCallback(() => {
    const element = viewport.current;
    if (!element) return;
    setZoom(fitZoom(layout, { width: element.clientWidth, height: VIEW_HEIGHT }));
  }, [layout]);

  function focusNode(id: string) {
    setFocusId(id);
    const element = Array.from(viewport.current?.querySelectorAll<HTMLElement>('[data-flow-node]') ?? []).find((node) => node.dataset.flowNode === id);
    element?.focus({ preventScroll: true });
    element?.scrollIntoView?.({ block: 'nearest', inline: 'nearest' });
  }

  function onKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    if (event.altKey || event.ctrlKey || event.metaKey) return;
    if (event.key === 'Escape' && selectedId) { onSelect(null); return; }
    const id = (event.target as HTMLElement).closest<HTMLElement>('[data-flow-node]')?.dataset.flowNode;
    if (!id) return;
    const target = flowKeyTarget(layout, id, event.key);
    if (target) focusNode(target);
    if (target || event.key.startsWith('Arrow')) event.preventDefault();
  }

  function onPointerDown(event: PointerEvent<HTMLDivElement>) {
    dragged.current = false;
    const element = viewport.current;
    // Touch scrolls the canvas by itself.
    if (event.button !== 0 || event.pointerType === 'touch' || !element) return;
    if ((event.target as HTMLElement).closest('.mflow-node, .mflow-label, .mflow-toggle button')) return;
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
    dragged.current = true;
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

  const routes = new Map(layout.routes.map((route) => [route.id, route]));
  const boxes = new Map(layout.boxes.map((box) => [box.id, box]));
  const percent = Math.round(zoom * 100);
  return (
    <div className="mflow-canvas-wrap">
      <div className="mflow-tools" role="toolbar" aria-label={t('Zoom')}>
        {tools}
        <button type="button" className="btn btn-sm" onClick={() => setZoom((current) => stepZoom(current, -1))} disabled={zoom <= MIN_ZOOM} aria-label={t('Zoom out')} title={t('Zoom out')}>{'\u2212'}</button>
        <button type="button" className="btn btn-sm mflow-zoom" onClick={() => setZoom(1)} title={t('Actual size')} aria-label={`${t('Actual size')} (${percent}%)`}>{percent}%</button>
        <button type="button" className="btn btn-sm" onClick={() => setZoom((current) => stepZoom(current, 1))} disabled={zoom >= MAX_ZOOM} aria-label={t('Zoom in')} title={t('Zoom in')}>+</button>
        <button type="button" className="btn btn-sm" onClick={fit} title={fitTitle ?? t('Zoom so the whole journey fits.')}>{t('Fit to window')}</button>
      </div>
      <div ref={viewport} className="mflow-canvas" role="group" aria-label={label ?? t('The journey of this mission. Use the arrow keys to move between steps and Enter to open one.')} data-zoom={zoom}
        onKeyDown={onKeyDown} onPointerDown={onPointerDown} onPointerMove={onPointerMove} onPointerUp={endPan} onPointerCancel={endPan}>
        <div className="mflow-chart" style={{ zoom, width: layout.width, height: layout.height } as CSSProperties}>
          {layout.frames?.map((frame) => {
            const heading = graph.nodes.find((node) => node.id === frame.id);
            return heading?.mission && !heading.mission.collapsed && <div key={frame.id} className={`mflow-frame tone-${heading.tone}`} data-flow-frame={heading.mission.id} style={{ left: frame.x, top: frame.y, width: frame.width, height: frame.height }} />;
          })}
          <svg className="mflow-edges" width={layout.width} height={layout.height} aria-hidden="true">
            <defs>
              {['forward', 'back', 'link'].map((kind) => (
                <marker key={kind} id={`mflow-arrow-${kind}`} className={`mflow-arrow is-${kind}`} viewBox="0 0 10 10" refX="9" refY="5" markerWidth="8" markerHeight="8" markerUnits="userSpaceOnUse" orient="auto">
                  <path d="M0 0 10 5 0 10z" />
                </marker>
              ))}
            </defs>
            {graph.edges.map((edge) => {
              const route = routes.get(edge.id);
              if (!route) return null;
              const look = edge.kind === 'forward' ? 'forward' : edge.kind === 'link' ? 'link' : 'back';
              const path = roundedPath(route.points);
              return (
                <g key={edge.id} className={`mflow-edge is-${look} is-${edge.kind}${edge.pending ? ' is-pending' : ''}${edge.between ? ' is-between' : ''}${selectedId === edge.id ? ' is-selected' : ''}`} data-flow-edge={edge.id} data-kind={edge.kind}>
                  <path className="mflow-edge-hit" d={path} onClick={() => { if (!dragged.current && edge.kind !== 'link' && !edge.between) onSelect(edge.id); }} />
                  <path className="mflow-edge-line" d={path} markerEnd={`url(#mflow-arrow-${look})`} />
                </g>
              );
            })}
          </svg>
          {graph.edges.map((edge) => {
            const route = routes.get(edge.id);
            // A line to a linked mission, and one with nothing on it yet, says enough by itself.
            if (!route || edge.kind === 'link' || (edge.kind === 'forward' && !edge.cargo)) return null;
            const count = words.count(edge);
            const back = edge.kind !== 'forward';
            return (
              <button key={edge.id} type="button" tabIndex={-1} aria-pressed={selectedId === edge.id}
                className={`mflow-label${back ? ' is-back' : ''}${route.labelAbove ? ' is-above' : ''}${selectedId === edge.id ? ' is-selected' : ''}`}
                style={{ left: route.label.x, top: route.label.y }} onClick={() => onSelect(edge.id)} title={t('What was handed over here.')}>
                <span className="mflow-label-kind">{words.cargo(edge)}</span>
                {edge.cargo === 'verdict' && edge.detail && <span className="mflow-label-detail" data-i18n-skip="true">{edge.detail}</span>}
                {count && <span className="mflow-label-detail">{count}</span>}
              </button>
            );
          })}
          {graph.nodes.map((node) => {
            const box = boxes.get(node.id);
            return box && <FlowNodeCard key={node.id} flow={flow} node={node} box={box} outcome={graph.outcome} words={words} viewed={node.id === viewedId} selected={node.id === selectedId} tabbable={node.id === tabId} onSelect={onSelect} onFocus={setFocusId} />;
          })}
          {onToggle && graph.nodes.map((node) => {
            const box = boxes.get(node.id);
            if (!node.mission || !box) return null;
            const { id, title, collapsed } = node.mission;
            const name = t(collapsed ? 'Expand {{name}}' : 'Collapse {{name}}', { name: title });
            // Tab goes from a heading to its own button, so the drawing stays one stop and the button is still reached.
            return (
              <span key={`toggle:${id}`} className="mflow-toggle" style={{ left: box.x, top: box.y + 6, width: box.width }}>
                <button type="button" className="btn btn-sm" data-flow-toggle={id} tabIndex={node.id === tabId ? 0 : -1}
                  aria-expanded={!collapsed} aria-label={name} title={name} onFocus={() => setFocusId(node.id)} onClick={() => onToggle(id)}>{collapsed ? '+' : '\u2212'}</button>
              </span>
            );
          })}
        </div>
      </div>
    </div>
  );
}
