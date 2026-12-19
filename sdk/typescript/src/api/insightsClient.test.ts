import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { configureClient, enumerateLineageTimeline, exportInsights, exportInsightsJson, getEmployeeRevisionEffect, getInsights, getInsightsDefinitions, getInsightsStatus, getLineageSummary, rollUpInsights, setAuthToken, setInsightsTimeZone } from './client.ts';
import type { InsightView } from '../types/models.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(typeof body === 'string' ? body : JSON.stringify(body), { status, headers: { 'Content-Type': typeof body === 'string' ? 'text/csv' : 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('insights', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  it.each(['Attention', 'Organization', 'People', 'Feedback', 'Escalations', 'Guards', 'Wakes', 'A2a', 'Publishing', 'Capacity', 'Cost'] as InsightView[])('reads the view %s', async (view) => {
    const fetchMock = stub(200, {});
    await getInsights(view, { range: '30d', employeeId: 'emp_1', bucket: 'Week' });
    const url = new URL(onlyCallArgs(fetchMock)[0], 'http://localhost');
    expect(url.pathname).toBe(`/api/v1/insights/${view.toLowerCase()}`);
    expect(url.search).toBe('?range=30d&employeeId=emp_1&bucket=Week');
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['reads the definitions', () => getInsightsDefinitions(), 'GET', '/api/v1/insights/definitions'],
    ['reads the state', () => getInsightsStatus(), 'GET', '/api/v1/insights/status'],
    ['rolls up', () => rollUpInsights('2026-01-01', '2026-01-02'), 'POST', '/api/v1/insights/rollup'],
    ['sets the time zone', () => setInsightsTimeZone('UTC'), 'PUT', '/api/v1/insights/time-zone'],
    ['exports JSON', () => exportInsightsJson('Cost'), 'GET', '/api/v1/insights/cost/export?format=json'],
    ['compares a revision', () => getEmployeeRevisionEffect('emp_1', 3, 1), 'GET', '/api/v1/employees/emp_1/revisions/3/effect?against=1'],
    ['summarizes a lineage', () => getLineageSummary('lin_1'), 'GET', '/api/v1/lineages/lin_1/summary'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const read = new URL(url, 'http://localhost');
    expect(read.pathname + read.search).toBe(path);
    expect(init.method ?? 'GET').toBe(method);
  });

  it('keeps the interval, the withheld flag and the reason', async () => {
    const value = { DefinitionId: 'firstPassRate', Value: null, Numerator: 2, Denominator: 3, Lower: null, Upper: null, Unit: 'Rate', Withheld: true, Estimated: false, Unavailable: false, UnavailableReason: null, Text: '2 of 3 (too few for a rate)' };
    const lost = { ...value, Withheld: false, Unavailable: true, Numerator: null, Denominator: null, UnavailableReason: 'Not rolled up.' };
    stub(200, { View: 'People', Values: { firstPassRate: value, failureRate: lost }, Tables: [{ Id: 'by_employee', Columns: ['firstPassRate'], Rows: [{ Key: 'emp_1', Values: { firstPassRate: value } }] }] });
    const report = await getInsights('People');
    expect(report.values.firstPassRate).toMatchObject({ value: null, numerator: 2, denominator: 3, withheld: true });
    expect(report.values.failureRate).toMatchObject({ value: null, unavailable: true, unavailableReason: 'Not rolled up.' });
    expect(report.tables[0].rows[0].values.firstPassRate.text).toContain('too few');
  });

  it('exports CSV as text and pages a timeline', async () => {
    stub(200, 'View,Table\r\n');
    expect(await exportInsights('Attention')).toBe('View,Table\r\n');
    const fetchMock = stub(200, { Objects: [], TotalRecords: 0 });
    await enumerateLineageTimeline('lin_1', { maxResults: 5 });
    expect(onlyCallArgs(fetchMock)[0]).toContain('/api/v1/lineages/lin_1/timeline?');
  });
});
