import type { InsightTable, InsightUnit, InsightValue } from 'armada-ai-client/types/models';
import { ATTENTION_KIND_TEXT, PART_ORDER } from './insights';
import { formatTokens } from './tokenUsage';

/** The geometry of the Insights charts: series, scales and ticks. No React and no DOM. */

export const SERIES_COUNT = 7;
export const OTHER_PART = '__other';

/** The kinds of attention with a color of their own. The rest are drawn together, and named in the tooltip and the table. */
const ATTENTION_PARTS = ['Proposal', 'CliPermission', 'MissionReview', 'Deployment', 'ReleaseApproval', 'Escalation', 'Mission'];

export interface StackPoint { bucket: string; unavailable: string | null; parts: Map<string, InsightValue> }
export interface StackData {
  points: StackPoint[];
  /** The series in the order they are stacked from the bottom, with the color each keeps. */
  series: { key: string; color: number; parts: string[] }[];
  highest: number;
}

/** A table with a row for each point of time and part, as stacked columns. */
export function stackOf(table: InsightTable, measure: string): StackData {
  const points: StackPoint[] = [];
  const byBucket = new Map<string, StackPoint>();
  const parts: string[] = [];
  for (const row of table.rows) {
    const bucket = row.bucket ?? row.key;
    let point = byBucket.get(bucket);
    if (!point) { point = { bucket, unavailable: null, parts: new Map() }; byBucket.set(bucket, point); points.push(point); }
    const value = row.values[measure];
    const part = row.group ?? row.key;
    if (!parts.includes(part)) parts.push(part);
    if (!value || value.unavailable) point.unavailable = value?.unavailableReason ?? '';
    else point.parts.set(part, value);
  }
  const series = seriesOf(measure, parts);
  const highest = Math.max(0, ...points.map((point) => [...point.parts.values()].reduce((sum, value) => sum + (value.value ?? 0), 0)));
  return { points, series, highest };
}

/** A part keeps its color whatever else is shown: by its fixed place, or by its id when the parts are not known ahead. */
export function seriesOf(measure: string, parts: readonly string[]): StackData['series'] {
  const fixed = measure === 'attentionActs' ? ATTENTION_PARTS : PART_ORDER[measure];
  const own = fixed ? fixed.slice(0, SERIES_COUNT) : [...parts].slice(0, SERIES_COUNT).sort();
  const series = own.map((key, index) => ({ key, color: index + 1, parts: [key] })).filter((item) => parts.includes(item.key));
  const rest = parts.filter((part) => !own.includes(part));
  const known = Object.keys(ATTENTION_KIND_TEXT);
  rest.sort((a, b) => known.indexOf(a) - known.indexOf(b));
  return rest.length === 0 ? series : [...series, { key: OTHER_PART, color: 0, parts: rest }];
}

/** Round ticks from zero, at most five, whole numbers for a count. Times step by what a clock shows. */
export function axisTicks(highest: number, unit: InsightUnit): number[] {
  if (unit === 'Rate') return [0, 0.5, 1];
  if (!(highest > 0)) return [0, 1];
  const steps = unit === 'Milliseconds'
    ? [1000, 5000, 15000, 30000, 60000, 300000, 900000, 1800000, 3600000, 7200000, 14400000, 21600000, 43200000, 86400000, 172800000, 604800000, 1209600000, 2592000000, 7776000000]
    : Array.from({ length: 16 }, (_, power) => [1, 2, 5].map((digit) => digit * 10 ** (power - 3))).flat().filter((step) => unit === 'Ratio' || unit === 'Usd' || step >= 1);
  const step = steps.find((item) => highest / item <= 4) ?? highest / 4;
  const ticks = [0];
  while (ticks[ticks.length - 1] < highest) ticks.push(Number((ticks[ticks.length - 1] + step).toPrecision(12)));
  return ticks;
}

/** The label of a tick. A value beside a mark uses the API's own text and not this. */
export function axisLabel(value: number, unit: InsightUnit, locale?: string): string {
  if (unit === 'Rate') return `${Math.round(value * 100)}%`;
  if (unit === 'Tokens') return formatTokens(value);
  if (unit === 'Usd') return `$${formatTokens(value)}`;
  if (unit === 'Milliseconds') {
    for (const [size, name] of [[86400000, 'd'], [3600000, 'h'], [60000, 'min'], [1000, 's']] as const) if (value >= size) return `${Number((value / size).toFixed(1)).toLocaleString(locale)} ${name}`;
    return value === 0 ? '0' : `${value} ms`;
  }
  return value.toLocaleString(locale);
}

/** Which of `count` labels fit in `width`, always with the first one. */
export function labelEvery(count: number, width: number, labelWidth: number): number {
  return Math.max(1, Math.ceil((count * labelWidth) / Math.max(width, 1)));
}

/** Five steps of one hue, from 1 for the least to 5 for the most. Null is nothing to shade. */
export function shade(part: number | null | undefined): 1 | 2 | 3 | 4 | 5 | null {
  if (part == null || !Number.isFinite(part)) return null;
  return Math.min(5, Math.max(1, Math.ceil(part * 5))) as 1 | 2 | 3 | 4 | 5;
}

/** A row of the tree of employees: below its manager, as deep as it stands. A manager that the table does not hold makes a root. */
export function treeOrder<T extends { key: string; group: string | null }>(rows: readonly T[]): { row: T; depth: number }[] {
  const keys = new Set(rows.map((row) => row.key));
  const placed = new Set<string>();
  const result: { row: T; depth: number }[] = [];
  const place = (row: T, depth: number) => {
    if (placed.has(row.key)) return;
    placed.add(row.key);
    result.push({ row, depth });
    for (const child of rows) if (child.group === row.key) place(child, depth + 1);
  };
  for (const row of rows) if (!row.group || !keys.has(row.group)) place(row, 0);
  for (const row of rows) place(row, 0);
  return result;
}
