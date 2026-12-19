import { useCallback, useEffect, useId, useRef, useState, type PointerEvent, type ReactNode } from 'react';
import { useLocale } from '../../context/LocaleContext';

/** What the Insights charts share: their width, colors, tooltip and legend. */

/** The width a chart has, measured, so that its text keeps its size on a phone. */
export function useChartWidth(initial = 640): { ref: (element: HTMLElement | null) => void; width: number } {
  const [width, setWidth] = useState(initial);
  const observer = useRef<ResizeObserver | null>(null);
  const ref = useCallback((element: HTMLElement | null) => {
    observer.current?.disconnect();
    observer.current = null;
    if (!element) return;
    const measure = () => { const now = Math.floor(element.clientWidth); if (now > 0) setWidth(now); };
    measure();
    if (typeof ResizeObserver !== 'undefined') { observer.current = new ResizeObserver(measure); observer.current.observe(element); }
  }, []);
  useEffect(() => () => observer.current?.disconnect(), []);
  return { ref, width };
}

export interface TipState { x: number; y: number; content: ReactNode }

/** A tooltip that follows the pointer. A tap shows it too. */
export function useTip(): { tip: ReactNode; show: (event: PointerEvent, content: ReactNode) => void; hide: () => void } {
  const [state, setState] = useState<TipState | null>(null);
  const show = useCallback((event: PointerEvent, content: ReactNode) => setState({ x: event.clientX, y: event.clientY, content }), []);
  const hide = useCallback(() => setState(null), []);
  const left = state && state.x > window.innerWidth / 2;
  const tip = state && (
    <div className="token-usage-tooltip insight-tip" role="tooltip" style={{ top: Math.min(state.y + 14, window.innerHeight - 160), ...(left ? { right: Math.max(8, window.innerWidth - state.x + 12) } : { left: state.x + 12 }) }}>{state.content}</div>
  );
  return { tip, show, hide };
}

export const seriesColor = (slot: number) => (slot === 0 ? 'var(--insight-other)' : `var(--insight-${slot})`);
export const shadeColor = (step: number | null) => (step == null ? 'var(--bg-card)' : `var(--insight-shade-${step})`);

/** Every second series has lines over its color, so that neighbors differ without color too. */
export function usePatterns(): { defs: (slots: readonly number[]) => ReactNode; fill: (slot: number) => string; noData: string } {
  const id = useId().replace(/:/g, '');
  const fill = (slot: number) => (slot % 2 === 0 ? `url(#${id}-${slot})` : seriesColor(slot));
  const defs = (slots: readonly number[]) => (
    <defs>
      {slots.filter((slot) => slot % 2 === 0).map((slot) => (
        <pattern key={slot} id={`${id}-${slot}`} width="6" height="6" patternUnits="userSpaceOnUse" patternTransform={`rotate(${slot % 4 === 0 ? 45 : -45})`}>
          <rect width="6" height="6" fill={seriesColor(slot)} />
          <rect width="1.5" height="6" fill="var(--bg-card)" opacity="0.6" />
        </pattern>
      ))}
      <pattern id={`${id}-none`} width="7" height="7" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="1" height="7" fill="var(--text-dim)" opacity="0.45" /></pattern>
    </defs>
  );
  return { defs, fill, noData: `url(#${id}-none)` };
}

export interface LegendItem { key: string; label: string; slot?: number; mark?: 'noData' | 'few' | 'range' }

/** The names of the series in the order they are drawn, and what a gap means. */
export function ChartLegend({ items, fill, noData }: { items: readonly LegendItem[]; fill?: (slot: number) => string; noData?: string }) {
  return (
    <ul className="insight-legend">
      {items.map((item) => (
        <li key={item.key}>
          <svg width="14" height="14" aria-hidden="true">
            {item.mark === 'few' ? <circle cx="7" cy="7" r="4" fill="none" stroke="var(--text-dim)" strokeWidth="1.5" strokeDasharray="2 2" />
              : item.mark === 'range' ? <path d="M1 7H13M1 4V10M13 4V10" fill="none" stroke="var(--insight-1)" strokeWidth="1.5" />
                : item.mark === 'noData' ? <rect x="0.5" y="0.5" width="13" height="13" fill={noData} stroke="var(--border)" />
                  : <rect width="14" height="14" rx="3" fill={fill ? fill(item.slot ?? 0) : seriesColor(item.slot ?? 0)} />}
          </svg>
          {item.label}
        </li>
      ))}
    </ul>
  );
}

/** The words for a point of time on an axis: short, without the year. */
export function useBucketLabel(): (day: string) => string {
  const { locale } = useLocale();
  return (day) => { const date = new Date(`${day}T00:00:00Z`); return Number.isNaN(date.getTime()) ? day : date.toLocaleDateString(locale, { month: 'short', day: 'numeric', timeZone: 'UTC' }); };
}
