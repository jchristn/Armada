import { act, fireEvent, render, screen } from '@testing-library/react';
import { readFileSync } from 'node:fs';
import type { ReactElement } from 'react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { InsightTable, InsightValue, RequestHistorySummaryResult, UsageSeries } from 'armada-ai-client/types/models';
import { formatChartTime } from '../../lib/chartTime';
import { atMost, fixed } from '../../lib/numbers';
import { formatTooltipTime } from '../../lib/missionHistory';
import RequestHistoryChart from '../activity/RequestHistoryChart';
import HarborBucketChart from '../harbors/HarborBucketChart';
import AttentionHeatmap from '../insights/AttentionHeatmap';
import StackedColumns from '../insights/StackedColumns';
import TrendPanels from '../insights/TrendPanels';
import LineageTimelineChart from '../lineages/LineageTimelineChart';
import MissionHistoryChart from '../MissionHistoryChart';
import UsageOverTimeChart from '../usage/UsageOverTimeChart';

/** Every dashboard chart that moved to the shared tooltip, and the edge paths of the tooltip itself. */

const api = vi.hoisted(() => ({ getMissionHistory: vi.fn(), enumerateLineageTimeline: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
const locale = vi.hoisted(() => ({ value: {} as Record<string, unknown> }));
vi.mock('../../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../../i18n/runtime');
  locale.value = {
    locale: 'en',
    t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
    formatDateTime: (utc: string | null | undefined) => utc ?? '',
  };
  return { useLocale: () => locale.value };
});

const t = (text: string, params?: Record<string, string | number | null | undefined>) => (locale.value.t as (a: string, b?: typeof params) => string)(text, params);
const START = '2026-10-01T09:00:00.000Z';
const END = '2026-10-01T10:00:00.000Z';

/** What the one open tooltip says, by its parts. */
function shown() {
  const tooltip = screen.getByRole('tooltip');
  expect(tooltip).toHaveClass('chart-tooltip');
  expect(tooltip.parentElement).toBe(document.body);
  const rows = (group: string) => Array.from(tooltip.querySelectorAll(`${group} .chart-tooltip-row`)).map((row) => [
    row.querySelector('.chart-tooltip-label')?.textContent, row.querySelector('.chart-tooltip-value')?.textContent,
  ]);
  return {
    title: tooltip.querySelector('.chart-tooltip-title')?.textContent,
    rows: rows('.chart-tooltip-rows'),
    details: rows('.chart-tooltip-details'),
    note: tooltip.querySelector('.chart-tooltip-note')?.textContent,
    colors: Array.from(tooltip.querySelectorAll<HTMLElement>('.chart-tooltip-swatch')).map((swatch) => swatch.style.background),
  };
}

const none = () => expect(screen.queryByRole('tooltip')).not.toBeInTheDocument();
const value = (definitionId: string, amount: number | null, extra: Partial<InsightValue> = {}): InsightValue => ({
  definitionId, value: amount, numerator: null, denominator: null, lower: null, upper: null, p90: null, unit: 'Count', withheld: false,
  estimated: false, unavailable: false, unavailableReason: null, text: String(amount), ...extra,
});
const table = (rows: InsightTable['rows']): InsightTable => ({ id: 'x', title: 'x', columns: [], rows, totalRows: rows.length, dropped: 0, note: null });

describe('charts that use the shared tooltip', () => {
  beforeEach(() => { api.getMissionHistory.mockReset(); api.enumerateLineageTimeline.mockReset(); });

  it('API requests: the bucket, its counts and the average, and no rows of an earlier bucket', () => {
    const bucketStartUtc = new Date(Math.floor(Date.now() / 3600000) * 3600000).toISOString();
    const summary = {
      totalCount: 12345, successCount: 12340, failureCount: 5, successRate: 1, averageDurationMs: 3, fromUtc: null, toUtc: null, bucketMinutes: 60,
      buckets: [{ bucketStartUtc, bucketEndUtc: bucketStartUtc, totalCount: 12345, successCount: 12340, failureCount: 5, averageDurationMs: 7.5 }],
    } as RequestHistorySummaryResult;
    const { container } = render(<RequestHistoryChart summary={summary} rangeId="lastDay" t={t} />);
    const columns = Array.from(container.querySelectorAll('.request-chart-column'));
    const column = columns.find((item) => {
      fireEvent.mouseMove(item, { clientX: 20, clientY: 20 });
      return shown().rows[0][1] === atMost(12345, 0);
    })!;
    expect(column).toBeDefined();
    expect(column).toHaveClass('is-hovered');
    expect(shown().rows).toEqual([['Total', atMost(12345, 0)], ['Success', atMost(12340, 0)], ['Failed', '5']]);
    expect(shown().note).toBe(`${fixed(7.5, 2)} ms avg`);
    // An empty bucket says zero, and does not keep the numbers of its neighbor.
    fireEvent.mouseMove(columns.find((item) => item !== column)!, { clientX: 20, clientY: 20 });
    expect(shown().rows).toEqual([['Total', '0'], ['Success', '0'], ['Failed', '0']]);
    expect(column).not.toHaveClass('is-hovered');
    fireEvent.mouseLeave(columns.find((item) => item !== column)!);
    none();
  });

  it('missions: complete, failed, other only when there is any, and the total', async () => {
    api.getMissionHistory.mockResolvedValue({
      totalCount: 9, completeCount: 5, failedCount: 3, otherCount: 1, fromUtc: START, toUtc: END, bucketMinutes: 15,
      buckets: [
        { startUtc: START, endUtc: END, completeCount: 4, failedCount: 1, otherCount: 1 },
        { startUtc: END, endUtc: END, completeCount: 1, failedCount: 2, otherCount: 0 },
      ],
    });
    const { container } = render(<MissionHistoryChart vessels={[]} fleets={[]} />);
    await vi.waitFor(() => expect(container.querySelectorAll('svg g rect[fill="transparent"]')).toHaveLength(2));
    const [first, second] = Array.from(container.querySelectorAll('svg g rect[fill="transparent"]')).map((rect) => rect.parentElement!);
    fireEvent.mouseMove(first, { clientX: 20, clientY: 20 });
    expect(shown()).toMatchObject({
      title: formatTooltipTime(Date.parse(START)), rows: [['Complete', '4'], ['Failed', '1'], ['Other', '1']], details: [['Total', '6']],
      colors: ['var(--green)', 'var(--red)', 'var(--text-dim)'],
    });
    fireEvent.mouseMove(second, { clientX: 20, clientY: 20 });
    expect(shown()).toMatchObject({ rows: [['Complete', '1'], ['Failed', '2']], details: [['Total', '3']] });
    fireEvent.mouseLeave(second);
    none();
  });

  it('Harbor metrics: a row for each series in its color, and a dash where there is no sample', () => {
    const times = [Date.parse(START), Date.parse(END)];
    const { container } = render(
      <HarborBucketChart
        title="CPU" ariaLabel="CPU" mode="line" stepMinutes={60} hours={24} times={times} rows={[[12, null], [0, 3]]} formatValue={(amount) => `${amount}%`}
        series={[{ key: 'a', label: 'Same name', color: 'var(--accent)' }, { key: 'b', label: 'Same name', color: 'var(--green)' }]}
      />,
    );
    const hits = Array.from(container.querySelectorAll('svg g > rect[fill="transparent"]')).map((rect) => rect.parentElement!);
    expect(hits).toHaveLength(2);
    fireEvent.mouseMove(hits[0], { clientX: 20, clientY: 20 });
    expect(shown()).toMatchObject({ title: formatTooltipTime(times[0]), rows: [['Same name', '12%'], ['Same name', '-']], colors: ['var(--accent)', 'var(--green)'] });
    // Zero is a sample.
    fireEvent.mouseMove(hits[1], { clientX: 20, clientY: 20 });
    expect(shown().rows).toEqual([['Same name', '0%'], ['Same name', '3%']]);
    fireEvent.mouseLeave(hits[1]);
    none();
  });

  it('Insights columns: the parts of a day, and a sentence for a day with nothing or not counted', () => {
    const row = (bucket: string, group: string, amount: InsightValue) => ({ key: `${bucket}-${group}`, name: null, group, bucket, values: { m: amount } });
    const { container } = render(
      <StackedColumns
        label="Work" measure="m"
        table={table([
          row('2026-10-01', 'alpha', value('m', 4)), row('2026-10-01', 'beta', value('m', 2)),
          row('2026-10-02', 'alpha', value('m', 0)),
          row('2026-10-03', 'alpha', value('m', null, { unavailable: true, unavailableReason: 'No records' })),
        ])}
      />,
    );
    const hits = Array.from(container.querySelectorAll('svg[aria-label="Work"] rect[fill="transparent"]'));
    expect(hits).toHaveLength(3);
    fireEvent.pointerMove(hits[0], { clientX: 20, clientY: 20 });
    expect(shown().rows.map((item) => item[1]).sort()).toEqual(['2', '4']);
    expect(shown().note).toBeUndefined();
    expect(screen.getByRole('tooltip').querySelectorAll('.chart-tooltip-mark svg rect')).toHaveLength(2);
    fireEvent.pointerMove(hits[1], { clientX: 20, clientY: 20 });
    expect(shown()).toMatchObject({ rows: [], note: 'Nothing' });
    fireEvent.pointerMove(hits[2], { clientX: 20, clientY: 20 });
    expect(shown().rows).toEqual([]);
    expect(shown().note).toMatch(/^Not counted: /);
    fireEvent.pointerLeave(hits[2]);
    none();
  });

  it('Insights trends: one row for each panel', () => {
    const { container } = render(
      <TrendPanels
        label="Trend" panels={[{ measure: 'a', label: 'Landed', form: 'columns' }, { measure: 'b', label: 'Returned', form: 'line' }]}
        table={table([{ key: '2026-10-01', name: null, group: null, bucket: '2026-10-01', values: { a: value('a', 8), b: value('b', 3) } }])}
      />,
    );
    const hit = container.querySelector('.insight-hit')!;
    fireEvent.pointerMove(hit, { clientX: 20, clientY: 20 });
    expect(shown().rows).toEqual([['Landed', '8'], ['Returned', '3']]);
    fireEvent.pointerLeave(hit);
    none();
  });

  it('Insights attention: the day, the hour and the acts', () => {
    const { container } = render(<AttentionHeatmap label="Acts" table={table([{ key: '9', name: null, group: 'Tuesday', bucket: null, values: { attentionActs: value('attentionActs', 6) } }])} />);
    const cell = container.querySelector('svg[aria-label="Acts"] rect')!;
    fireEvent.pointerMove(cell, { clientX: 20, clientY: 20 });
    expect(shown().title).toMatch(/^Tuesday, 9\sAM$/);
    expect(shown().rows).toEqual([['Acts', '6']]);
    fireEvent.pointerLeave(cell);
    none();
  });

  it('request timeline: the facts of a mission, and only those that a mark has', async () => {
    const base = { lineageId: 'lin_1', state: 'Complete', hop: null, depth: null, employeeId: 'emp_1', employeeName: 'Scout' };
    api.enumerateLineageTimeline.mockResolvedValue({
      objects: [
        { ...base, kind: 'Mission', id: 'msn_1', label: 'Fix the build', hop: 2, startUtc: '2026-12-18T09:00:00Z', endUtc: '2026-12-18T09:30:00Z' },
        { ...base, kind: 'Guard', id: 'grd_1', label: 'ReviewRounds', startUtc: '2026-12-18T09:40:00Z', endUtc: '2026-12-18T09:40:00Z' },
      ],
      totalRecords: 2, totalPages: 1,
    });
    render(<MemoryRouter><LineageTimelineChart lineageId="lin_1" /></MemoryRouter>);
    const picture = await screen.findByRole('img', { name: 'Who worked when' });
    const bar = picture.querySelector('g > g > rect')!.parentElement!;
    fireEvent.pointerMove(bar, { clientX: 20, clientY: 20 });
    expect(shown()).toMatchObject({
      title: 'Mission: Fix the build',
      rows: [['Employee', 'Scout'], ['Started', '2026-12-18T09:00:00Z'], ['Time taken', '30 min 0 s'], ['Hands it passed through', '2']],
    });
    const mark = picture.querySelector('path[transform]')!;
    fireEvent.pointerMove(mark, { clientX: 20, clientY: 20 });
    expect(shown().rows).toEqual([['Employee', 'Scout'], ['Started', '2026-12-18T09:40:00Z']]);
    fireEvent.pointerLeave(mark);
    none();
  });

  it('leaves no style of the tooltips it replaced', () => {
    const css = readFileSync('./src/App.css', 'utf8');
    for (const name of ['usage-chart-tooltip', 'request-chart-tooltip', 'mission-history-tooltip', 'insight-tip']) expect(css).not.toContain(`.${name}`);
  });
});

describe('the tooltip of the token chart, at its edges', () => {
  const series = (totals: number[], provider: string | null = 'openai'): UsageSeries => ({
    provider, accountKey: null, hostId: null, runtime: null, window: null, model: null, costCurrency: null,
    points: totals.map((totalTokens, hour) => ({
      bucketStartUtc: new Date(Date.parse(START) + hour * 3600000).toISOString(), bucketEndUtc: new Date(Date.parse(START) + (hour + 1) * 3600000).toISOString(),
      lastPercent: null, minPercent: null, maxPercent: null, meanPercent: null, lastResetUtc: null, observedUtc: null, observationAgeSeconds: null,
      observationCount: 0, status: null, inputTokens: totalTokens, outputTokens: 0, cachedTokens: 0, totalTokens, reportedCost: null, costCurrency: null, estimated: false,
    })),
  } as unknown as UsageSeries);
  const chart = (tokens: UsageSeries[], onSelectBucket = vi.fn()): ReactElement => (
    <UsageOverTimeChart limits={[]} tokens={tokens} fromUtc={START} toUtc={new Date(Date.parse(START) + 7200000).toISOString()} onSelectBucket={onSelectBucket} />
  );
  const bar = (container: HTMLElement, index = 0) => container.querySelector<SVGElement>(`[data-mark="tokens-0-${index}"]`)!;
  const box = (left: number, top: number, width: number, height: number) => (
    { left, top, width, height, right: left + width, bottom: top + height, x: left, y: top, toJSON: () => ({}) } as DOMRect
  );
  afterEach(() => { vi.restoreAllMocks(); });

  it('stays at the pointer when a click also focuses the bar, and the click still selects', () => {
    const onSelect = vi.fn();
    const { container } = render(chart([series([10, 20])], onSelect));
    fireEvent.mouseMove(bar(container), { clientX: 300, clientY: 200 });
    const before = screen.getByRole('tooltip').getAttribute('style');
    expect(before).toContain('left: 314px');
    act(() => bar(container).focus());
    expect(screen.getAllByRole('tooltip')).toHaveLength(1);
    expect(screen.getByRole('tooltip').getAttribute('style')).toBe(before);
    fireEvent.click(bar(container));
    expect(onSelect).toHaveBeenCalledTimes(1);
    expect(onSelect).toHaveBeenCalledWith(expect.objectContaining({ bucketStartUtc: START, provider: 'openai' }));
  });

  it('selects the focused bar with Enter while its tooltip is open, and after Escape closed it', () => {
    const onSelect = vi.fn();
    const { container } = render(chart([series([10, 20])], onSelect));
    act(() => bar(container).focus());
    fireEvent.keyDown(bar(container), { key: 'Enter' });
    expect(onSelect).toHaveBeenCalledTimes(1);
    fireEvent.keyDown(bar(container), { key: 'Escape' });
    none();
    expect(document.activeElement).toBe(bar(container));
    fireEvent.keyDown(bar(container), { key: ' ' });
    expect(onSelect).toHaveBeenCalledTimes(2);
  });

  it('closes when new token data arrives, so that it never shows a value that is gone', () => {
    const { container, rerender } = render(chart([series([10, 20])]));
    fireEvent.mouseMove(bar(container), { clientX: 20, clientY: 20 });
    expect(screen.getByRole('tooltip')).toHaveTextContent('10 tokens');
    rerender(chart([series([99, 20])]));
    none();
    fireEvent.mouseMove(bar(container), { clientX: 20, clientY: 20 });
    expect(screen.getByRole('tooltip')).toHaveTextContent('99 tokens');
  });

  it('is gone, with its window listeners, when the chart is', () => {
    const { container, unmount } = render(chart([series([10])]));
    fireEvent.mouseMove(bar(container), { clientX: 20, clientY: 20 });
    const removed = vi.spyOn(window, 'removeEventListener');
    unmount();
    none();
    expect(removed.mock.calls.map((call) => call[0])).toEqual(expect.arrayContaining(['scroll', 'resize', 'keydown']));
  });

  it('closes at the pointer when the window changes size, and moves with a focused bar', () => {
    const { container } = render(chart([series([10])]));
    fireEvent.mouseMove(bar(container), { clientX: 20, clientY: 20 });
    fireEvent(window, new Event('resize'));
    none();
    const bounds = vi.spyOn(bar(container), 'getBoundingClientRect').mockReturnValue(box(100, 100, 20, 50));
    act(() => bar(container).focus());
    expect(screen.getByRole('tooltip')).toHaveStyle({ left: '124px', top: '164px' });
    bounds.mockReturnValue(box(200, 60, 20, 50));
    fireEvent(window, new Event('resize'));
    expect(screen.getByRole('tooltip')).toHaveStyle({ left: '224px', top: '124px' });
    // Scrolled out of view it is not left floating at the edge; it returns with the bar.
    bounds.mockReturnValue(box(200, -90, 20, 50));
    fireEvent.scroll(window);
    expect(document.querySelector('.chart-tooltip')).toHaveStyle({ visibility: 'hidden' });
    bounds.mockReturnValue(box(200, 60, 20, 50));
    fireEvent.scroll(window);
    expect(screen.getByRole('tooltip')).toBeVisible();
  });

  it('says zero for an empty bar, names an unknown provider, and shows no empty sections', () => {
    const onSelect = vi.fn();
    const { container } = render(chart([series([0], null)], onSelect));
    fireEvent.mouseMove(bar(container), { clientX: 20, clientY: 20 });
    const tooltip = screen.getByRole('tooltip');
    expect(Array.from(tooltip.children).map((part) => [part.className, part.textContent])).toEqual([
      ['chart-tooltip-title', formatChartTime('en', START, END)],
      ['chart-tooltip-headline', '0 tokens'],
      ['chart-tooltip-series', 'Unknown provider'],
    ]);
    fireEvent.click(bar(container));
    expect(onSelect).not.toHaveBeenCalled();
  });

  it('ignores keys other than Escape', () => {
    const { container } = render(chart([series([10])]));
    fireEvent.mouseMove(bar(container), { clientX: 20, clientY: 20 });
    fireEvent.keyDown(document.body, { key: 'a' });
    expect(screen.getByRole('tooltip')).toBeInTheDocument();
  });
});

describe('formatChartTime, at its edges', () => {
  it('reads the seven fractional digits of the server, treats an equal end as one time, and keeps both ends of a reversed range', () => {
    expect(formatChartTime('en', '2026-10-01T09:00:00.0000000Z', '2026-10-01T10:00:00.0000000Z')).toBe(formatChartTime('en', START, END));
    expect(formatChartTime('en', START, START)).toBe(formatChartTime('en', START));
    expect(formatChartTime('en', START, null)).toBe(formatChartTime('en', START));
    expect(formatChartTime('en', END, START)).toBe(`${formatChartTime('en', END)} - ${formatChartTime('en', START)}`);
    expect(formatChartTime('en', '')).toBe('');
  });

  it('writes the digits 0 to 9 in Arabic', () => {
    expect(formatChartTime('ar', START, END)).toMatch(/2026/);
  });
});
