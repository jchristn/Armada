import { useId, useMemo } from 'react';
import { useNavigate } from 'react-router-dom';
import { useLocale } from '../../context/LocaleContext';
import { employeeHref } from '../../lib/employees';
import { HAND_KINDS, HAND_NODE_HEIGHT, HAND_NODE_WIDTH, HAND_TEXT, layoutHands, PERSON_NODE, type HandGraph } from '../../lib/hands';
import { guardShare } from '../../lib/guards';
import { clipText } from '../../lib/clipText';
import '../blackbox/BlackBox.css';
import '../feedback/Feedback.css';

interface HandsGraphProps {
  graph: HandGraph;
  nameOf: (employeeId: string) => string;
  /** Already-localized name of the person or people behind the work. */
  people: string;
  /** The limit on hands from agent to agent, or null when it is off or unknown. */
  hopLimit: number | null;
}

/** Who handed what to whom, left to right from where the work started, with how many of the allowed hops each is away. */
export default function HandsGraph({ graph, nameOf, people, hopLimit }: HandsGraphProps) {
  const { t } = useLocale();
  const navigate = useNavigate();
  const marker = useId().replace(/:/g, '');
  const layout = useMemo(() => layoutHands(graph), [graph]);
  const name = (id: string) => (id === PERSON_NODE ? people : nameOf(id));
  const kinds = HAND_KINDS.filter((kind) => graph.edges.some((edge) => edge.kind === kind));
  const hopText = (hop: number) => (hopLimit ? t('Hop {{used}} of {{limit}}', { used: hop, limit: hopLimit }) : t('Hop {{hop}}', { hop }));

  return (
    <div data-testid="hands-graph">
      <div className="cascade-legend" aria-hidden="true">
        {kinds.map((kind) => <span key={kind}><svg width="28" height="10"><line x1="0" y1="5" x2="28" y2="5" className={`hands-edge hands-edge-${kind}`} /></svg>{t(HAND_TEXT[kind])}</span>)}
      </div>
      <div className="cascade-graph">
        <svg width={layout.width} height={layout.height} viewBox={`0 0 ${layout.width} ${layout.height}`} role="group" aria-label={t('Who handed what to whom')}>
          <defs>
            {kinds.map((kind) => (
              <marker key={kind} id={`${marker}-${kind}`} viewBox="0 0 10 10" refX="9" refY="5" markerWidth="11" markerHeight="11" markerUnits="userSpaceOnUse" orient="auto-start-reverse"><path d="M 0 0 L 10 5 L 0 10 z" className={`hands-head hands-head-${kind}`} /></marker>
            ))}
          </defs>
          {layout.paths.map(({ edge, d, labelX, labelY }) => (
            <g key={`${edge.from}|${edge.to}|${edge.kind}`} data-hand={edge.kind}>
              <title>{`${name(edge.from)} → ${name(edge.to)}: ${t(HAND_TEXT[edge.kind])} (${edge.count})`}</title>
              <path d={d} className={`hands-edge hands-edge-${edge.kind}`} markerEnd={`url(#${marker}-${edge.kind})`} />
              {edge.count > 1 && <text x={labelX} y={labelY + 4} className="hands-count">{edge.count}×</text>}
            </g>
          ))}
          {layout.boxes.map(({ node, x, y }) => {
            const label = name(node.id);
            const share = node.hop != null && hopLimit ? guardShare({ used: node.hop, limit: hopLimit, enabled: true }) : null;
            const body = (
              <>
                <title>{node.hop ? `${label}, ${hopText(node.hop)}` : label}</title>
                <rect x={x} y={y} width={HAND_NODE_WIDTH} height={HAND_NODE_HEIGHT} rx={node.id === PERSON_NODE ? HAND_NODE_HEIGHT / 2 : 8} />
                <text x={x + 14} y={y + (node.hop ? 22 : HAND_NODE_HEIGHT / 2 + 4)}>{clipText(label, 24)}</text>
                {!!node.hop && <g className={`hands-hop is-${share?.level ?? 'ok'}`}><rect x={x + 12} y={y + 30} width={HAND_NODE_WIDTH - 24} height={18} rx={9} /><text x={x + HAND_NODE_WIDTH / 2} y={y + 43}>{hopText(node.hop)}</text></g>}
              </>
            );
            return (
              <g key={node.id} className="cascade-node" data-i18n-skip="true">
                {node.id === PERSON_NODE ? body : <a href={employeeHref(node.id)} aria-label={node.hop ? `${label} ${hopText(node.hop)}` : label} onClick={(event) => { event.preventDefault(); navigate(employeeHref(node.id)); }}>{body}</a>}
              </g>
            );
          })}
        </svg>
      </div>
      <details style={{ marginTop: '0.5rem' }}>
        <summary>{t('The same as a list')}</summary>
        <ul className="blackbox-list" aria-label={t('Who handed what to whom')}>
          {graph.edges.map((edge) => (
            <li key={`${edge.from}|${edge.to}|${edge.kind}`}><strong>{name(edge.from)}</strong> <span className="rtl-flip">→</span> <strong>{name(edge.to)}</strong>: {t(HAND_TEXT[edge.kind])}{edge.count > 1 && ` (${edge.count}×)`}{!!edge.hop && <span className="text-dim"> · {hopText(edge.hop)}</span>}</li>
          ))}
        </ul>
      </details>
    </div>
  );
}
