import type { FlowEdge, FlowGraph } from './missionFlow';
import type { FlowBox, FlowDirection, FlowFrame, FlowLayout, FlowPoint, FlowRoute } from './missionFlowLayout';
import { ACROSS, DOWN, layoutFlow } from './missionFlowLayout';
import { lanesAtEnd, missionNodeId, type VoyageLane } from './voyageFlow';

/**
 * Where the missions of a voyage stand. Every mission is a frame that holds its heading and its own journey, laid out as on
 * its page. Wide, a mission stands right of the one it starts after, and missions side by side share a column. Narrow, they
 * stand in one column and the arrows that skip a mission run in rails beside it. Pure geometry, as in missionFlowLayout.
 */

/** Between the border of a mission and what it holds. */
export const FRAME_PADDING = 14;
export const FRAME_PADDING_DOWN = 10;
export const HEADING_HEIGHT = 62;
/** Between the heading and the first step. */
export const HEADING_GAP = 16;
/** Least width of a heading, and the width of a collapsed mission. */
export const MISSION_WIDTH = 300;
/** Height of a collapsed mission with one row of steps. */
export const COLLAPSED_HEIGHT = 116;
/** Steps in a row on a collapsed card, wide and narrow, and what each further row adds. The sizes are in MissionFlow.css. */
export const STEPS_ACROSS = 5;
export const STEPS_DOWN = 4;
export const STEP_ROW = 24;
export const LANE_GAP_X = 104;
export const LANE_GAP_Y = 36;
/** Where arrows between missions meet a frame or a card, from its top: the middle of a heading. */
export const ENTRY_Y = FRAME_PADDING + HEADING_HEIGHT / 2;
/** How far left of a column its arrows share one vertical line. */
const BUS = 36;
/** Between two rails, between the rails and the frames, and between where a rail arrives and where one leaves. */
const RAIL = 10;
const RAIL_GAP = 6;
const RAIL_OUT = 12;
/** Room of a label, which is centered on its point. */
const LABEL = { width: 180, height: 24 };

/** One mission laid out on its own, with the corner of its frame at 0,0. */
interface Block {
  id: string;
  width: number;
  height: number;
  collapsed: boolean;
  /** The runs, without the heading. */
  boxes: FlowBox[];
  routes: FlowRoute[];
}

interface Placed {
  boxes: Map<string, FlowBox>;
  frames: Map<string, FlowFrame>;
  routes: Map<string, FlowRoute>;
}

const moved = (route: FlowRoute, dx: number, dy: number): FlowRoute => ({
  ...route, points: route.points.map((point) => ({ x: point.x + dx, y: point.y + dy })), label: { x: route.label.x + dx, y: route.label.y + dy },
});

/** A collapsed card grows with its steps, so that every one of them shows its status. */
function collapsedHeight(steps: number, direction: FlowDirection): number {
  const rows = Math.ceil(steps / (direction === 'across' ? STEPS_ACROSS : STEPS_DOWN));
  return COLLAPSED_HEIGHT + Math.max(0, rows - 1) * STEP_ROW;
}

function blockOf(lane: VoyageLane, steps: number | undefined, direction: FlowDirection): Block {
  const collapsed = steps !== undefined;
  const id = missionNodeId(lane.id);
  const least = direction === 'across' ? MISSION_WIDTH : DOWN.width;
  if (collapsed) return { id, width: least, height: collapsedHeight(steps, direction), collapsed, boxes: [], routes: [] };
  const padding = direction === 'across' ? FRAME_PADDING : FRAME_PADDING_DOWN;
  const inner = layoutFlow(lane.graph, direction);
  // A loop can run left of the first step or below the last one, so the lines and their labels count too.
  let [left, top, right, bottom] = [Infinity, Infinity, -Infinity, -Infinity];
  const hold = (x: number, y: number, width = 0, height = 0) => {
    left = Math.min(left, x); top = Math.min(top, y); right = Math.max(right, x + width); bottom = Math.max(bottom, y + height);
  };
  for (const box of inner.boxes) hold(box.x, box.y, box.width, box.height);
  for (const route of inner.routes) {
    for (const point of route.points) hold(point.x, point.y);
    hold(route.label.x - LABEL.width / 2, route.label.y - LABEL.height / 2, LABEL.width, LABEL.height);
  }
  const empty = inner.boxes.length === 0;
  const body = padding + HEADING_HEIGHT + HEADING_GAP;
  const [dx, dy] = empty ? [0, 0] : [padding - left, body - top];
  return {
    id, collapsed,
    width: Math.max(least, empty ? 0 : right - left) + 2 * padding,
    height: empty ? HEADING_HEIGHT + 2 * padding : body + bottom - top + padding,
    boxes: inner.boxes.map((box) => ({ ...box, x: box.x + dx, y: box.y + dy })),
    routes: inner.routes.map((route) => moved(route, dx, dy)),
  };
}

const card = (id: string, x: number, y: number, width: number, height: number): FlowBox => ({ id, x, y, width, height, column: 0, lane: 0 });

function place(placed: Placed, block: Block, x: number, y: number, padding: number): void {
  const { id, width, height } = block;
  placed.frames.set(id, { id, x, y, width, height });
  placed.boxes.set(id, block.collapsed ? card(id, x, y, width, height) : card(id, x + padding, y + padding, width - 2 * padding, HEADING_HEIGHT));
  for (const box of block.boxes) placed.boxes.set(box.id, { ...box, x: box.x + x, y: box.y + y });
  for (const route of block.routes) placed.routes.set(route.id, moved(route, x, y));
}

/** Lay the voyage out. The graph is that of buildVoyageGraph for these lanes. */
export function layoutVoyage(graph: FlowGraph, lanes: readonly VoyageLane[], direction: FlowDirection): FlowLayout {
  const collapsed = new Map(graph.nodes.flatMap((node) => (node.mission?.collapsed ? [[node.id, node.mission.steps.length] as const] : [])));
  const blocks = lanes.map((lane) => blockOf(lane, collapsed.get(missionNodeId(lane.id)), direction));
  const placed: Placed = { boxes: new Map(), frames: new Map(), routes: new Map() };
  const between = graph.edges.filter((edge) => edge.between);
  const width = direction === 'across' ? placeAcross(placed, blocks, lanes, between) : placeDown(placed, blocks, lanes, between);
  const ordered = graph.nodes.map((node) => placed.boxes.get(node.id)).filter((box): box is FlowBox => !!box);
  const frames = [...placed.frames.values()];
  const bottom = Math.max(0, ...ordered.map((box) => box.y + box.height), ...frames.map((frame) => frame.y + frame.height));
  return {
    direction, width, height: bottom + (direction === 'across' ? ACROSS : DOWN).padding, boxes: ranked(ordered, lanes, placed.frames, direction),
    routes: graph.edges.map((edge) => placed.routes.get(edge.id)).filter((route): route is FlowRoute => !!route), frames,
  };
}

/**
 * The column and the lane of every box, for the arrow keys: its rank among all of them. Cards and headings count from the
 * line that joins them and from the edge of their mission, so that a collapsed and an open one side by side are level.
 */
function ranked(boxes: FlowBox[], lanes: readonly VoyageLane[], frames: Map<string, FlowFrame>, direction: FlowDirection): FlowBox[] {
  const own = new Map(boxes.map((box) => [box.id, box]));
  const at = new Map(boxes.map((box) => [box.id, { x: frames.get(box.id)?.x ?? box.x, y: frames.has(box.id) || direction === 'down' ? box.y : box.y + ENTRY_Y }]));
  for (const lane of lanes) {
    const id = missionNodeId(lane.id);
    const frame = frames.get(id);
    if (!frame) continue;
    if (direction === 'across') at.set(id, { x: frame.x, y: frame.y + ENTRY_Y });
    const runs = lane.graph.nodes.map((node) => own.get(node.id)).filter((box): box is FlowBox => !!box);
    const left = Math.min(...runs.map((box) => box.x));
    for (const box of runs) at.set(box.id, { x: frame.x + box.x - left, y: box.y + box.height / 2 });
  }
  const rank = (values: number[]) => new Map([...new Set(values)].sort((a, b) => a - b).map((value, index) => [value, index]));
  const columns = rank([...at.values()].map((point) => point.x));
  const rows = rank([...at.values()].map((point) => point.y));
  return boxes.map((box) => {
    const point = at.get(box.id) ?? box;
    return { ...box, column: columns.get(point.x) ?? 0, lane: rows.get(point.y) ?? 0 };
  });
}

/** A route without its label point, which is the middle of the line. */
function line(id: string, points: FlowPoint[]): FlowRoute {
  const [from, to] = [points[0], points[points.length - 1]];
  const label = points.length === 2 ? { x: (from.x + to.x) / 2, y: (from.y + to.y) / 2 } : { x: points[1].x, y: (points[1].y + points[2].y) / 2 };
  return { id, points, label, labelAbove: false };
}

// ==================== Wide ====================

/**
 * A tree on its side. Each mission starts at the top of a band that holds everything after it, so right of a mission with
 * nothing after it there is nothing in the way of its arrow. Integration stands in columns of its own after the rest.
 */
function placeAcross(placed: Placed, blocks: readonly Block[], lanes: readonly VoyageLane[], between: readonly FlowEdge[]): number {
  const { padding } = ACROSS;
  const last = lanesAtEnd(lanes);
  // Lanes come depth first, so a lane that does not go one deeper starts below everything before it in its half.
  const depth = new Map<string, number>();
  const tops: number[] = [];
  let first = 0;
  for (const half of [lanes.filter((lane) => !last.has(lane.id)), lanes.filter((lane) => last.has(lane.id))]) {
    let bottom = padding - LANE_GAP_Y;
    let before = first - 1;
    let deepest = first - 1;
    let top = padding;
    for (const lane of half) {
      const index = lanes.indexOf(lane);
      const own = lane.after && depth.has(lane.after) ? (depth.get(lane.after) ?? 0) + 1 : first;
      if (own <= before) top = bottom + LANE_GAP_Y;
      depth.set(lane.id, own);
      tops[index] = top;
      bottom = Math.max(bottom, top + blocks[index].height);
      before = own;
      deepest = Math.max(deepest, own);
    }
    first = deepest + 1;
  }
  const widths: number[] = Array.from({ length: first }, () => 0);
  lanes.forEach((lane, index) => { const column = depth.get(lane.id) ?? 0; widths[column] = Math.max(widths[column], blocks[index].width); });

  placed.boxes.set('request', card('request', padding, padding, ACROSS.width, ACROSS.height));
  let x = padding + ACROSS.width + LANE_GAP_X;
  const lefts = widths.map((width) => { const left = x; x += width + LANE_GAP_X; return left; });
  lanes.forEach((lane, index) => place(placed, blocks[index], lefts[depth.get(lane.id) ?? 0], tops[index], FRAME_PADDING));
  placed.boxes.set('result', card('result', x, padding, ACROSS.width, ACROSS.height));

  for (const edge of between) {
    const [from, to] = [placed.boxes.get(edge.from), placed.boxes.get(edge.to)];
    if (!from || !to) continue;
    const start = { x: from.x + from.width, y: (placed.frames.get(edge.from) ?? from).y + ENTRY_Y };
    const end = { x: to.x, y: (placed.frames.get(edge.to) ?? to).y + ENTRY_Y };
    const bus = (placed.frames.get(edge.to) ?? to).x - BUS;
    placed.routes.set(edge.id, line(edge.id, start.y === end.y ? [start, end] : [start, { x: bus, y: start.y }, { x: bus, y: end.y }, end]));
  }
  return x + ACROSS.width + padding;
}

// ==================== Narrow ====================

interface Rail {
  from: number;
  to: number;
  edges: FlowEdge[];
}

/** Which rail each group of arrows runs in, 0 being the outermost. Rails that are free again are used again. */
function assign(rails: Rail[]): { place: Map<string, number>; count: number } {
  const place = new Map<string, number>();
  const open: Rail[][] = [];
  for (const rail of rails) {
    let index = open.findIndex((others) => others.every((other) => other.to < rail.from || other.from > rail.to));
    if (index < 0) { index = open.length; open.push([]); }
    open[index].push(rail);
    for (const edge of rail.edges) place.set(edge.id, index);
  }
  return { place, count: open.length };
}

function placeDown(placed: Placed, blocks: readonly Block[], lanes: readonly VoyageLane[], between: readonly FlowEdge[]): number {
  const { padding, gapY } = DOWN;
  // One width for all: that of the widest mission.
  const width = Math.max(DOWN.width + 2 * FRAME_PADDING_DOWN, ...blocks.map((block) => block.width));
  const order = new Map<string, number>([['request', 0], ...blocks.map((block, index) => [block.id, index + 1] as const), ['result', blocks.length + 1]]);
  const ends = new Set(['result', ...lanes.filter((lane) => lane.integration).map((lane) => missionNodeId(lane.id))]);
  const grouped = (edges: FlowEdge[], key: (edge: FlowEdge) => string): Rail[] => {
    const rails = new Map<string, Rail>();
    for (const edge of edges) {
      const [from, to] = [order.get(edge.from) ?? 0, order.get(edge.to) ?? 0];
      const rail = rails.get(key(edge));
      if (rail) { rail.from = Math.min(rail.from, from); rail.to = Math.max(rail.to, to); rail.edges.push(edge); } else rails.set(key(edge), { from, to, edges: [edge] });
    }
    return [...rails.values()];
  };
  const skips = between.filter((edge) => order.has(edge.from) && order.has(edge.to) && (order.get(edge.to) ?? 0) !== (order.get(edge.from) ?? 0) + 1);
  // Left, the arrows of one source share a rail; right, those of one target do. The longest ones run outermost.
  const left = assign(grouped(skips.filter((edge) => !ends.has(edge.to)), (edge) => edge.from).sort((a, b) => a.from - b.from || b.to - a.to));
  const right = assign(grouped(skips.filter((edge) => ends.has(edge.to)), (edge) => edge.to).sort((a, b) => b.to - a.to || a.from - b.from));
  const room = (count: number) => (count > 0 ? count * RAIL + RAIL_GAP : 0);
  const x = padding + room(left.count);
  const outer = x + width + room(right.count);

  let y = padding;
  placed.boxes.set('request', card('request', x, y, width, DOWN.height));
  y += DOWN.height + gapY;
  for (const block of blocks) {
    place(placed, { ...block, width }, x, y, FRAME_PADDING_DOWN);
    y += block.height + gapY;
  }
  placed.boxes.set('result', card('result', x, y, width, DOWN.height));

  for (const edge of between) {
    const [from, to] = [placed.boxes.get(edge.from), placed.boxes.get(edge.to)];
    if (!from || !to) continue;
    const [around, target] = [placed.frames.get(edge.from) ?? from, placed.frames.get(edge.to) ?? to];
    const rail = left.place.get(edge.id) ?? right.place.get(edge.id);
    if (rail === undefined) {
      const middle = x + 28;
      placed.routes.set(edge.id, line(edge.id, [{ x: middle, y: around.y + around.height }, { x: middle, y: to.y }]));
      continue;
    }
    const onLeft = left.place.has(edge.id);
    const railX = onLeft ? padding + rail * RAIL : outer - rail * RAIL;
    const side = (box: FlowBox) => (onLeft ? box.x : box.x + box.width);
    const [startY, endY] = [around.y + ENTRY_Y + RAIL_OUT, target.y + ENTRY_Y];
    placed.routes.set(edge.id, line(edge.id, [{ x: side(from), y: startY }, { x: railX, y: startY }, { x: railX, y: endY }, { x: side(to), y: endY }]));
  }
  return outer + padding;
}
