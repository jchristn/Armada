import { useCallback, useEffect, useRef, useState, type RefObject } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';

/** The address of the flow on a mission or voyage page: /missions/{id}#flow, with the selected step in the query. */
export const FLOW_HASH = '#flow';
const STEP_PARAM = 'step';
const TICK_MS = 5000;

const messageOf = (error: unknown) => (error instanceof Error ? error.message : String(error));

/**
 * Read a journey and keep what was read while it is read again. A call while a read runs starts one more read after it, so
 * a burst of events never piles up requests. `now` is the server's clock.
 */
export function useFlowRead<T extends { generatedUtc: string }>(id: string, read: (id: string) => Promise<T>) {
  const [state, setState] = useState<{ id: string; data: T; offset: number } | null>(null);
  const [failure, setFailure] = useState<{ id: string; message: string } | null>(null);
  const [clock, setClock] = useState(() => Date.now());
  const readRef = useRef(read);
  readRef.current = read;
  const wanted = useRef<string | null>(null);
  const running = useRef<string | null>(null);
  const again = useRef(false);

  const reload = useCallback(async () => {
    if (running.current === id) { again.current = true; return; }
    running.current = id;
    do {
      again.current = false;
      try {
        const data = await readRef.current(id);
        if (wanted.current !== id) break;
        const offset = Date.parse(data.generatedUtc) - Date.now();
        setState({ id, data, offset: Number.isNaN(offset) ? 0 : offset });
        setClock(Date.now());
        setFailure(null);
      } catch (error) {
        if (wanted.current !== id) break;
        setFailure({ id, message: messageOf(error) });
      }
    } while (again.current && running.current === id);
    if (running.current === id) running.current = null;
  }, [id]);
  useEffect(() => {
    wanted.current = id;
    return () => { wanted.current = null; };
  }, [id]);

  const current = state?.id === id ? state : null;
  return { data: current?.data ?? null, error: failure?.id === id ? failure.message : null, now: clock + (current?.offset ?? 0), reload, tick: useCallback(() => setClock(Date.now()), []) };
}

/** Move the clock on while something still works or waits. */
export function useFlowTicking(open: boolean, tick: () => void): void {
  useEffect(() => {
    if (!open) return undefined;
    const timer = setInterval(tick, TICK_MS);
    return () => clearInterval(timer);
  }, [open, tick]);
}

/** The width of an element, followed as it changes; 0 until it is measured. */
export function useElementWidth(element: RefObject<HTMLElement | null>): number {
  const [width, setWidth] = useState(0);
  useEffect(() => {
    const target = element.current;
    if (!target) return undefined;
    const measure = () => setWidth(target.clientWidth);
    measure();
    if (typeof ResizeObserver === 'undefined') return undefined;
    const observer = new ResizeObserver(measure);
    observer.observe(target);
    return () => observer.disconnect();
  }, [element]);
  return width;
}

/** A link to the view scrolls to it once its height is known. */
export function useFlowLink(root: RefObject<HTMLElement | null>, ready: boolean, subject: string): void {
  const linked = useLocation().hash === FLOW_HASH;
  useEffect(() => {
    if (ready && linked) root.current?.scrollIntoView?.({ block: 'start' });
  }, [root, ready, linked, subject]);
}

/** The selected step or handover, kept in the address so that a link opens the same dialog. */
export function useFlowStep(): { step: string | null; select: (id: string | null) => void } {
  const navigate = useNavigate();
  const location = useLocation();
  const select = useCallback((id: string | null) => {
    const search = new URLSearchParams(location.search);
    if (id) search.set(STEP_PARAM, id);
    else search.delete(STEP_PARAM);
    navigate({ search: search.toString(), hash: location.hash }, { replace: true, state: location.state, preventScrollReset: true });
  }, [navigate, location.search, location.hash, location.state]);
  return { step: new URLSearchParams(location.search).get(STEP_PARAM), select };
}

/** Give the keyboard back to a card of the drawing, the first of these that is there. */
export function focusFlowNode(root: HTMLElement | null, ...ids: (string | null | undefined)[]): void {
  const cards = Array.from(root?.querySelectorAll<HTMLElement>('[data-flow-node]') ?? []);
  for (const id of ids) {
    const card = id ? cards.find((element) => element.dataset.flowNode === id) : undefined;
    if (card) { card.focus({ preventScroll: true }); return; }
  }
}
