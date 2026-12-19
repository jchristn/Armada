import type { InsightComparison, InsightRow, InsightsReport, InsightTable, InsightUnit, InsightValue, InsightView } from 'armada-ai-client/types/models';

/** Values and reports as the Insights API writes them, for tests. */

export function rateValue(part: number, whole: number, lower: number, upper: number, definitionId = 'firstPassRate'): InsightValue {
  const withheld = whole < 5;
  const percent = Math.round((part / whole) * 100);
  return {
    definitionId, value: withheld ? null : part / whole, numerator: part, denominator: whole, lower: withheld ? null : lower, upper: withheld ? null : upper, p90: null, unit: 'Rate', withheld, estimated: false, unavailable: false, unavailableReason: null,
    text: withheld ? `${part} of ${whole} (too few for a rate)` : `${part} of ${whole} (${percent}%, ${Math.round(lower * 100)} to ${Math.round(upper * 100)})`,
  };
}

export function countValue(count: number, definitionId = 'missionsFinished', unit: InsightUnit = 'Count', text = count.toLocaleString('en-US')): InsightValue {
  return { definitionId, value: count, numerator: count, denominator: null, lower: null, upper: null, p90: null, unit, withheld: false, estimated: false, unavailable: false, unavailableReason: null, text };
}

export function ratioValue(part: number, whole: number, lower: number, upper: number, definitionId = 'attentionPerChange'): InsightValue {
  return { ...countValue(part / whole, definitionId, 'Ratio'), numerator: part, denominator: whole, lower, upper, text: `${part} for ${whole} (${(part / whole).toFixed(2)}, ${lower.toFixed(2)} to ${upper.toFixed(2)})` };
}

/** The API leaves the numbers out of the JSON, so they are missing and not null. */
export function unavailableValue(reason = 'No day of this range was rolled up.', definitionId = 'wakes'): InsightValue {
  return { definitionId, unit: 'Count', withheld: false, estimated: false, unavailable: true, unavailableReason: reason, text: `Unavailable: ${reason}` } as unknown as InsightValue;
}

export function insightRow(key: string, values: Record<string, InsightValue>, more: Partial<InsightRow> = {}): InsightRow {
  return { key, name: null, group: null, bucket: null, values, ...more };
}

export function insightTableOf(id: string, columns: string[], rows: InsightRow[], more: Partial<InsightTable> = {}): InsightTable {
  return { id, title: id, columns, rows, totalRows: rows.length, dropped: 0, note: null, ...more };
}

export function comparison(id: string, before: InsightValue, after: InsightValue, verdict: InsightComparison['verdict']): InsightComparison {
  return { key: id, definitionId: id, before, after, verdict, text: '' };
}

export function insightsReport(view: InsightView, values: Record<string, InsightValue>, tables: InsightTable[] = [], comparisons: InsightComparison[] = [], notes: string[] = []): InsightsReport {
  const period = { from: '2026-12-11', to: '2026-12-17', fromUtc: '2026-12-11T00:00:00Z', toUtc: '2026-12-18T00:00:00Z' };
  return {
    view, period, previous: { from: '2026-12-04', to: '2026-12-10', fromUtc: '2026-12-04T00:00:00Z', toUtc: '2026-12-11T00:00:00Z' }, bucket: 'Day', timeZone: 'UTC', scope: { kind: 'Tenant', employeeIds: [], includesDirect: true },
    generatedUtc: '2026-12-18T09:00:00Z', rolledUtc: '2026-12-18T08:55:00Z', firstRolledDay: '2026-11-01', values, comparisons, tables, notes,
  };
}
