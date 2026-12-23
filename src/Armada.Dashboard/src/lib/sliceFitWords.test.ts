import { describe, expect, it } from 'vitest';
import type { PlanFitReport, SliceFit } from 'armada-ai-client/types/models';
import { planFitSummary } from './sliceFitWords';

const t = (text: string, params?: Record<string, unknown>) => {
  const count = Number(params?.count ?? 0);
  const plural = text.replace(/\{count, plural, one \{([^}]*)\} other \{([^}]*)\}\}/, (_all, one: string, other: string) => (count === 1 ? one : other).replace('#', String(count)));
  return plural.replace(/\{\{(\w+)\}\}/g, (_all, key: string) => String(params?.[key] ?? ''));
};

function slice(estimate: SliceFit['estimate']): SliceFit {
  return { slice: 1, title: null, duty: 'Build', employeeId: null, employeeName: null, chosenBy: 'Plan', captainTarget: null, tier: null, estimate, verifier: null, limit: {}, result: 'Unknown', reasons: [] } as unknown as SliceFit;
}

function report(slices: SliceFit[]): PlanFitReport {
  return { planId: 'msn_1', contractVersion: 1, fits: true, result: 'Unknown', slices, findings: [], contractErrors: [], summary: '' };
}

describe('planFitSummary', () => {
  it('says a slice without an estimate has none, instead of that it was not checked', () => {
    expect(planFitSummary(report([slice(null)]), t).text).toBe('1 slice has no estimate, so its size is not checked');
    expect(planFitSummary(report([slice(null), slice(null)]), t).text).toBe('2 slices have no estimate, so their size is not checked');
  });

  it('keeps the count of slices not checked when some have an estimate', () => {
    expect(planFitSummary(report([slice({ files: 2 } as SliceFit['estimate']), slice(null)]), t).text).toBe('2 of 2 slices not checked for size');
  });
});
