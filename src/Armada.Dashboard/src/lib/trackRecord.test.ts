import { describe, expect, it } from 'vitest';
import type { EmployeeTrackRecordReport, TrackRecordRate } from 'armada-ai-client/types/models';
import { translateTemplate } from '../i18n/runtime';
import { batteryEstimate, checksWork, emptyRecordText, isEarlierDefinition, measuredModel, percentText, rateLine, readRate, TRACK_RECORD_TEXT } from './trackRecord';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
const rate = (count: number, of: number, lower: number, upper: number): TrackRecordRate => ({ count, of, rate: of ? count / of : null, lower, upper });
const report = (over: Partial<EmployeeTrackRecordReport> = {}): EmployeeTrackRecordReport => ({
  employeeId: 'emp_1', employeeName: 'Judge', records: [], detection: [], findings: { raised: 0, upheld: 0, notUpheld: 0, unsettled: 0 }, precision: { count: 0, of: 0, rate: null, lower: null, upper: null }, ...over,
});

describe('track record words', () => {
  it('leads with the range when few were counted, so 15 of 15 never reads as 100%', () => {
    expect(readRate(t, rate(15, 15, 0.796, 1))).toEqual({ few: true, headline: '80% to 100%', detail: '15 of 15, too few to be sure' });
    expect(readRate(t, rate(0, 8, 0, 0.324))).toEqual({ few: true, headline: '0% to 32%', detail: '0 of 8, too few to be sure' });
  });

  it('leads with the rate when enough were counted, with the counts and the range', () => {
    expect(readRate(t, rate(140, 150, 0.882, 0.963))).toEqual({ few: false, headline: '93%', detail: '140 of 150, likely 88% to 96%' });
  });

  it('says that nothing was measured instead of showing 0%', () => {
    expect(readRate(t, { count: 0, of: 0, rate: null, lower: null, upper: null })).toBeNull();
    expect(rateLine(t, null)).toBe('Not measured');
  });

  it('never rounds to all or nothing', () => {
    expect(percentText(0.997)).toBe('99%');
    expect(percentText(0.002)).toBe('1%');
    expect(percentText(1)).toBe('100%');
  });

  it('states plainly that nobody measured it', () => {
    expect(emptyRecordText(report(), true)).toBe(TRACK_RECORD_TEXT.notMeasured);
    expect(emptyRecordText(report(), false)).toBe(TRACK_RECORD_TEXT.noWork);
    expect(emptyRecordText(report({ findings: { raised: 1, upheld: 0, notUpheld: 0, unsettled: 1 } }), true)).toBeNull();
  });

  it('names the model, the definition and who checks work', () => {
    expect(measuredModel(t, 'model:gpt-6.1')).toBe('gpt-6.1');
    expect(measuredModel(t, 'default:codex')).toBe('Default model');
    expect(isEarlierDefinition({ revisionId: 'erv_1' }, 'erv_2')).toBe(true);
    expect(isEarlierDefinition({ revisionId: null }, 'erv_2')).toBe(false);
    expect(checksWork({ duties: ['Build', 'Judge'] })).toBe(true);
    expect(checksWork({ duties: ['Build'] })).toBe(false);
  });

  it('says what it cannot estimate', () => {
    const run = (estimatedTokens: number | null, skippedReason: string | null = null) => ({ employeeId: 'e', employeeName: 'Judge', captainId: 'c', captainName: 'C', estimatedTokens, estimatedFromReviews: 0, runId: null, skippedReason });
    const result = (...runs: ReturnType<typeof run>[]) => batteryEstimate(t, { preview: true, reviewsPerRun: 48, runs }, String);
    expect(result(run(500), run(700))).toBe('About 1200 tokens, judged by earlier measurements.');
    expect(result(run(500), run(null))).toContain('and more for the captains without one');
    expect(result(run(null))).toContain('Nobody can tell yet');
    expect(result(run(500), run(null, 'none'))).toBe('About 500 tokens, judged by earlier measurements.');
  });
});
