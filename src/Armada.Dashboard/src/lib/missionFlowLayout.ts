import type { FlowEdge, FlowGraph, FlowNode } from './missionFlow';

/**
 * Where the nodes and edges of a mission's journey stand. Wide, the work runs left to right and every rework, retry and
 * rescue gets a lane of its own below, under the stage it does again, so a loop looks like one. Narrow, everything is one
 * column from top to bottom and a lane is a step to the right. Pure geometry, so the tests can check it.
 */

export type FlowDirection = 'across' | 'down';

export interface FlowSize {
  width: number;
  height: number;
  /** Between two columns: room for a label and an arrow. */
  gapX: number;
  /** Between two lanes. */
  gapY: number;
  padding: number;
  /** Height of a linked mission, which says less than a run. */
  compact: number;
}

export const ACROSS: FlowSize = { width: 212, height: 148, gapX: 104, gapY: 62, padding: 24, compact: 92 };
export const DOWN: FlowSize = { width: 252, height: 148, gapX: 0, gapY: 52, padding: 14, compact: 92 };
/** How far one lane stands to the right in the narrow layout, and how many steps show. */
export const LANE_STEP = 22;
const MAX_STEPS = 2;

/** Below this width the journey runs from top to bottom. */
export const NARROW_WIDTH = 620;

export interface FlowBox {
  id: string;
  x: number;
  y: number;
  width: number;
  height: number;
  column: number;
  lane: number;
}

export interface FlowPoint {
  x: number;
  y: number;
}

export interface FlowRoute {
  id: string;
  points: FlowPoint[];
  /** Middle of the label. */
  label: FlowPoint;
  /** Whether the label sits above the line (in a gap between columns) or on it. */
  labelAbove: boolean;
}

/** The border around one mission of a voyage. */
export interface FlowFrame {
  /** Id of the mission's heading node. */
  id: string;
  x: number;
  y: number;
  width: number;
  height: number;
}

export interface FlowLayout {
  direction: FlowDirection;
  width: number;
  height: number;
  boxes: FlowBox[];
  routes: FlowRoute[];
  frames?: FlowFrame[];
}

interface Cell {
  column: number;
  lane: number;
}

/** The column and the lane of every node. Two nodes never share a cell: a new lane is always an unused one. */
export function placeNodes(graph: FlowGraph): Map<string, Cell> {
  const cells = new Map<string, Cell>();
  const into = new Map<string, FlowEdge>();
  for (const edge of graph.edges) if (!into.has(edge.to)) into.set(edge.to, edge);
  const continued = new Set<string>();
  let lanes = 0;
  const newLane = () => { lanes += 1; return lanes - 1; };
  for (const node of graph.nodes) {
    const edge = into.get(node.id);
    const from = edge ? cells.get(edge.from) : undefined;
    if (!edge || !from) {
      cells.set(node.id, { column: 0, lane: newLane() });
    } else if (edge.kind === 'forward' || edge.kind === 'link') {
      const straight = !continued.has(edge.from);
      continued.add(edge.from);
      cells.set(node.id, { column: from.column + 1, lane: straight ? from.lane : newLane() });
    } else if (edge.kind === 'rework') {
      const again = edge.again ? cells.get(edge.again) : undefined;
      cells.set(node.id, { column: again?.column ?? Math.max(1, from.column - 1), lane: newLane() });
    } else {
      cells.set(node.id, { column: from.column, lane: newLane() });
    }
  }
  return cells;
}

/** Lay the journey out. */
export function layoutFlow(graph: FlowGraph, direction: FlowDirection, size: FlowSize = direction === 'across' ? ACROSS : DOWN): FlowLayout {
  const cells = placeNodes(graph);
  let top = size.padding;
  const boxes = graph.nodes.map((node): FlowBox => {
    const cell = cells.get(node.id) ?? { column: 0, lane: 0 };
    const height = isCompact(node) ? size.compact : size.height;
    if (direction === 'across') {
      const y = size.padding + cell.lane * (size.height + size.gapY) + (size.height - height) / 2;
      return { id: node.id, x: size.padding + cell.column * (size.width + size.gapX), y, width: size.width, height, ...cell };
    }
    const y = top;
    top += height + size.gapY;
    return { id: node.id, x: size.padding + Math.min(MAX_STEPS, cell.lane) * LANE_STEP, y, width: size.width, height, ...cell };
  });
  const byId = new Map(boxes.map((box) => [box.id, box]));
  const order = new Map(boxes.map((box, index) => [box.id, index]));
  const right = Math.max(0, ...boxes.map((box) => box.x + box.width));
  let outside = 0;
  const routes: FlowRoute[] = [];
  for (const edge of graph.edges) {
    const from = byId.get(edge.from);
    const to = byId.get(edge.to);
    if (!from || !to) continue;
    if (direction === 'across') {
      routes.push({ id: edge.id, ...routeAcross(edge, from, to, size) });
    } else {
      const next = (order.get(to.id) ?? 0) === (order.get(from.id) ?? 0) + 1;
      routes.push({ id: edge.id, ...(next ? routeDown(from, to, size) : routeAround(from, to, right + 12 + 8 * outside++, size)) });
    }
  }
  const bottom = Math.max(0, ...boxes.map((box) => box.y + box.height));
  return { direction, width: right + size.padding + (outside > 0 ? 12 + 8 * outside : 0), height: bottom + size.padding, boxes, routes };
}

/** Linked missions are drawn smaller than the runs of this one. */
export const isCompact = (node: FlowNode): boolean => node.kind === 'parent' || node.kind === 'link' || node.kind === 'more';

const middleY = (box: FlowBox) => box.y + box.height / 2;
const middleX = (box: FlowBox) => box.x + box.width / 2;

function routeAcross(edge: FlowEdge, from: FlowBox, to: FlowBox, size: FlowSize): Omit<FlowRoute, 'id'> {
  const forward = to.column > from.column;
  if (forward && to.lane === from.lane && to.column === from.column + 1) {
    const y = middleY(from);
    return { points: [{ x: from.x + from.width, y }, { x: to.x, y }], label: { x: (from.x + from.width + to.x) / 2, y }, labelAbove: true };
  }
  if (forward) {
    // Out of the right side, along the near edge of the gap, and into the lane of the target.
    const x = from.x + from.width + 14;
    return {
      points: [{ x: from.x + from.width, y: middleY(from) }, { x, y: middleY(from) }, { x, y: middleY(to) }, { x: to.x, y: middleY(to) }],
      label: { x: (x + to.x) / 2, y: middleY(to) },
      labelAbove: true,
    };
  }
  if (to.column === from.column && to.lane === from.lane + 1) {
    const x = middleX(from);
    return { points: [{ x, y: from.y + from.height }, { x, y: to.y }], label: { x, y: (from.y + from.height + to.y) / 2 }, labelAbove: false };
  }
  // Back: out of the bottom, through the gap below the lane, down the gap left of the target and into its left side.
  const y = from.y + from.height + size.gapY / 2;
  const x = to.x - 28;
  const start = edge.kind === 'rework' ? middleX(from) : middleX(from) - 24;
  return {
    points: [{ x: start, y: from.y + from.height }, { x: start, y }, { x, y }, { x, y: middleY(to) }, { x: to.x, y: middleY(to) }],
    label: { x: (start + x) / 2, y },
    labelAbove: false,
  };
}

function routeDown(from: FlowBox, to: FlowBox, size: FlowSize): Omit<FlowRoute, 'id'> {
  const start = from.x + 28;
  const end = to.x + 28;
  const top = from.y + from.height;
  const label = { x: Math.max(start, end) + 92, y: top + size.gapY / 2 };
  if (start === end) return { points: [{ x: start, y: top }, { x: end, y: to.y }], label, labelAbove: false };
  const y = top + 14;
  return { points: [{ x: start, y: top }, { x: start, y }, { x: end, y }, { x: end, y: to.y }], label, labelAbove: false };
}

function routeAround(from: FlowBox, to: FlowBox, x: number, size: FlowSize): Omit<FlowRoute, 'id'> {
  return {
    points: [{ x: from.x + from.width, y: middleY(from) }, { x, y: middleY(from) }, { x, y: middleY(to) }, { x: to.x + to.width, y: middleY(to) }],
    label: { x: to.x + 120, y: to.y - size.gapY / 2 },
    labelAbove: false,
  };
}

/** An SVG path along the points with rounded corners. */
export function roundedPath(points: readonly FlowPoint[], radius = 10): string {
  if (points.length === 0) return '';
  let path = `M${points[0].x} ${points[0].y}`;
  for (let i = 1; i < points.length - 1; i++) {
    const [before, corner, after] = [points[i - 1], points[i], points[i + 1]];
    const into = Math.hypot(corner.x - before.x, corner.y - before.y);
    const out = Math.hypot(after.x - corner.x, after.y - corner.y);
    const r = Math.min(radius, into / 2, out / 2);
    if (r <= 0) { path += `L${corner.x} ${corner.y}`; continue; }
    path += `L${corner.x - ((corner.x - before.x) / into) * r} ${corner.y - ((corner.y - before.y) / into) * r}`;
    path += `Q${corner.x} ${corner.y} ${corner.x + ((after.x - corner.x) / out) * r} ${corner.y + ((after.y - corner.y) / out) * r}`;
  }
  const last = points[points.length - 1];
  return `${path}L${last.x} ${last.y}`;
}

/**
 * Where an arrow key goes from a node: to the nearest node on that side, in the same lane or column first. Home and End
 * go to the first and the last node. Null when there is nothing there or the key means nothing here.
 */
export function flowKeyTarget(layout: FlowLayout, id: string, key: string): string | null {
  const { boxes } = layout;
  if (key === 'Home') return boxes[0]?.id ?? null;
  if (key === 'End') return boxes[boxes.length - 1]?.id ?? null;
  const index = boxes.findIndex((box) => box.id === id);
  const from = boxes[index];
  if (!from) return null;
  if (layout.direction === 'down') {
    const step = key === 'ArrowDown' || key === 'ArrowRight' ? 1 : key === 'ArrowUp' || key === 'ArrowLeft' ? -1 : 0;
    return step === 0 ? null : boxes[index + step]?.id ?? null;
  }
  const horizontal = key === 'ArrowLeft' || key === 'ArrowRight';
  const sign = key === 'ArrowRight' || key === 'ArrowDown' ? 1 : key === 'ArrowLeft' || key === 'ArrowUp' ? -1 : 0;
  if (sign === 0) return null;
  let best: { id: string; score: number } | null = null;
  for (const box of boxes) {
    const along = sign * (horizontal ? box.column - from.column : box.lane - from.lane);
    if (along <= 0) continue;
    const across = Math.abs(horizontal ? box.lane - from.lane : box.column - from.column);
    const score = horizontal ? across * 100 + along : along + across * 10;
    if (!best || score < best.score) best = { id: box.id, score };
  }
  return best?.id ?? null;
}
