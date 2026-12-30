import { act, fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import type { Wake } from 'armada-ai-client/types/models';
import { formatChartTime } from '../../lib/chartTime';
import IntervalChart from './IntervalChart';

vi.mock('../../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../../i18n/runtime');
  const value = {
    locale: 'en',
    t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
    formatDateTime: (v: string | null | undefined) => v ?? '',
  };
  return { useLocale: () => value };
});

const wake = (id: string, day: number, minutes: number, outcome: Wake['outcome']) => (
  { id, createdUtc: `2026-10-0${day}T12:00:00.000Z`, endedUtc: null, intervalMinutes: minutes, outcome } as Wake
);
const WAKES = [wake('a', 1, 60, 'Quiet'), wake('b', 2, 120, 'Failed'), wake('c', 3, 240, null)];

function marks(): HTMLElement[] {
  const { container } = render(<IntervalChart wakes={WAKES} min={15} max={1440} />);
  expect(container.querySelector('title')).toBeNull();
  return Array.from(container.querySelectorAll<HTMLElement>('.interval-chart-mark'));
}

describe('IntervalChart', () => {
  it('shows the time, the wait and the outcome of a wake in elements of their own', () => {
    const mark = marks()[1];
    expect(mark).toHaveAttribute('aria-label', '2026-10-02T12:00:00.000Z: 2 hours, Failed');
    fireEvent.mouseMove(mark, { clientX: 50, clientY: 50 });
    const tooltip = screen.getByRole('tooltip');
    expect(tooltip.querySelector('.chart-tooltip-title')?.textContent).toBe(formatChartTime('en', '2026-10-02T12:00:00.000Z'));
    expect(tooltip.querySelector('.chart-tooltip-headline')).toHaveTextContent('2 hours');
    expect(tooltip.querySelector('.chart-tooltip-row .chart-tooltip-label')).toHaveTextContent('Outcome');
    expect(tooltip.querySelector('.chart-tooltip-row .chart-tooltip-value')).toHaveTextContent('Failed');
    expect(mark).toHaveAttribute('aria-describedby', tooltip.id);
    fireEvent.mouseLeave(mark);
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument();
  });

  it('is one tab stop whose arrow keys move the focus and the tooltip', () => {
    const all = marks();
    expect(all.map((mark) => mark.getAttribute('tabindex'))).toEqual(['0', '-1', '-1']);
    act(() => all[0].focus());
    expect(screen.getByRole('tooltip')).toHaveTextContent('1 hour');
    fireEvent.keyDown(all[0], { key: 'End' });
    expect(document.activeElement).toBe(all[2]);
    // A wake with no outcome yet has no outcome row.
    expect(screen.getByRole('tooltip').querySelector('.chart-tooltip-row')).toBeNull();
    fireEvent.keyDown(all[2], { key: 'ArrowLeft' });
    expect(document.activeElement).toBe(all[1]);
    expect(all[1]).toHaveAttribute('tabindex', '0');
    fireEvent.keyDown(all[1], { key: 'Escape' });
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument();
    act(() => all[0].focus());
    act(() => all[0].blur());
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument();
  });
});
