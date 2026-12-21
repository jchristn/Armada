import type { Employee, Freeze, Mission, OrganizationAdvice, OrganizationTreeNode } from 'armada-ai-client/types/models';
import type { OrganizationRow } from './employees';

/**
 * The model behind the Org Chart's chart and outline: which teams are open, the card status of each employee, where an
 * arrow key goes and how far the canvas zooms. No React and no DOM, so the tests and other clients can use it.
 */

/** Teams a person opened or closed by hand, by manager id. A team with no choice uses the default. */
export type OpenChoices = Readonly<Record<string, boolean>>;

/** Managers at a depth below this are open until somebody closes them: the roots, so the top two levels show. */
export const DEFAULT_OPEN_DEPTH = 1;

/** Where this browser keeps the open teams and the zoom. */
export const OPEN_STORAGE_KEY = 'armada_org_chart_open';
export const ZOOM_STORAGE_KEY = 'armada_org_chart_zoom';

/** Whether a manager's team is open. */
export function isOpen(choices: OpenChoices, id: string, depth: number): boolean {
  return choices[id] ?? depth < DEFAULT_OPEN_DEPTH;
}

/** Ids of the managers whose team is closed, which is what the outline and the chart leave out. */
export function collapsedIds(trees: readonly OrganizationTreeNode[], choices: OpenChoices): Set<string> {
  const closed = new Set<string>();
  const visit = (nodes: readonly OrganizationTreeNode[], depth: number) => {
    for (const node of nodes) {
      if (node.reports.length === 0) continue;
      if (!isOpen(choices, node.employee.id, depth)) closed.add(node.employee.id);
      visit(node.reports, depth + 1);
    }
  };
  visit(trees, 0);
  return closed;
}

/** Every team open, or every team closed. */
export function allOpen(trees: readonly OrganizationTreeNode[], open: boolean): Record<string, boolean> {
  const choices: Record<string, boolean> = {};
  const visit = (nodes: readonly OrganizationTreeNode[]) => {
    for (const node of nodes) {
      if (node.reports.length === 0) continue;
      choices[node.employee.id] = open;
      visit(node.reports);
    }
  };
  visit(trees);
  return choices;
}

/** The choices with these teams opened or closed. */
export function withOpen(choices: OpenChoices, ids: readonly string[], open: boolean): Record<string, boolean> {
  const next: Record<string, boolean> = { ...choices };
  for (const id of ids) next[id] = open;
  return next;
}

/** The choices kept in storage, or none when the text is missing or not what was written. */
export function parseOpenChoices(text: string | null | undefined): Record<string, boolean> {
  if (!text) return {};
  try {
    const value: unknown = JSON.parse(text);
    if (!value || typeof value !== 'object' || Array.isArray(value)) return {};
    return Object.fromEntries(Object.entries(value).filter((entry): entry is [string, boolean] => typeof entry[1] === 'boolean'));
  } catch {
    return {};
  }
}

/** Ids of the managers above an employee, top first, or an empty list when it is a root or not in the trees. */
export function managersAbove(trees: readonly OrganizationTreeNode[], employeeId: string): string[] {
  for (const node of trees) {
    if (node.employee.id === employeeId) return [];
    if (node.reports.some((report) => report.employee.id === employeeId)) return [node.employee.id];
    const below = managersAbove(node.reports, employeeId);
    if (below.length > 0) return [node.employee.id, ...below];
  }
  return [];
}

/** What a card says about an employee, worst first. */
export type CardStatus = 'Retired' | 'Frozen' | 'NeedsAttention' | 'Working' | 'Idle';

/** The words of each card status (English, translate with t()). */
export const CARD_STATUS_TEXT: Record<CardStatus, string> = {
  Retired: 'Retired',
  Frozen: 'Frozen',
  NeedsAttention: 'Needs attention',
  Working: 'Working',
  Idle: 'Idle',
};

/** The tag class that colors each card status. */
export const CARD_STATUS_CLASS: Record<CardStatus, string> = {
  Retired: 'retired',
  Frozen: 'frozen',
  NeedsAttention: 'attention',
  Working: 'working',
  Idle: 'idle',
};

/** What decides a card's status. */
export interface CardStatusFacts {
  employee: Pick<Employee, 'status'>;
  freeze?: Freeze | null;
  advice?: readonly OrganizationAdvice[];
  health?: OrganizationTreeNode['health'];
  /** Whether a mission of the employee is running now. */
  working?: boolean;
}

/** Retired, then frozen (by itself or by a team freeze), then advice or a poor report, then running work, else idle. */
export function cardStatus({ employee, freeze, advice, health, working }: CardStatusFacts): CardStatus {
  if (employee.status === 'Retired') return 'Retired';
  if (employee.status === 'Frozen' || freeze) return 'Frozen';
  if ((advice?.length ?? 0) > 0 || health === 'AtRisk' || health === 'Unhealthy') return 'NeedsAttention';
  return working ? 'Working' : 'Idle';
}

/** Ids of the employees with a mission that is running now. */
export function workingEmployeeIds(missions: readonly Pick<Mission, 'employeeId' | 'status'>[]): Set<string> {
  return new Set(missions.filter((mission) => mission.employeeId && mission.status === 'InProgress').map((mission) => mission.employeeId as string));
}

/** One or two letters for the avatar: the first letters of the first two words that start with a capital or a digit. */
export function initials(name: string): string {
  const words = name.trim().split(/\s+/).filter(Boolean);
  const strong = words.filter((word) => /^[\p{Lu}\p{N}]/u.test(word));
  const picked = (strong.length > 0 ? strong : words).slice(0, 2);
  return picked.map((word) => Array.from(word)[0] ?? '').join('').toUpperCase();
}

/** A hue from 0 to 359 for the avatar, the same for an id every time. */
export function avatarHue(id: string): number {
  let hash = 0;
  for (const char of id) hash = (hash * 31 + char.charCodeAt(0)) >>> 0;
  return hash % 360;
}

/**
 * Where an arrow key goes in the chart, which draws each team as a row below its manager: up to the manager, down to the
 * first report of an open team, left and right to the card beside it on the same level (in another team when it is the
 * last of its own), Home and End to the first and the last card. Null when there is nowhere to go.
 */
export function chartKeyTarget(rows: readonly OrganizationRow[], activeId: string | null, key: string): string | null {
  const index = rows.findIndex((row) => row.node.employee.id === activeId);
  const row = rows[index];
  if (!row) return null;
  const sameLevel = (step: 1 | -1) => {
    for (let at = index + step; at >= 0 && at < rows.length; at += step) if (rows[at].depth === row.depth) return rows[at].node.employee.id;
    return null;
  };
  switch (key) {
    case 'ArrowUp': return row.parentId;
    case 'ArrowDown': return row.expanded ? rows[index + 1]?.node.employee.id ?? null : null;
    case 'ArrowLeft': return sameLevel(-1);
    case 'ArrowRight': return sameLevel(1);
    case 'Home': return rows[0].node.employee.id;
    case 'End': return rows[rows.length - 1].node.employee.id;
    default: return null;
  }
}

/** What a key does to the team of the chosen card: Space toggles it, + opens it, - closes it. */
export function chartKeyToggle(key: string): 'toggle' | 'open' | 'close' | null {
  if (key === ' ' || key === 'Spacebar') return 'toggle';
  if (key === '+' || key === '=') return 'open';
  if (key === '-' || key === '_') return 'close';
  return null;
}

/** The zoom of the canvas: a step in or out, and the bounds. */
export const MIN_ZOOM = 0.25;
export const MAX_ZOOM = 1.5;
const ZOOM_STEP = 1.2;

/** A zoom kept between the bounds and rounded to two places. */
export function clampZoom(zoom: number): number {
  if (!Number.isFinite(zoom)) return 1;
  return Math.round(Math.min(MAX_ZOOM, Math.max(MIN_ZOOM, zoom)) * 100) / 100;
}

/** One step in (direction 1) or out (direction -1). */
export function stepZoom(zoom: number, direction: 1 | -1): number {
  return clampZoom(direction > 0 ? zoom * ZOOM_STEP : zoom / ZOOM_STEP);
}

/** The zoom at which a chart of this size fits the viewport, never larger than the real size. */
export function fitZoom(chart: { width: number; height: number }, viewport: { width: number; height: number }): number {
  if (chart.width <= 0 || chart.height <= 0) return 1;
  // Rounded down, so the fitted chart is never a pixel wider than the viewport.
  return clampZoom(Math.floor(Math.min(1, viewport.width / chart.width, viewport.height / chart.height) * 100) / 100);
}

/** The zoom kept in storage, or the real size. */
export function parseZoom(text: string | null | undefined): number {
  const value = Number(text);
  return text && Number.isFinite(value) ? clampZoom(value) : 1;
}

/** A chart framed in its viewport: the zoom and where the viewport scrolls to. */
export interface ChartFrame {
  zoom: number;
  scrollLeft: number;
  scrollTop: number;
}

/** Below this zoom a fitted chart is too small to read, so the chart stays at its actual size and is scrolled instead. */
export const MIN_FIT_ZOOM = 0.6;

/**
 * How to frame a chart, all sizes at its actual size (zoom 1): when it fits at 60% or more, fit it (never above 100%) and
 * let the canvas center it; otherwise keep the actual size, show the top and center the roots (the span from the left
 * edge of the first root's card to the right edge of the last, or the first root alone when that span is wider than the
 * viewport) as far as the chart allows.
 */
export function frameChart(chart: { width: number; height: number }, viewport: { width: number; height: number }, roots: { left: number; right: number; firstRight?: number }): ChartFrame {
  const fitted = fitZoom(chart, viewport);
  if (chart.width <= 0 || fitted >= MIN_FIT_ZOOM) return { zoom: fitted, scrollLeft: 0, scrollTop: 0 };
  // Roots spread wider than the viewport: centering the group would show the gap between them, so the first is centered.
  const spread = roots.right - roots.left > viewport.width && roots.firstRight !== undefined;
  const center = spread ? (roots.left + (roots.firstRight as number)) / 2 : (roots.left + roots.right) / 2;
  const scrollLeft = Math.round(Math.max(0, Math.min(chart.width - viewport.width, center - viewport.width / 2)));
  return { zoom: 1, scrollLeft, scrollTop: 0 };
}

/**
 * The scroll that keeps a card where it stood on screen after its team opened or closed, given where it was and where it
 * is now (both relative to the viewport), from the current scroll.
 */
export function anchoredScroll(scroll: { left: number; top: number }, before: { x: number; y: number }, after: { x: number; y: number }): { left: number; top: number } {
  return { left: scroll.left + (after.x - before.x), top: scroll.top + (after.y - before.y) };
}
