import { act, fireEvent, render, screen, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import UsageOverTimeChart, { limitSegments } from './UsageOverTimeChart';
import { formatChartTime } from '../../lib/chartTime';
import type { UsageSeries, UsageSeriesPoint } from 'armada-ai-client/types/models';

vi.mock('../../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../../i18n/runtime');
  const value = {
    locale: 'en',
    t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
    formatDateTime: (v: string | null | undefined) => v ?? '',
    formatRelativeTime: (v: string | null | undefined) => (v ? 'recently' : ''),
  };
  return { useLocale: () => value };
});

const FROM = '2026-10-01T00:00:00.000Z';
const TO = '2026-10-01T06:00:00.000Z';

function hour(h: number): string {
  return new Date(Date.parse(FROM) + h * 3600000).toISOString();
}

function point(h: number, percent: number | null, extra: Partial<UsageSeriesPoint> = {}): UsageSeriesPoint {
  return {
    bucketStartUtc: hour(h), bucketEndUtc: hour(h + 1), lastPercent: percent, minPercent: percent, maxPercent: percent, meanPercent: percent,
    lastResetUtc: null, observedUtc: hour(h), observationAgeSeconds: 0, observationCount: percent === null ? 0 : 1, status: 'Ok',
    inputTokens: 0, outputTokens: 0, cachedTokens: 0, totalTokens: 0, reportedCost: null, costCurrency: null, estimated: false, ...extra,
  };
}

function limitSeries(accountKey: string, hostId: string, points: UsageSeriesPoint[], window = '5h'): UsageSeries {
  return { provider: 'anthropic', accountKey, hostId, runtime: 'ClaudeCode', window, model: null, costCurrency: null, points };
}

function tokenSeries(provider: string, totals: number[]): UsageSeries {
  return {
    provider, accountKey: null, hostId: null, runtime: null, window: null, model: null, costCurrency: null,
    points: totals.map((total, h) => point(h, null, { totalTokens: total, inputTokens: total })),
  };
}

describe('UsageOverTimeChart', () => {
  it('draws one independent line per account and never an averaged percentage', () => {
    const limits = [
      limitSeries('acct_aaaa', 'host_a', [point(0, 40), point(1, 40)]),
      limitSeries('acct_bbbb', 'host_b', [point(0, 80), point(1, 80)]),
    ];
    const { container } = render(<UsageOverTimeChart limits={limits} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    expect(container.querySelectorAll('polyline[data-series="0"]')).toHaveLength(1);
    expect(container.querySelectorAll('polyline[data-series="1"]')).toHaveLength(1);
    const labels = Array.from(container.querySelectorAll('[data-mark^="limits-"]')).map((el) => el.getAttribute('aria-label') ?? '');
    expect(labels.filter((l) => l.includes('acct_aaaa') && l.includes('40%'))).toHaveLength(2);
    expect(labels.filter((l) => l.includes('acct_bbbb') && l.includes('80%'))).toHaveLength(2);
    expect(labels.some((l) => l.includes('60%'))).toBe(false);
    const legend = container.querySelector('.usage-chart-legend') as HTMLElement;
    expect(within(legend).getByText('anthropic #1 · 5-hour limit')).toBeInTheDocument();
    expect(within(legend).getByText('anthropic #2 · 5-hour limit')).toBeInTheDocument();
    expect(within(legend).getByTitle(/acct_aaaa on host_a/)).toHaveTextContent('anthropic #1');
    expect(within(legend).getByTitle(/acct_bbbb on host_b/)).toHaveTextContent('anthropic #2');
    expect(legend.textContent).not.toContain('acct_');
    expect(legend.textContent).not.toContain('host_');
    expect(container.querySelectorAll('.usage-chart-threshold')).toHaveLength(0);
    expect(container.querySelectorAll('.usage-chart-limits .usage-chart-grid line')).toHaveLength(5);
  });

  it('uses provider and window without numbers for a single account/host across multiple windows', () => {
    const { container } = render(<UsageOverTimeChart limits={[
      limitSeries('acct_a', 'host_a', [point(0, 40)], '5h'),
      limitSeries('acct_a', 'host_a', [point(0, 20)], 'seven_day'),
    ]} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    const legend = container.querySelector('.usage-chart-legend') as HTMLElement;
    expect(within(legend).getByText('anthropic · 5-hour limit')).toBeInTheDocument();
    expect(within(legend).getByText('anthropic · Weekly')).toBeInTheDocument();
    expect(legend.textContent).not.toContain('#');
  });

  it('names the model group of each Antigravity line, so two weekly lines are told apart', () => {
    const { container } = render(<UsageOverTimeChart limits={[
      limitSeries('acct_a', 'host_a', [point(0, 30)], 'gemini-weekly'),
      limitSeries('acct_a', 'host_a', [point(0, 90)], '3p-weekly'),
    ]} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    const legend = container.querySelector('.usage-chart-legend') as HTMLElement;
    expect(within(legend).getByText('anthropic · Weekly (Gemini Models)')).toBeInTheDocument();
    expect(within(legend).getByText('anthropic · Weekly (Claude and GPT models)')).toBeInTheDocument();
  });

  it('distinguishes the same account on different hosts and keeps source numbers stable when reordered', () => {
    const sources = [limitSeries('acct_a', 'harbor_z', [point(0, 40)]), limitSeries('acct_a', 'harbor_a', [point(0, 20)])];
    const { container, rerender } = render(<UsageOverTimeChart limits={sources} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    expect(within(container.querySelector('.usage-chart-legend') as HTMLElement).getByTitle(/on harbor_z/)).toHaveTextContent('anthropic #2');
    rerender(<UsageOverTimeChart limits={[...sources].reverse()} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    expect(within(container.querySelector('.usage-chart-legend') as HTMLElement).getByTitle(/on harbor_z/)).toHaveTextContent('anthropic #2');
    expect(within(container.querySelector('.usage-chart-legend') as HTMLElement).getByTitle(/on harbor_a/)).toHaveTextContent('anthropic #1');
  });

  it('breaks the line at a missing sample and starts a new segment with a marker at a reset', () => {
    const points = [
      point(0, 10), point(1, 20), point(2, null), point(3, 30), point(4, 60),
      point(5, 5, { lastResetUtc: '2026-10-01T05:10:00.000Z' }),
    ];
    expect(limitSegments(points)).toEqual({ segments: [[0, 1], [3, 4], [5]], resets: [5] });
    // A drop after a changed reset time is a reset even when the reset fell between buckets.
    const between = [point(0, 70, { lastResetUtc: '2026-09-30T20:00:00.000Z' }), point(1, 3, { lastResetUtc: '2026-10-01T00:59:00.000Z' })];
    expect(limitSegments(between).resets).toEqual([1]);
    // A drop without a reset is not a reset.
    expect(limitSegments([point(0, 50), point(1, 30)]).segments).toEqual([[0, 1]]);

    const { container } = render(<UsageOverTimeChart limits={[limitSeries('acct_a', 'host_a', points)]} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    expect(container.querySelectorAll('polyline.usage-line-segment')).toHaveLength(3);
    expect(container.querySelectorAll('.usage-chart-reset')).toHaveLength(1);
    const gap = container.querySelector('[data-mark="limits-0-2"]') as Element;
    expect(gap.getAttribute('aria-label')).toContain('No sample');
    expect(container.querySelector('[data-mark="limits-0-5"]')?.getAttribute('aria-label')).toContain('Reset');
  });

  it('explains reset lines with one legend entry instead of labels in the plot', () => {
    const twoResets = [
      point(0, 60), point(1, 5, { lastResetUtc: '2026-10-01T01:10:00.000Z' }),
      point(2, 40, { lastResetUtc: '2026-10-01T01:10:00.000Z' }), point(3, 2, { lastResetUtc: '2026-10-01T03:05:00.000Z' }),
    ];
    const other = [point(0, 30), point(1, 4, { lastResetUtc: '2026-10-01T01:20:00.000Z' })];
    const { container } = render(<UsageOverTimeChart limits={[limitSeries('acct_a', 'host_a', twoResets), limitSeries('acct_b', 'host_a', other)]} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    expect(container.querySelectorAll('.usage-chart-reset')).toHaveLength(3);
    expect(container.querySelectorAll('.usage-chart-reset text')).toHaveLength(0);
    const legend = container.querySelector('.usage-chart-legend') as HTMLElement;
    expect(within(legend).getAllByText('Reset')).toHaveLength(1);
  });

  it('omits the reset legend entry when no window reset', () => {
    const { container } = render(<UsageOverTimeChart limits={[limitSeries('acct_a', 'host_a', [point(0, 10), point(1, 20)])]} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    expect(container.querySelector('.usage-chart-legend-reset')).toBeNull();
  });

  it('selects the focused bucket with Enter after moving with the arrow keys', () => {
    const onSelect = vi.fn();
    const limits = [
      limitSeries('acct_a', 'host_a', [point(0, 10), point(1, 20)]),
      limitSeries('acct_b', 'host_b', [point(0, 30), point(1, 40), point(2, 50)]),
    ];
    const { container } = render(<UsageOverTimeChart limits={limits} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={onSelect} />);
    const first = container.querySelector('[data-mark="limits-0-0"]') as SVGElement;
    expect(first.getAttribute('tabindex')).toBe('0');
    expect(container.querySelector('[data-mark="limits-1-1"]')?.getAttribute('tabindex')).toBe('-1');
    fireEvent.keyDown(first, { key: 'ArrowDown' });
    fireEvent.keyDown(container.querySelector('[data-mark="limits-1-0"]') as Element, { key: 'ArrowRight' });
    const target = container.querySelector('[data-mark="limits-1-1"]') as SVGElement;
    expect(target.getAttribute('tabindex')).toBe('0');
    expect(first.getAttribute('tabindex')).toBe('-1');
    fireEvent.keyDown(target, { key: 'Enter' });
    expect(onSelect).toHaveBeenCalledTimes(1);
    expect(onSelect).toHaveBeenCalledWith({ bucketStartUtc: hour(1), bucketEndUtc: hour(2), provider: 'anthropic', accountKey: 'acct_b', hostId: 'host_b' });
    fireEvent.keyDown(target, { key: ' ' });
    expect(onSelect).toHaveBeenCalledTimes(2);
  });

  it('selects from a click on a token bar and from the accessible data table', () => {
    const onSelect = vi.fn();
    const { container } = render(
      <UsageOverTimeChart limits={[limitSeries('acct_a', 'host_a', [point(0, 10)])]} tokens={[tokenSeries('openai', [100, 250])]} fromUtc={FROM} toUtc={TO} onSelectBucket={onSelect} />,
    );
    expect(screen.getByText('Tokens recorded at completion')).toBeInTheDocument();
    fireEvent.click(container.querySelector('[data-mark="tokens-0-1"]') as Element);
    expect(onSelect).toHaveBeenLastCalledWith({ bucketStartUtc: hour(1), bucketEndUtc: hour(2), provider: 'openai', accountKey: null, hostId: null });

    expect(screen.queryByRole('table')).not.toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Show chart data table' }));
    const table = screen.getByRole('table');
    const row = within(table).getAllByRole('row').find((r) => r.textContent?.includes('acct_a')) as HTMLElement;
    expect(row).toBeDefined();
    fireEvent.click(within(row).getByRole('button', { name: /Show missions for/ }));
    expect(onSelect).toHaveBeenLastCalledWith({ bucketStartUtc: hour(0), bucketEndUtc: hour(1), provider: 'anthropic', accountKey: 'acct_a', hostId: 'host_a' });
    expect(within(table).getAllByText('250 tokens')).toHaveLength(1);
  });

  it('marks estimated series and points visibly and in the data table', () => {
    const estimated = limitSeries('acct_est', 'host_a', [point(0, 25, { estimated: true })]);
    const { container } = render(<UsageOverTimeChart limits={[estimated]} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    expect(container.querySelector('.usage-chart-series-estimated')).not.toBeNull();
    expect(container.querySelector('[data-mark="limits-0-0"]')?.getAttribute('aria-label')).toContain('Estimated');
    expect(within(container.querySelector('.usage-chart-legend') as HTMLElement).getByText('Estimated')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Show chart data table' }));
    expect(within(screen.getByRole('table')).getByText('Estimated')).toBeInTheDocument();
  });
  it('shows sample details on hover and keyboard focus and dismisses the tooltip', () => {
    const { container, rerender } = render(<UsageOverTimeChart limits={[limitSeries('acct_hover', 'host_a', [point(0, 42)])]} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    const mark = container.querySelector('[data-mark="limits-0-0"]')!;
    fireEvent.mouseMove(mark, { clientX: 200, clientY: 120 });
    const tooltip = screen.getByRole('tooltip');
    expect(tooltip.querySelector('.chart-tooltip-title')?.textContent).toBe(formatChartTime('en', hour(0), hour(1)));
    expect(tooltip.querySelector('.chart-tooltip-headline')?.textContent).toBe('42%');
    expect(tooltip.querySelector('.chart-tooltip-series')?.textContent).toBe('anthropic');
    expect(Array.from(tooltip.querySelectorAll('.chart-tooltip-details .chart-tooltip-row')).map((row) => [row.querySelector('.chart-tooltip-label')?.textContent, row.querySelector('.chart-tooltip-value')?.textContent]))
      .toEqual([['Account', 'acct_hover'], ['Host', 'host_a'], ['Window', '5-hour limit']]);
    expect(tooltip.querySelector('.chart-tooltip-flags')).toBeNull();
    expect(mark).toHaveAttribute('aria-describedby', screen.getByRole('tooltip').id);
    fireEvent.mouseLeave(mark);
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument();
    fireEvent.focus(mark);
    expect(screen.getByRole('tooltip')).toHaveTextContent('42%');
    fireEvent.keyDown(mark, { key: 'Escape' });
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument();
    fireEvent.mouseMove(mark, { clientX: 200, clientY: 120 });
    fireEvent.scroll(window);
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument();
    fireEvent.mouseMove(mark, { clientX: 200, clientY: 120 });
    rerender(<UsageOverTimeChart limits={[]} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument();
  });

  it('uses the nearest bucket when hovering or clicking the line', () => {
    const onSelect = vi.fn();
    const { container } = render(<UsageOverTimeChart limits={[limitSeries('acct_line', 'host_a', [point(0, 10), point(1, 20), point(2, 30)])]} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={onSelect} />);
    const svg = container.querySelector('svg')!;
    vi.spyOn(svg, 'getBoundingClientRect').mockReturnValue({ left: 0, top: 0, width: 800, height: 190, right: 800, bottom: 190, x: 0, y: 0, toJSON: () => ({}) });
    const line = container.querySelector('polyline.usage-line-segment')!;
    fireEvent.mouseMove(line, { clientX: 115, clientY: 100 });
    expect(screen.getByRole('tooltip')).toHaveTextContent('10%');
    fireEvent.click(line, { clientX: 115, clientY: 100 });
    expect(onSelect).toHaveBeenLastCalledWith(expect.objectContaining({ bucketStartUtc: hour(0), bucketEndUtc: hour(1) }));
    fireEvent.mouseMove(line, { clientX: 235, clientY: 100 });
    expect(screen.getByRole('tooltip')).toHaveTextContent('20%');
    fireEvent.mouseLeave(line);
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument();
  });

  it('shows the facts of a token bar in elements of their own on hover and on focus, without a native title', () => {
    const series = tokenSeries('openai', [1234567, 0]);
    series.points[0].estimated = true;
    const { container } = render(<UsageOverTimeChart limits={[]} tokens={[tokenSeries('anthropic', [5, 5]), series]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    const bar = container.querySelector('[data-mark="tokens-1-0"]')!;
    expect(container.querySelector('title')).toBeNull();
    expect(bar).not.toHaveAttribute('title');
    // The accessible name keeps every fact.
    const count = new Intl.NumberFormat().format(1234567);
    expect(bar).toHaveAttribute('aria-label', `openai, ${hour(0)} to ${hour(1)}: ${count} tokens Estimated`);

    const check = () => {
      const tooltip = screen.getByRole('tooltip');
      expect(tooltip.querySelector('.chart-tooltip-title')?.textContent).toBe(formatChartTime('en', hour(0), hour(1)));
      expect(tooltip.querySelector('.chart-tooltip-headline')?.textContent).toBe(`${count} tokens`);
      expect(tooltip.querySelector('.chart-tooltip-series')?.textContent).toBe('openai');
      expect((tooltip.querySelector('.chart-tooltip-swatch') as HTMLElement).style.background).toBe(bar.getAttribute('fill'));
      expect(Array.from(tooltip.querySelectorAll('.chart-tooltip-flag')).map((flag) => flag.textContent)).toEqual(['Estimated']);
      expect(bar).toHaveAttribute('aria-describedby', tooltip.id);
    };
    const gone = () => {
      expect(screen.queryByRole('tooltip')).not.toBeInTheDocument();
      expect(bar).not.toHaveAttribute('aria-describedby');
    };
    fireEvent.mouseMove(bar, { clientX: 200, clientY: 120 });
    check();
    fireEvent.mouseLeave(bar);
    gone();
    fireEvent.mouseMove(bar, { clientX: 200, clientY: 120 });
    fireEvent.keyDown(document.body, { key: 'Escape' });
    gone();
    fireEvent.focus(bar);
    check();
    fireEvent.keyDown(bar, { key: 'Escape' });
    gone();
    fireEvent.focus(bar);
    fireEvent.blur(bar);
    gone();
  });

  it('keeps the tooltip of a focused bar when the browser scrolls it into view, and moves it with the arrow keys', () => {
    const { container } = render(<UsageOverTimeChart limits={[]} tokens={[tokenSeries('openai', [10, 20])]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    const bar = container.querySelector('[data-mark="tokens-0-0"]') as SVGElement;
    act(() => bar.focus());
    fireEvent.scroll(window);
    expect(screen.getByRole('tooltip').querySelector('.chart-tooltip-headline')).toHaveTextContent('10 tokens');
    fireEvent.keyDown(bar, { key: 'ArrowRight' });
    expect(document.activeElement).toBe(container.querySelector('[data-mark="tokens-0-1"]'));
    expect(screen.getAllByRole('tooltip')).toHaveLength(1);
    expect(screen.getByRole('tooltip').querySelector('.chart-tooltip-headline')).toHaveTextContent('20 tokens');
  });

  it('shows a reset as a flag and a missing sample as the value', () => {
    const points = [point(0, 90, { lastResetUtc: hour(1) }), point(1, 5, { lastResetUtc: hour(6) }), point(2, null)];
    const { container } = render(<UsageOverTimeChart limits={[limitSeries('acct_reset', 'host_a', points)]} tokens={[]} fromUtc={FROM} toUtc={TO} onSelectBucket={vi.fn()} />);
    fireEvent.mouseMove(container.querySelector('[data-mark="limits-0-1"]')!, { clientX: 10, clientY: 10 });
    expect(screen.getByRole('tooltip').querySelector('.chart-tooltip-flag')).toHaveTextContent('Reset');
    fireEvent.mouseMove(container.querySelector('[data-mark="limits-0-2"]')!, { clientX: 10, clientY: 10 });
    expect(screen.getByRole('tooltip').querySelector('.chart-tooltip-headline')).toHaveTextContent('No sample');
  });
});
