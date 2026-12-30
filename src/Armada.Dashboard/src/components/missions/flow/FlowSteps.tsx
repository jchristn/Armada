import type { MissionFlow } from 'armada-ai-client/types/models';
import type { FlowGraph } from '../../../lib/missionFlow';
import type { FlowWords } from './useFlowWords';

interface FlowStepsProps {
  flow: MissionFlow;
  graph: FlowGraph;
  words: FlowWords;
  viewedId?: string | null;
  onSelect: (id: string) => void;
}

/** The drawing as list items: every step, and under it what it handed on. */
export default function FlowSteps({ flow, graph, words, viewedId = null, onSelect }: FlowStepsProps) {
  const { t } = words;
  return (
    <>
      {graph.nodes.map((item) => {
        const handovers = graph.edges.filter((edge) => edge.from === item.id && edge.kind !== 'link' && !edge.between);
        return (
          <li key={item.id}>
            {['request', 'run', 'result'].includes(item.kind)
              ? <button type="button" className="btn-link" aria-current={item.id === viewedId ? 'step' : undefined} onClick={() => onSelect(item.id)}>{words.sentence(item, flow)}</button>
              : <span>{words.sentence(item, flow)}</span>}
            {handovers.length > 0 && (
              <ul>
                {handovers.map((edge) => {
                  const target = graph.nodes.find((other) => other.id === edge.to);
                  const text = [words.cargo(edge), edge.detail, words.count(edge)].filter(Boolean).join(', ');
                  return <li key={edge.id}><button type="button" className="btn-link" onClick={() => onSelect(edge.id)}>{t('To {{name}}: {{what}}', { name: target ? words.title(target, flow) : '', what: text })}</button></li>;
                })}
              </ul>
            )}
          </li>
        );
      })}
    </>
  );
}
