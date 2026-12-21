import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { getMissionFlow } from 'armada-ai-client';
import type { Mission, MissionFlow } from 'armada-ai-client/types/models';
import { useLocale } from '../../../context/LocaleContext';
import { buildFlowGraph, flowOfMission, flowStats, flowTimeline, viewedNodeId } from '../../../lib/missionFlow';
import { NARROW_WIDTH } from '../../../lib/missionFlowLayout';
import { useLiveRefresh } from '../../../lib/useLiveRefresh';
import FlowCanvas from './FlowCanvas';
import FlowPanel from './FlowPanel';
import { FlowStatsStrip, FlowTimeBars } from './FlowSummary';
import { useFlowWords } from './useFlowWords';
import './MissionFlow.css';

/** The address of the view on a mission page: /missions/{id}#flow, with the selected step in the query. */
export const FLOW_HASH = '#flow';
const STEP_PARAM = 'step';
const TICK_MS = 5000;
/** From this width the panel stands beside the graph instead of below it. */
const SIDE_PANEL_WIDTH = 900;

/** The journey of the logical mission this mission is a stage of: who had it, what they handed over, what it took and how it ended. */
export default function MissionFlowView({ mission }: { mission: Mission }) {
  const { t } = useLocale();
  const navigate = useNavigate();
  const location = useLocation();
  const [read, setRead] = useState<{ id: string; flow: MissionFlow; offset: number } | null>(null);
  const [failure, setFailure] = useState<{ id: string; message: string } | null>(null);
  const [clock, setClock] = useState(() => Date.now());
  const [width, setWidth] = useState(0);
  const [opened, setOpened] = useState(false);
  const root = useRef<HTMLElement>(null);
  const latest = useRef(0);

  const load = useCallback(async () => {
    const request = ++latest.current;
    try {
      const flow = await getMissionFlow(mission.id);
      if (request !== latest.current) return;
      const offset = Date.parse(flow.generatedUtc) - Date.now();
      setRead({ id: mission.id, flow, offset: Number.isNaN(offset) ? 0 : offset });
      setClock(Date.now());
      setFailure(null);
    } catch (error) {
      if (request === latest.current) setFailure({ id: mission.id, message: error instanceof Error ? error.message : String(error) });
    }
  }, [mission.id]);
  useEffect(() => { void load(); }, [load, mission.status]);
  useEffect(() => () => { latest.current += 1; }, []);

  const whole = read?.id === mission.id ? read.flow : null;
  const failed = failure?.id === mission.id ? failure.message : null;
  // Without the journey the page still knows this one stage.
  const flow = useMemo(() => whole ?? (failed ? flowOfMission(mission) : null), [whole, failed, mission]);

  const ids = useMemo(() => [mission.id, mission.voyageId, ...(flow?.stages.map((stage) => stage.missionId) ?? []), ...(flow?.links.map((link) => link.missionId) ?? [])].filter((id): id is string => !!id), [flow, mission.id, mission.voyageId]);
  useLiveRefresh(['mission.', 'voyage.'], () => { void load(); }, (message) => {
    const text = JSON.stringify(message.data ?? '');
    return ids.some((id) => text.includes(id));
  });

  useEffect(() => {
    const element = root.current;
    if (!element) return undefined;
    const measure = () => setWidth(element.clientWidth);
    measure();
    if (typeof ResizeObserver === 'undefined') return undefined;
    const observer = new ResizeObserver(measure);
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  const now = clock + (whole ? read!.offset : 0);
  const words = useFlowWords(now);
  const graph = useMemo(() => (flow ? buildFlowGraph(flow) : null), [flow]);
  const timeline = useMemo(() => (flow ? flowTimeline(flow, now) : null), [flow, now]);
  const stats = useMemo(() => (flow && timeline ? flowStats(flow, timeline) : null), [flow, timeline]);
  const open = timeline?.open ?? false;
  useEffect(() => {
    if (!open) return undefined;
    const timer = setInterval(() => setClock(Date.now()), TICK_MS);
    return () => clearInterval(timer);
  }, [open]);

  // A link to the view scrolls to it once its height is known.
  const ready = !!graph;
  const linked = location.hash === FLOW_HASH;
  useEffect(() => {
    if (ready && linked) root.current?.scrollIntoView?.({ block: 'start' });
  }, [ready, linked, mission.id]);

  const step = new URLSearchParams(location.search).get(STEP_PARAM);
  const edge = graph?.edges.find((candidate) => candidate.id === step && candidate.kind !== 'link') ?? null;
  const node = graph?.nodes.find((candidate) => candidate.id === (edge ? edge.from : step) && ['request', 'run', 'result'].includes(candidate.kind)) ?? null;
  const selectedId = node ? edge?.id ?? node.id : null;
  const select = useCallback((id: string | null) => {
    const search = new URLSearchParams(location.search);
    if (id) search.set(STEP_PARAM, id);
    else search.delete(STEP_PARAM);
    setOpened(!!id);
    navigate({ search: search.toString(), hash: location.hash }, { replace: true, state: location.state, preventScrollReset: true });
  }, [navigate, location.search, location.hash, location.state]);
  const close = useCallback(() => {
    const from = node?.id;
    select(null);
    Array.from(root.current?.querySelectorAll<HTMLElement>('[data-flow-node]') ?? []).find((element) => element.dataset.flowNode === from)?.focus({ preventScroll: true });
  }, [node, select]);

  const viewedId = graph ? viewedNodeId(graph, mission.id) : null;
  const latestRun = (missionId: string) => { if (graph) select(viewedNodeId(graph, missionId)); };
  const direction = width > 0 && width < NARROW_WIDTH ? 'down' : 'across';

  return (
    <section ref={root} id="flow" className={`card mflow${width >= SIDE_PANEL_WIDTH ? ' has-side' : ''}`} aria-labelledby="mflow-title" style={{ marginBottom: '1rem' }}>
      <header className="mflow-header">
        <h3 id="mflow-title" title={t('Every employee this mission passed through, what each handed over, and how it ended.')}>{t('Flow')}</h3>
        {graph && stats && stats.reworkRounds > 0 && <span className="mflow-legend"><i aria-hidden="true" />{t('Work that came back')}</span>}
      </header>
      {failed && (
        <div className="mflow-notice" role="status">
          <span>{whole ? t('The journey could not be read again, so this may be out of date: {{message}}', { message: failed }) : t('Only this stage is shown, because the whole journey could not be read: {{message}}', { message: failed })}</span>
          <button type="button" className="btn btn-sm" onClick={() => void load()}>{t('Retry')}</button>
        </div>
      )}
      {!graph && <p className="text-dim" role="status">{t('Loading...')}</p>}
      {flow && graph && timeline && stats && (
        <>
          <FlowStatsStrip stats={stats} words={words} />
          {flow.truncated && <p className="mflow-notice">{t('This journey is very long. The oldest stages are not shown.')}</p>}
          <div className={`mflow-stage${node ? ' has-panel' : ''}`}>
            <FlowCanvas key={whole ? 'whole' : 'one'} flow={flow} graph={graph} direction={direction} words={words} viewedId={viewedId} selectedId={selectedId} onSelect={select} />
            {node && <FlowPanel flow={flow} graph={graph} stats={stats} node={node} edge={edge} words={words} now={now} takeFocus={opened} onClose={close} />}
            <FlowTimeBars timeline={timeline} words={words} selectedStageId={node?.stage?.missionId ?? null} onSelect={latestRun} />
          </div>
          <details className="mflow-list">
            <summary>{t('Steps as a list')}</summary>
            <ol>
              {graph.nodes.map((item) => (
                <li key={item.id}>
                  {['request', 'run', 'result'].includes(item.kind)
                    ? <button type="button" className="btn-link" aria-current={item.id === viewedId ? 'step' : undefined} onClick={() => select(item.id)}>{words.sentence(item, flow)}</button>
                    : <span>{words.sentence(item, flow)}</span>}
                  <ul>
                    {graph.edges.filter((candidate) => candidate.from === item.id && candidate.kind !== 'link').map((candidate) => {
                      const target = graph.nodes.find((other) => other.id === candidate.to);
                      const text = [words.cargo(candidate), candidate.detail, words.count(candidate)].filter(Boolean).join(', ');
                      return <li key={candidate.id}><button type="button" className="btn-link" onClick={() => select(candidate.id)}>{t('To {{name}}: {{what}}', { name: target ? words.title(target, flow) : '', what: text })}</button></li>;
                    })}
                  </ul>
                </li>
              ))}
            </ol>
          </details>
        </>
      )}
    </section>
  );
}
