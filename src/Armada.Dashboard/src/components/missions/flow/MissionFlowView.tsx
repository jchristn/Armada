import { useCallback, useEffect, useMemo, useRef } from 'react';
import { Link } from 'react-router-dom';
import { getMissionFlow } from 'armada-ai-client';
import type { Mission } from 'armada-ai-client/types/models';
import { useLocale } from '../../../context/LocaleContext';
import { buildFlowGraph, flowOfMission, flowStats, flowTimeline, viewedNodeId } from '../../../lib/missionFlow';
import { NARROW_WIDTH } from '../../../lib/missionFlowLayout';
import { useLiveRefresh } from '../../../lib/useLiveRefresh';
import FlowCanvas from './FlowCanvas';
import FlowPanel from './FlowPanel';
import FlowSteps from './FlowSteps';
import { FlowStatsStrip, FlowTimeBars } from './FlowSummary';
import { FLOW_HASH, focusFlowNode, useElementWidth, useFlowLink, useFlowRead, useFlowStep, useFlowTicking } from './useFlowPage';
import { useFlowWords } from './useFlowWords';
import './MissionFlow.css';

/** The journey of the logical mission this mission is a stage of: who had it, what they handed over, what it took and how it ended. */
export default function MissionFlowView({ mission }: { mission: Mission }) {
  const { t } = useLocale();
  const root = useRef<HTMLElement>(null);
  const width = useElementWidth(root);
  const { data: whole, error: failed, now, reload: load, tick } = useFlowRead(mission.id, (id) => getMissionFlow(id));
  useEffect(() => { void load(); }, [load, mission.status]);
  // Without the journey the page still knows this one stage.
  const flow = useMemo(() => whole ?? (failed ? flowOfMission(mission) : null), [whole, failed, mission]);

  const ids = useMemo(() => [mission.id, mission.voyageId, ...(flow?.stages.map((stage) => stage.missionId) ?? []), ...(flow?.links.map((link) => link.missionId) ?? [])].filter((id): id is string => !!id), [flow, mission.id, mission.voyageId]);
  useLiveRefresh(['mission.', 'voyage.'], () => { void load(); }, (message) => {
    const text = JSON.stringify(message.data ?? '');
    return ids.some((id) => text.includes(id));
  });

  const words = useFlowWords(now);
  const graph = useMemo(() => (flow ? buildFlowGraph(flow) : null), [flow]);
  const timeline = useMemo(() => (flow ? flowTimeline(flow, now) : null), [flow, now]);
  const stats = useMemo(() => (flow && timeline ? flowStats(flow, timeline) : null), [flow, timeline]);
  useFlowTicking(timeline?.open ?? false, tick);
  useFlowLink(root, !!graph, mission.id);

  const { step, select } = useFlowStep();
  const edge = graph?.edges.find((candidate) => candidate.id === step && candidate.kind !== 'link') ?? null;
  const node = graph?.nodes.find((candidate) => candidate.id === (edge ? edge.from : step) && ['request', 'run', 'result'].includes(candidate.kind)) ?? null;
  const selectedId = node ? edge?.id ?? node.id : null;
  const close = useCallback(() => {
    select(null);
    focusFlowNode(root.current, node?.id);
  }, [node, select]);

  const viewedId = graph ? viewedNodeId(graph, mission.id) : null;
  const latestRun = (missionId: string) => { if (graph) select(viewedNodeId(graph, missionId)); };
  const direction = width > 0 && width < NARROW_WIDTH ? 'down' : 'across';

  return (
    <section ref={root} id="flow" className="card mflow" aria-labelledby="mflow-title" style={{ marginBottom: '1rem' }}>
      <header className="mflow-header">
        <h3 id="mflow-title" title={t('Every employee this mission passed through, what each handed over, and how it ended.')}>{t('Flow')}</h3>
        {graph && stats && stats.reworkRounds > 0 && <span className="mflow-legend"><i aria-hidden="true" />{t('Work that came back')}</span>}
        {mission.voyageId && <Link className="mflow-back" to={`/voyages/${encodeURIComponent(mission.voyageId)}${FLOW_HASH}`} title={t('Open the voyage that this mission belongs to, with all of its missions.')}>{t('Back to the voyage')}</Link>}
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
          <div className="mflow-stage">
            <FlowCanvas key={whole ? 'whole' : 'one'} flow={flow} graph={graph} direction={direction} words={words} viewedId={viewedId} selectedId={selectedId} onSelect={select} />
            <FlowTimeBars timeline={timeline} words={words} selectedStageId={node?.stage?.missionId ?? null} onSelect={latestRun} />
          </div>
          {node && <FlowPanel flow={flow} graph={graph} stats={stats} node={node} edge={edge} words={words} now={now} onClose={close} />}
          <details className="mflow-list">
            <summary>{t('Steps as a list')}</summary>
            <ol>
              <FlowSteps flow={flow} graph={graph} words={words} viewedId={viewedId} onSelect={select} />
            </ol>
          </details>
        </>
      )}
    </section>
  );
}
