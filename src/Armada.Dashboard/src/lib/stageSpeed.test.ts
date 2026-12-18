import { describe, expect, it } from 'vitest';
import { formatStageDuration, slowCaptainMap, slowEmployees } from './stageSpeed';
import type { CaptainStageSpeed, StageSpeedReport } from 'armada-ai-client/types/models';

function speed(captainId: string, slow: boolean): CaptainStageSpeed {
  return {
    captainId, window: 50, slow, computedUtc: '2026-12-03T00:00:00Z',
    employees: [
      { captainId, employeeName: 'Worker', samples: 10, p50Ms: 60000, p95Ms: 90000, ranked: true, fleetMedianMs: 60000, slow: false },
      { captainId, employeeName: 'TestEngineer', samples: 8, p50Ms: 2280000, p95Ms: 3000000, ranked: true, fleetMedianMs: 72000, slow },
    ],
  };
}

describe('stage speed', () => {
  it('formats durations like the routing explanation', () => {
    expect(formatStageDuration(45000)).toBe('45 s');
    expect(formatStageDuration(72000)).toBe('1.2 min');
    expect(formatStageDuration(2280000)).toBe('38 min');
    expect(formatStageDuration(9000000)).toBe('2.5 h');
    expect(formatStageDuration(null)).toBe('-');
  });

  it('lists the employees a captain is slow for', () => {
    expect(slowEmployees(speed('cpt_a', true)).map(p => p.employeeName)).toEqual(['TestEngineer']);
    expect(slowEmployees(speed('cpt_b', false))).toEqual([]);
    expect(slowEmployees(null)).toEqual([]);
  });

  it('maps only slow captains', () => {
    const report: StageSpeedReport = { window: 50, minimumSamples: 3, slowFactor: 5, computedUtc: '2026-12-03T00:00:00Z', captains: [speed('cpt_a', true), speed('cpt_b', false)] };
    const map = slowCaptainMap(report);
    expect([...map.keys()]).toEqual(['cpt_a']);
    expect(slowCaptainMap(null).size).toBe(0);
  });
});
