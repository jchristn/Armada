import type { MissionFlow } from 'armada-ai-client/types/models';
import type { FlowEdge, FlowEdgeKind, FlowGraph, FlowNode } from '@dashboard/lib/missionFlow';
import { placeNodes } from '@dashboard/lib/missionFlowLayout';
import type { FlowWords } from '@dashboard/lib/missionFlowWords';

/** Lanes a card on a phone is moved in by at most, so a long run of reworks keeps its cards readable. */
export const MAX_INDENT = 3;

/** On a phone (a phone in landscape too), panes at least this wide put linked missions in a column of their own. */
export const FLOW_COLUMNS_MIN_WIDTH = 600;
/**
 * On a tablet linked missions get a column of their own from this pane width: the mission beside its list in portrait
 * (an iPad 13 or an Android tablet) is about 430 to 470 wide.
 */
export const FLOW_TABLET_COLUMNS_MIN_WIDTH = 420;

/** One card of the flow on the phone and what came into it. */
export interface FlowItem {
  node: FlowNode;
  /** 1 for the first run of the first stage, in the order the work took; 0 for the request, the result and linked missions. */
  step: number;
  /** How far the card is moved in: the lane of the dashboard's chart, so a branch or a rework stands apart. */
  indent: number;
  /** The handover into this card, when there is one. */
  incoming: FlowEdge | null;
  /** The card the handover came from, when it is not the card just before. */
  from: FlowNode | null;
}

/** Whether a node opens its sheet; a linked mission opens its own page instead. */
export const opensSheet = (node: FlowNode): boolean => node.kind === 'request' || node.kind === 'run' || node.kind === 'result';

/** The cards of a journey in the order the work took, each with the handover into it. */
export function flowItems(graph: FlowGraph): FlowItem[] {
  const cells = placeNodes(graph);
  const byId = new Map(graph.nodes.map((node) => [node.id, node]));
  let runs = 0;
  return graph.nodes.map((node, index) => {
    const incoming = graph.edges.find((edge) => edge.to === node.id) ?? null;
    const previous = index > 0 ? graph.nodes[index - 1] : null;
    const from = incoming && incoming.from !== previous?.id ? byId.get(incoming.from) ?? null : null;
    if (node.kind === 'run') runs += 1;
    // A linked mission hangs off the step it came from, one level in; the chart's lanes would make a staircase of them.
    const indent = node.kind === 'link' || node.kind === 'more' ? 1 : node.kind === 'parent' ? 0 : Math.min(MAX_INDENT, cells.get(node.id)?.lane ?? 0);
    return { node, step: node.kind === 'run' ? runs : 0, indent, incoming, from };
  });
}

/** Whether a pane this wide shows the linked missions in a column beside the main chain, on a tablet or on a phone. */
export function flowSideColumn(paneWidth: number, tablet: boolean): boolean {
  return paneWidth >= (tablet ? FLOW_TABLET_COLUMNS_MIN_WIDTH : FLOW_COLUMNS_MIN_WIDTH);
}

/** Linked missions (parent, child, other slice, and the rest of them), which stand beside the main chain on a wide pane. */
export const isLinked = (node: FlowNode): boolean => node.kind === 'parent' || node.kind === 'link' || node.kind === 'more';

/**
 * The main chain (the request, every run in order, the result) and the linked missions apart. A linked card always says
 * which step it hangs off, and a step whose handover came from a linked card shows none in the chain.
 */
export function splitFlowItems(items: readonly FlowItem[]): { main: FlowItem[]; linked: FlowItem[] } {
  const byId = new Map(items.map((item) => [item.node.id, item.node]));
  const main = items.filter((item) => !isLinked(item.node)).map((item, index, list) => {
    const incoming = item.incoming && byId.get(item.incoming.from) && isLinked(byId.get(item.incoming.from)!) ? null : item.incoming;
    const previous = index > 0 ? list[index - 1].node.id : null;
    return { ...item, indent: item.indent, incoming, from: incoming && incoming.from !== previous ? byId.get(incoming.from) ?? null : null };
  });
  const linked = items.filter((item) => isLinked(item.node)).map((item) => ({
    ...item,
    indent: 0,
    incoming: item.node.kind === 'parent' ? null : item.incoming,
    from: item.incoming && item.node.kind !== 'parent' ? byId.get(item.incoming.from) ?? null : null,
  }));
  return { main, linked };
}

/** Work that came back or ran again, which the list marks as such. */
export const isLoop = (kind: FlowEdgeKind): boolean => kind === 'rework' || kind === 'retry' || kind === 'tierUp' || kind === 'rescue';

/** What a handover says in words: what was handed over, its detail and its count, and where it came from when that is not the card before. */
export function handoverText(item: FlowItem, flow: MissionFlow, words: FlowWords): string | null {
  const edge = item.incoming;
  if (!edge) return null;
  const what = [words.cargo(edge), edge.detail, words.count(edge)].filter(Boolean).join(', ');
  return item.from ? words.t('From {{name}}: {{what}}', { name: words.title(item.from, flow), what }) : what;
}

/** One part of a section of the step sheet: prose as the employee wrote it, or a fact. */
export type FlowBlock =
  | { kind: 'prose'; label?: string; text: string }
  | { kind: 'fact'; label: string; value: string };

/** A section as text for the clipboard: prose as its markdown source, facts as "Label: value". */
export function sectionMarkdown(title: string, blocks: readonly FlowBlock[]): string {
  const lines = [`## ${title}`];
  for (const block of blocks) {
    if (block.kind === 'fact') lines.push(`${block.label}: ${block.value}`);
    else lines.push(block.label ? `### ${block.label}\n\n${block.text}` : block.text);
  }
  return lines.join('\n\n');
}
