import { describe, expect, it } from 'vitest';
import type { LineageTimelineEntry } from 'armada-ai-client/types/models';
import { buildTimeline, PEOPLE_ROW, timeTicks } from './lineageTimeline';

const at = (minute: number) => new Date(Date.UTC(2026, 11, 18, 9, minute)).toISOString();
export const entry = (kind: LineageTimelineEntry['kind'], id: string, employee: string | null, start: number, end: number | null, more: Partial<LineageTimelineEntry> = {}): LineageTimelineEntry => ({
  kind, id, lineageId: 'lin_1', employeeId: employee, employeeName: employee && `Name of ${employee}`, label: kind === 'Mission' ? `Title ${id}` : 'Message', state: 'Completed', hop: null, depth: null, startUtc: at(start), endUtc: end == null ? null : at(end), ...more,
});

describe('buildTimeline', () => {
  const now = Date.parse(at(60));
  const built = buildTimeline([
    entry('HumanAct', 'ate_1', 'emp_b', 5, 5, { label: 'Escalation' }), entry('Turn', 'trn_1', 'emp_a', 0, 4, { hop: 0 }), entry('Mission', 'msn_1', 'emp_b', 6, 20, { hop: 1 }),
    entry('Mission', 'msn_2', 'emp_b', 10, null, { hop: 1 }), entry('Guard', 'grd_1', 'emp_b', 12, 12, { label: 'ReviewRounds' }), entry('Mission', 'msn_3', 'emp_b', 25, 30, { hop: 3 }),
  ], now);

  it('gives each employee a row in the order they began, and what people did the last one', () => {
    expect(built.rows.map((row) => row.key)).toEqual(['emp_a', 'emp_b', PEOPLE_ROW]);
    expect(built.rows[2].marks.map((mark) => mark.entry.id)).toEqual(['ate_1']);
  });

  it('puts work that overlaps below one another and runs open work until now', () => {
    const bars = built.rows[1].bars;
    expect(bars.map((bar) => [bar.entry.id, bar.lane])).toEqual([['msn_1', 0], ['msn_2', 1], ['msn_3', 0]]);
    expect([built.rows[1].lanes, bars[1].open, bars[1].end, built.end]).toEqual([2, true, now, now]);
  });

  it('marks a hand-over where the hop of an employee changes, not on each bar', () => {
    expect(built.rows[1].bars.map((bar) => bar.handed)).toEqual([1, null, 3]);
    expect(built.rows[0].bars[0].handed).toBeNull();
  });
});

it('has at most as many ticks as fit, all within the range', () => {
  const [start, end] = [Date.parse(at(3)), Date.parse(at(183))];
  const ticks = timeTicks(start, end, 4);
  expect(ticks.length).toBeGreaterThan(1);
  expect(ticks.length).toBeLessThanOrEqual(5);
  expect(ticks.every((tick) => tick >= start && tick <= end)).toBe(true);
});
