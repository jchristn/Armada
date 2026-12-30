import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { getVoyageFlow } from 'armada-ai-client';
import type { Voyage } from 'armada-ai-client/types/models';
import { useLocale } from '../../../context/LocaleContext';
import { NARROW_WIDTH } from '../../../lib/missionFlowLayout';
import { useLiveRefresh } from '../../../lib/useLiveRefresh';
import { buildVoyageGraph, missionNodeId, voyageAsFlow, voyageLanes, voyageStats, type VoyageLane } from '../../../lib/voyageFlow';
import { layoutVoyage } from '../../../lib/voyageFlowLayout';
import FlowCanvas from './FlowCanvas';
import FlowIcon from './FlowIcon';
import FlowPanel from './FlowPanel';
import FlowSteps from './FlowSteps';
import { VoyageStatsStrip } from './FlowSummary';
import { focusFlowNode, useElementWidth, useFlowLink, useFlowRead, useFlowStep, useFlowTicking } from './useFlowPage';
import { useFlowWords } from './useFlowWords';
import './MissionFlow.css';

/** A voyage with more missions than this starts with each of them as one card. */
const OPEN_MISSIONS = 8;
const OPEN_MISSIONS_NARROW = 2;

interface VoyageFlowViewProps {
  voyage: Voyage;
  /** The vessel's MaxParallelMissionsPerVoyage (0 is unlimited), or undefined when not known. */
  missionLimit?: number;
}

const holds = (lane: VoyageLane, step: string | null) => lane.graph.nodes.some((node) => node.id === step) || lane.graph.edges.some((edge) => edge.id === step);

/** Every mission of a voyage with every step in it, from who asked to how it ended. Give it the voyage id as its key. */
export default function VoyageFlowView({ voyage, missionLimit }: VoyageFlowViewProps) {
  const { t } = useLocale();
  const root = useRef<HTMLElement>(null);
  const width = useElementWidth(root);
  const direction = width > 0 && width < NARROW_WIDTH ? 'down' : 'across';
  const { data, error, now, reload, tick } = useFlowRead(voyage.id, (id) => getVoyageFlow(id));
  useEffect(() => { void reload(); }, [reload, voyage.status]);
  const { step, select } = useFlowStep();

  const lanes = useMemo(() => (data ? voyageLanes(data) : null), [data]);
  const ids = useMemo(() => [voyage.id, ...(lanes?.flatMap((lane) => lane.flow.stages.map((stage) => stage.missionId)) ?? [])], [voyage.id, lanes]);
  useLiveRefresh(['mission.', 'voyage.'], () => { void reload(); }, (message) => {
    const text = JSON.stringify(message.data ?? '');
    return ids.some((id) => text.includes(id));
  });

  // How the voyage starts is decided once, by its size then, so a mission added later closes nothing.
  const start = useRef<{ closed: boolean; except: string | null } | null>(null);
  if (!start.current && lanes && lanes.length > 0) {
    start.current = { closed: lanes.length > (direction === 'down' ? OPEN_MISSIONS_NARROW : OPEN_MISSIONS), except: lanes.find((lane) => holds(lane, step))?.id ?? null };
  }
  const [choices, setChoices] = useState<Readonly<Record<string, boolean>>>({});
  const { closed = false, except = null } = start.current ?? {};
  const collapsed = useMemo(() => new Set((lanes ?? []).filter((lane) => choices[lane.id] ?? (closed && lane.id !== except)).map((lane) => lane.id)), [lanes, choices, closed, except]);
  const toggle = useCallback((id: string) => setChoices((current) => ({ ...current, [id]: !collapsed.has(id) })), [collapsed]);
  const setAll = (value: boolean) => setChoices(Object.fromEntries((lanes ?? []).map((lane) => [lane.id, value])));

  const words = useFlowWords(now);
  const flow = useMemo(() => (data ? voyageAsFlow(data, voyage.description) : null), [data, voyage.description]);
  /** Every step, also those of a collapsed mission: a link to one still opens it. */
  const whole = useMemo(() => (data && lanes ? buildVoyageGraph(data, lanes, new Set()) : null), [data, lanes]);
  const graph = useMemo(() => (data && lanes ? buildVoyageGraph(data, lanes, collapsed) : null), [data, lanes, collapsed]);
  const layout = useMemo(() => (graph && lanes ? layoutVoyage(graph, lanes, direction) : null), [graph, lanes, direction]);
  const stats = useMemo(() => (data && lanes ? voyageStats(data, lanes, now) : null), [data, lanes, now]);
  useFlowTicking(stats?.open ?? false, tick);
  useFlowLink(root, !!graph, voyage.id);

  const edge = whole?.edges.find((candidate) => candidate.id === step && !candidate.between) ?? null;
  const node = whole?.nodes.find((candidate) => candidate.id === (edge ? edge.from : step) && ['request', 'run', 'result'].includes(candidate.kind)) ?? null;
  const lane = node?.kind === 'run' ? lanes?.find((candidate) => holds(candidate, node.id)) ?? null : null;
  const heading = lane ? missionNodeId(lane.id) : null;
  // In a collapsed mission the card of the mission stands for the step.
  const selectedId = node ? (lane && collapsed.has(lane.id) ? heading : edge?.id ?? node.id) : null;
  const close = useCallback(() => {
    select(null);
    focusFlowNode(root.current, node?.id, heading);
  }, [node, heading, select]);

  const running = stats?.running ?? 0;
  const several = (lanes?.length ?? 0) > 1;
  return (
    <section ref={root} id="flow" className="card mflow" aria-labelledby="mflow-title" style={{ marginBottom: 20 }} data-testid="voyage-flow">
      <header className="mflow-header">
        <h3 id="mflow-title" title={t('Who asked, every mission with each of its steps, and how the voyage ended.')}>{t('Flow')}</h3>
        {stats && stats.flow.reworkRounds > 0 && <span className="mflow-legend"><i aria-hidden="true" />{t('Work that came back')}</span>}
        {lanes && lanes.length > 0 && (
          <span className="readiness-pill ready" title={t('Logical missions of this voyage running now, against the vessel\'s limit on missions running at once per voyage.')}>
            {missionLimit === undefined
              ? t('{{running}} running', { running })
              : missionLimit === 0
                ? t('{{running}} running (no limit)', { running })
                : t('{{running}} / {{limit}} running', { running, limit: missionLimit })}
          </span>
        )}
      </header>
      {error && (
        <div className="mflow-notice" role="status">
          <span>{data ? t('The voyage could not be read again, so this may be out of date: {{message}}', { message: error }) : t('The voyage could not be read: {{message}}', { message: error })}</span>
          <button type="button" className="btn btn-sm" onClick={() => void reload()}>{t('Retry')}</button>
        </div>
      )}
      {!data && !error && <p className="text-dim" role="status">{t('Loading...')}</p>}
      {lanes && lanes.length === 0 && <p className="text-dim">{t('No missions in this voyage.')}</p>}
      {data && lanes && lanes.length > 0 && flow && whole && graph && layout && stats && (
        <>
          <VoyageStatsStrip stats={stats} words={words} />
          {data.truncated && (
            <p className="mflow-notice">
              {lanes.length < data.missionCount
                ? t('{{shown}} of {{total}} missions are shown, the oldest first, because this voyage is very large. The numbers cover those; the table below lists every mission.', { shown: lanes.length, total: data.missionCount })
                : t('This voyage is very large, so not every step is shown. The numbers cover those shown; the table below lists every mission.')}
            </p>
          )}
          <FlowCanvas flow={flow} graph={graph} layout={layout} direction={direction} words={words} viewedId={null} selectedId={selectedId} onSelect={select} onToggle={toggle}
            label={t('The missions of this voyage and their steps. Use the arrow keys to move between them and Enter to open one.')} fitTitle={t('Zoom so the whole voyage fits.')}
            tools={several && (
              <>
                <button type="button" className="btn btn-sm" onClick={() => setAll(true)} disabled={collapsed.size === lanes.length}>{t('Collapse all')}</button>
                <button type="button" className="btn btn-sm" onClick={() => setAll(false)} disabled={collapsed.size === 0}>{t('Expand all')}</button>
              </>
            )} />
          {node && <FlowPanel flow={flow} graph={whole} stats={stats.flow} node={node} edge={edge} words={words} now={now} onClose={close} voyage={{ lanes, completedUtc: data.completedUtc }} />}
          <details className="mflow-list">
            <summary>{t('Missions and steps as a list')}</summary>
            <ol>
              {lanes.map((item) => {
                const before = lanes.find((other) => other.id === item.after);
                return (
                  <li key={item.id}>
                    <Link to={`/missions/${encodeURIComponent(item.id)}#flow`} title={t('Open the flow of this mission.')} data-i18n-skip="true">{item.title}</Link>{' '}
                    <span className={`mflow-status tone-${item.tone}`}><FlowIcon tone={item.tone} />{t(item.status)}</span>{' '}
                    {(item.integration || before) && <span className="text-dim">{item.integration ? t('Starts after every other mission') : t('Starts after {{name}}', { name: before!.title })}</span>}
                    <ol><FlowSteps flow={flow} graph={item.graph} words={words} onSelect={select} /></ol>
                  </li>
                );
              })}
            </ol>
          </details>
        </>
      )}
    </section>
  );
}
