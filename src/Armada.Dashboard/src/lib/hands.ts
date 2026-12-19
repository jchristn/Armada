import type { AgentMessage, AgentTask, Consult, Escalation, Finding, LineageDetail } from 'armada-ai-client/types/models';

/*
 * The graph of hands of one piece of work: who gave what to whom, and how far it is from the start. Pure: it builds the
 * graph and its layout, and each client draws it.
 */

/** A hand: work, a question with its answer, a message, a finding, or a question that went up. */
export type HandKind = 'work' | 'consult' | 'message' | 'finding' | 'escalation';
export const HAND_KINDS: readonly HandKind[] = ['work', 'consult', 'message', 'finding', 'escalation'];

/** What each hand is, after "from" and before "to", as catalog keys. */
export const HAND_TEXT: Record<HandKind, string> = {
  work: 'Gave work', consult: 'Asked a question', message: 'Wrote a message', finding: 'Raised a finding', escalation: 'Passed a question up',
};

/** The person or people behind the work, where no employee is. */
export const PERSON_NODE = 'person';

export interface HandNode { id: string; /** Furthest hop it works at, or null when it only answers. */ hop: number | null }
export interface HandEdge { from: string; to: string; kind: HandKind; count: number; /** Furthest hop of these hands, or null when they count none. */ hop: number | null }
export interface HandGraph { nodes: HandNode[]; edges: HandEdge[] }

/** What was read beside the lineage itself. Each list may be short of some when the work is large. */
export interface HandSources {
  tasks?: readonly Pick<AgentTask, 'callerEmployeeId' | 'employeeId' | 'voyageId' | 'missionId' | 'kind' | 'hop'>[];
  consults?: readonly Pick<Consult, 'askerEmployeeId' | 'employeeId' | 'hop'>[];
  messages?: readonly Pick<AgentMessage, 'senderEmployeeId' | 'recipients' | 'hop'>[];
  findings?: readonly Pick<Finding, 'authorEmployeeId' | 'addresseeEmployeeId'>[];
  escalations?: readonly Pick<Escalation, 'employeeId' | 'holderEmployeeId' | 'answeredByEmployeeId'>[];
}

export function buildHands(detail: Pick<LineageDetail, 'lineage' | 'missions'>, sources: HandSources = {}): HandGraph {
  const root = detail.lineage.rootEmployeeId ?? PERSON_NODE;
  // Where a person asked for it the drawing starts at them, else at the employee it started with.
  const start = detail.lineage.rootKind === 'Person' ? PERSON_NODE : root;
  const nodes = new Map<string, HandNode>([[start, { id: start, hop: null }]]);
  const edges = new Map<string, HandEdge>();

  const touch = (id: string, hop: number | null) => {
    const node = nodes.get(id);
    if (!node) nodes.set(id, { id, hop: id === PERSON_NODE ? null : hop });
    else if (hop != null && id !== PERSON_NODE) node.hop = Math.max(node.hop ?? 0, hop);
  };
  const add = (kind: HandKind, from: string | null | undefined, to: string | null | undefined, hop: number | null, personal = false) => {
    const source = from || PERSON_NODE;
    const target = to || (personal ? PERSON_NODE : null);
    if (!target || source === target) return;
    touch(source, null);
    touch(target, hop);
    const key = `${source}|${target}|${kind}`;
    const edge = edges.get(key);
    if (edge) { edge.count += 1; if (hop != null) edge.hop = Math.max(edge.hop ?? 0, hop); } else edges.set(key, { from: source, to: target, kind, count: 1, hop });
  };

  if (start !== root && !(sources.tasks ?? []).some((task) => !task.callerEmployeeId && task.employeeId === root)) add('work', start, root, null);
  const tasks = (sources.tasks ?? []).filter((task) => task.kind !== 'Consult');
  const giver = new Map<string, string | null>();
  for (const task of tasks) {
    if (task.voyageId) giver.set(task.voyageId, task.employeeId);
    if (task.missionId) giver.set(task.missionId, task.employeeId);
    add('work', task.callerEmployeeId, task.employeeId, task.hop);
  }
  // A mission came from the employee whose assignment sent it out, else from where the work started.
  for (const mission of detail.missions) add('work', giver.get(mission.id) ?? giver.get(mission.voyageId ?? '') ?? (root === PERSON_NODE ? null : root), mission.employeeId, mission.hop);
  for (const consult of sources.consults ?? []) add('consult', consult.askerEmployeeId, consult.employeeId, consult.hop);
  for (const message of sources.messages ?? []) for (const recipient of message.recipients) add('message', message.senderEmployeeId, recipient.employeeId, message.hop, true);
  for (const finding of sources.findings ?? []) add('finding', finding.authorEmployeeId, finding.addresseeEmployeeId, null, true);
  for (const escalation of sources.escalations ?? []) add('escalation', escalation.employeeId, escalation.holderEmployeeId ?? escalation.answeredByEmployeeId, null, true);
  return { nodes: [...nodes.values()], edges: [...edges.values()] };
}

export const HAND_NODE_WIDTH = 190;
export const HAND_NODE_HEIGHT = 54;
const COLUMN_GAP = 120;
const ROW_GAP = 26;
const PADDING = 14;
const LANE = 12;

export interface HandBox { node: HandNode; x: number; y: number }
export interface HandPath { edge: HandEdge; d: string; /** Where its label goes. */ labelX: number; labelY: number }
export interface HandLayout { boxes: HandBox[]; paths: HandPath[]; width: number; height: number }

/** Left to right by distance from the start along any hand, each kind of hand between two employees in a lane of its own. */
export function layoutHands(graph: HandGraph): HandLayout {
  const depth = new Map<string, number>();
  if (graph.nodes.length > 0) depth.set(graph.nodes[0].id, 0);
  // Work decides the column where it can; the other hands place whoever got no work.
  for (const edges of [graph.edges.filter((edge) => edge.kind === 'work'), graph.edges]) {
    const queue = [...depth.keys()];
    while (queue.length > 0) {
      const id = queue.shift()!;
      for (const edge of edges) {
        const other = edge.from === id ? edge.to : edge.to === id ? edge.from : null;
        if (other && !depth.has(other)) { depth.set(other, depth.get(id)! + 1); queue.push(other); }
      }
    }
  }
  const rows = new Map<number, number>();
  const boxes = graph.nodes.map((node) => {
    const column = depth.get(node.id) ?? 0;
    const row = rows.get(column) ?? 0;
    rows.set(column, row + 1);
    return { node, x: PADDING + column * (HAND_NODE_WIDTH + COLUMN_GAP), y: PADDING + row * (HAND_NODE_HEIGHT + ROW_GAP) };
  });
  const at = new Map(boxes.map((box) => [box.node.id, box]));
  const lanes = new Map<string, number>();
  const tallest = Math.max(1, ...rows.values());
  const floor = PADDING + tallest * HAND_NODE_HEIGHT + (tallest - 1) * ROW_GAP;
  let right = 0;
  let passing = 0;
  const paths = graph.edges.flatMap((edge): HandPath[] => {
    const from = at.get(edge.from);
    const to = at.get(edge.to);
    if (!from || !to) return [];
    const pair = [edge.from, edge.to].sort().join('|');
    const lane = lanes.get(pair) ?? 0;
    lanes.set(pair, lane + 1);
    const shift = (lane % 2 === 0 ? 1 : -1) * Math.ceil(lane / 2) * LANE;
    const y1 = from.y + HAND_NODE_HEIGHT / 2 + shift;
    const y2 = to.y + HAND_NODE_HEIGHT / 2 + shift;
    if (from.x === to.x) {
      const x = from.x + HAND_NODE_WIDTH;
      const bend = x + COLUMN_GAP / 2 + lane * LANE;
      right = Math.max(right, bend);
      return [{ edge, d: `M ${x} ${y1} C ${bend} ${y1}, ${bend} ${y2}, ${x} ${y2}`, labelX: x + (bend - x) * 0.75, labelY: (y1 + y2) / 2 + (lane % 2 === 0 ? -1 : 1) * LANE }];
    }
    const forward = to.x > from.x;
    const x1 = forward ? from.x + HAND_NODE_WIDTH : from.x;
    const x2 = forward ? to.x : to.x + HAND_NODE_WIDTH;
    if (Math.abs(to.x - from.x) > HAND_NODE_WIDTH + COLUMN_GAP) {
      // Past a column: below every employee, so that no line runs through somebody it does not concern.
      passing += 1;
      const y = floor + passing * LANE * 1.5;
      const step = forward ? 1 : -1;
      const down = x1 + step * 70;
      const up = x2 - step * 70;
      return [{ edge, d: `M ${x1} ${y1} C ${x1 + step * 50} ${y1}, ${x1 + step * 20} ${y}, ${down} ${y} L ${up} ${y} C ${x2 - step * 20} ${y}, ${x2 - step * 50} ${y2}, ${x2} ${y2}`, labelX: (down + up) / 2, labelY: y }];
    }
    const curve = (x2 - x1) / 2;
    return [{ edge, d: `M ${x1} ${y1} C ${x1 + curve} ${y1}, ${x2 - curve} ${y2}, ${x2} ${y2}`, labelX: (x1 + x2) / 2, labelY: (y1 + y2) / 2 }];
  });
  const columns = Math.max(1, ...[...rows.keys()].map((column) => column + 1));
  return {
    boxes, paths,
    width: Math.max(PADDING * 2 + columns * HAND_NODE_WIDTH + (columns - 1) * COLUMN_GAP, right + PADDING * 3),
    height: floor + PADDING + passing * LANE * 1.5,
  };
}
