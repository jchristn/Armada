import { useCallback, useEffect, useId, useLayoutEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { createPortal } from 'react-dom';
import './ChartTooltip.css';

/** One line of a chart tooltip: what it is on the left, its value on the right. All text is already translated. */
export interface ChartTooltipRow {
  key?: string;
  label: string;
  value: ReactNode;
  /** The CSS color of the series, or a drawing of its mark when the mark is more than a color. */
  swatch?: string | ReactNode;
}

export interface ChartTooltipContent {
  /** The time range, bucket or name of the mark. */
  title: string;
  /** The one value that the mark stands for, shown large, with the name of its series below it. */
  headline?: { value: string; label: string; swatch?: string | ReactNode };
  rows?: readonly ChartTooltipRow[];
  /** Secondary facts, in smaller text. */
  details?: readonly ChartTooltipRow[];
  /** Short words such as "Estimated". */
  flags?: readonly string[];
  /** A sentence, when there is no value to show. */
  note?: string;
}

/** What the tooltip stands beside: the pointer, or the box of a mark that has the focus. */
interface Anchor { x: number; top: number; bottom: number; hidden?: boolean }

const OFFSET = 14;
const MARGIN = 8;

/** Beside and below the anchor; on the other side where there is no room; always within the viewport. */
export function placeChartTooltip(anchor: Anchor, box: { width: number; height: number }, viewport: { width: number; height: number }): { left: number; top: number } {
  let left = anchor.x + OFFSET;
  if (left + box.width > viewport.width - MARGIN) left = anchor.x - OFFSET - box.width;
  let top = anchor.bottom + OFFSET;
  if (top + box.height > viewport.height - MARGIN) top = anchor.top - OFFSET - box.height;
  return {
    left: Math.max(MARGIN, Math.min(left, viewport.width - box.width - MARGIN)),
    top: Math.max(MARGIN, Math.min(top, viewport.height - box.height - MARGIN)),
  };
}

function Swatch({ swatch }: { swatch: string | ReactNode }) {
  if (!swatch) return null;
  return typeof swatch === 'string'
    ? <span className="chart-tooltip-swatch" style={{ background: swatch }} aria-hidden="true" />
    : <span className="chart-tooltip-mark" aria-hidden="true">{swatch}</span>;
}

function Rows({ rows, className }: { rows: readonly ChartTooltipRow[]; className: string }) {
  return (
    <div className={className}>
      {rows.map((row) => (
        <div key={row.key ?? row.label} className="chart-tooltip-row">
          <Swatch swatch={row.swatch} />
          <span className="chart-tooltip-label"><bdi>{row.label}</bdi></span>
          <span className="chart-tooltip-value">{row.value}</span>
        </div>
      ))}
    </div>
  );
}

/** The box that every dashboard chart shows for the mark under the pointer or with the focus. */
export default function ChartTooltip({ id, anchor, content }: { id?: string; anchor: Anchor; content: ChartTooltipContent }) {
  const box = useRef<HTMLDivElement | null>(null);
  const [position, setPosition] = useState({ left: 0, top: 0 });
  useLayoutEffect(() => {
    if (!box.current) return;
    const { width, height } = box.current.getBoundingClientRect();
    const next = placeChartTooltip(anchor, { width, height }, { width: document.documentElement.clientWidth || window.innerWidth, height: window.innerHeight });
    setPosition((now) => (now.left === next.left && now.top === next.top ? now : next));
  }, [anchor, content]);
  const { title, headline, rows, details, flags, note } = content;
  return createPortal(
    <div ref={box} id={id} role="tooltip" className="chart-tooltip" style={{ ...position, visibility: anchor.hidden ? 'hidden' : undefined }}>
      <div className="chart-tooltip-title">{title}</div>
      {headline && (
        <>
          <div className="chart-tooltip-headline">{headline.value}</div>
          <div className="chart-tooltip-series"><Swatch swatch={headline.swatch} /><span className="chart-tooltip-label"><bdi>{headline.label}</bdi></span></div>
        </>
      )}
      {rows && rows.length > 0 && <Rows rows={rows} className="chart-tooltip-rows" />}
      {note && <div className="chart-tooltip-note">{note}</div>}
      {details && details.length > 0 && <Rows rows={details} className="chart-tooltip-details" />}
      {flags && flags.length > 0 && <div className="chart-tooltip-flags">{flags.map((flag) => <span key={flag} className="chart-tooltip-flag">{flag}</span>)}</div>}
    </div>,
    document.body,
  );
}

/** The anchor of a focused mark. It is hidden while the mark is scrolled out of view. */
function anchorOf(element: Element): Anchor {
  const bounds = element.getBoundingClientRect();
  return {
    x: bounds.left + bounds.width / 2, top: bounds.top, bottom: bounds.bottom,
    hidden: bounds.bottom < 0 || bounds.top > window.innerHeight || bounds.right < 0 || bounds.left > window.innerWidth,
  };
}

interface OpenTooltip { mark: string; anchor: Anchor; content: ChartTooltipContent; element?: Element }

export interface ChartTooltipControl {
  /** Render this anywhere in the chart. */
  tooltip: ReactNode;
  /** Show the tooltip at the pointer. `mark` names the mark, for describedBy. */
  showAtPointer: (event: { clientX: number; clientY: number }, content: ChartTooltipContent, mark?: string) => void;
  /** Show the tooltip at a mark that got the focus. */
  showAtElement: (element: Element, content: ChartTooltipContent, mark?: string) => void;
  hide: () => void;
  /** The aria-describedby of a mark: the tooltip's id while it shows this mark. */
  describedBy: (mark: string) => string | undefined;
}

/**
 * The one tooltip of a chart. Escape dismisses it. Scrolling dismisses it at the pointer, where the mark has moved away,
 * but not at a focused mark, which the browser may itself scroll into view: there it moves with the mark.
 */
export function useChartTooltip(): ChartTooltipControl {
  const id = useId();
  const [open, setOpen] = useState<OpenTooltip | null>(null);
  const hide = useCallback(() => setOpen(null), []);
  const showAtPointer = useCallback<ChartTooltipControl['showAtPointer']>((event, content, mark = '') => (
    setOpen({ mark, content, anchor: { x: event.clientX, top: event.clientY, bottom: event.clientY } })
  ), []);
  const showAtElement = useCallback<ChartTooltipControl['showAtElement']>((element, content, mark = '') => (
    // A click focuses the mark under the pointer. The tooltip that is there already stays where it is.
    setOpen((now) => (now && now.mark === mark && !now.element ? now : { mark, content, element, anchor: anchorOf(element) }))
  ), []);
  const shown = open !== null;
  useEffect(() => {
    if (!shown) return undefined;
    const move = () => setOpen((now) => (now?.element ? { ...now, anchor: anchorOf(now.element) } : null));
    const key = (event: KeyboardEvent) => { if (event.key === 'Escape') setOpen(null); };
    window.addEventListener('scroll', move, true);
    window.addEventListener('resize', move);
    window.addEventListener('keydown', key);
    return () => {
      window.removeEventListener('scroll', move, true);
      window.removeEventListener('resize', move);
      window.removeEventListener('keydown', key);
    };
  }, [shown]);
  const tooltip = open && <ChartTooltip id={id} anchor={open.anchor} content={open.content} />;
  const openMark = open?.mark;
  const describedBy = useCallback((mark: string) => (openMark === mark ? id : undefined), [openMark, id]);
  return useMemo(() => ({ tooltip, showAtPointer, showAtElement, hide, describedBy }), [tooltip, showAtPointer, showAtElement, hide, describedBy]);
}
