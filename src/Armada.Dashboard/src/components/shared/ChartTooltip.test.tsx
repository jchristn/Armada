import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { formatChartTime } from '../../lib/chartTime';
import { placeChartTooltip, useChartTooltip } from './ChartTooltip';

const VIEW = { width: 800, height: 600 };
const BOX = { width: 200, height: 100 };

describe('placeChartTooltip', () => {
  it('stands below and beside the pointer, and changes sides at the right and bottom edges', () => {
    expect(placeChartTooltip({ x: 100, top: 100, bottom: 100 }, BOX, VIEW)).toEqual({ left: 114, top: 114 });
    expect(placeChartTooltip({ x: 780, top: 590, bottom: 590 }, BOX, VIEW)).toEqual({ left: 566, top: 476 });
  });

  it('stands above a focused mark near the bottom, without covering it', () => {
    expect(placeChartTooltip({ x: 100, top: 520, bottom: 590 }, BOX, VIEW).top).toBe(406);
  });

  it('stays in a viewport with no room on either side', () => {
    expect(placeChartTooltip({ x: 110, top: 50, bottom: 50 }, BOX, { width: 220, height: 120 })).toEqual({ left: 8, top: 8 });
  });
});

describe('formatChartTime', () => {
  const at = (day: number, hour: number, second = 0) => new Date(2026, 9, day, hour, 0, second).toISOString();
  const years = (text: string) => text.split('2026').length - 1;

  it('writes the date once when both ends are on one day', () => {
    const text = formatChartTime('en', at(1, 9), at(1, 14));
    expect(years(text)).toBe(1);
    expect(text).toMatch(/Oct 1, 2026/);
    expect(text).toMatch(/9:00/);
    expect(text).toMatch(/2:00/);
  });

  it('names both days when the ends are on different days', () => {
    const text = formatChartTime('en', at(1, 23), at(2, 1));
    expect(text).toMatch(/Oct 1/);
    expect(text).toMatch(/Oct 2/);
  });

  it('writes one time, seconds only when there are any, and text that is no time as it is', () => {
    expect(formatChartTime('en', at(1, 9))).not.toMatch(/9:00:/);
    expect(formatChartTime('en', at(1, 9, 5))).toMatch(/9:00:05/);
    expect(formatChartTime('en', 'soon', 'later')).toBe('soon - later');
  });
});

describe('useChartTooltip', () => {
  function Chart() {
    const { tooltip, showAtPointer, hide } = useChartTooltip();
    return <><div data-testid="mark" onMouseMove={(event) => showAtPointer(event, { title: 'Monday', rows: [{ label: 'Failed', value: '3', swatch: 'red' }, { label: 'Total', value: '9' }] })} onMouseLeave={hide} />{tooltip}</>;
  }

  it('renders rows of a swatch, a label and a value outside the chart', () => {
    const { container } = render(<Chart />);
    fireEvent.mouseMove(screen.getByTestId('mark'), { clientX: 10, clientY: 10 });
    const tooltip = screen.getByRole('tooltip');
    expect(container).not.toContainElement(tooltip);
    const rows = tooltip.querySelectorAll('.chart-tooltip-row');
    expect(rows).toHaveLength(2);
    expect(rows[0].querySelector('.chart-tooltip-label')).toHaveTextContent('Failed');
    expect(rows[0].querySelector('.chart-tooltip-value')).toHaveTextContent('3');
    expect(rows[0].querySelector('.chart-tooltip-swatch')).not.toBeNull();
    expect(rows[1].querySelector('.chart-tooltip-swatch')).toBeNull();
  });
});
