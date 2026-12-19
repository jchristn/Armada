import { describe, expect, it } from 'vitest';
import { BLOCKER_REASON_LABEL, blockerNeedsPerson, blockerSummary, blockerTagClass, blockersByMission, parseBudgetMinutes } from './voyageBlockers';
import type { VoyageBlockerReport } from 'armada-ai-client/types/models';

const report: VoyageBlockerReport = {
  voyageId: 'vyg_1', voyageStatus: 'InProgress', finished: false, summary: 's', mainReason: 'HeldForReview', runningMissions: 1,
  blockerCount: 2, computedUtc: '2026-12-03T00:00:00Z',
  blockers: [
    { reason: 'HeldForReview', missionId: 'msn_a', missionTitle: 'A', employeeName: 'Worker', missionStatus: 'Review', detailCode: null, captainId: null, sinceUtc: '2026-12-03T00:00:00Z', estimatedClearUtc: null, summary: 'a', actions: [] },
    { reason: 'Unknown', missionId: null, missionTitle: null, employeeName: null, missionStatus: null, detailCode: null, captainId: null, sinceUtc: '2026-12-03T00:00:00Z', estimatedClearUtc: null, summary: 'b', actions: [] },
  ],
};

describe('voyageBlockers', () => {
  it('labels every reason', () => {
    expect(Object.keys(BLOCKER_REASON_LABEL)).toHaveLength(15);
    expect(BLOCKER_REASON_LABEL.PausedForPerson).toBe('Needs a person');
  });

  it('words the reason in the reader\'s language, and quotes stored text as it is', () => {
    const de = (key: string) => (key === 'Stage "{{stage}}" could not land: {{reason}}.' ? 'Die Stage „{{stage}}“ konnte nicht landen: {{reason}}.' : key);
    const blocker = { summary: 'Stage "A" could not land: Conflict.', summaryKey: 'Stage "{{stage}}" could not land: {{reason}}.', summaryParams: { stage: 'A', reason: 'Conflict' } };
    expect(blockerSummary(de, blocker)).toBe('Die Stage „A“ konnte nicht landen: Conflict.');
    expect(blockerSummary(de, { summary: 'from an older server' })).toBe('from an older server');
  });

  it('maps blockers by mission and skips voyage-wide ones', () => {
    const map = blockersByMission(report);
    expect(map.size).toBe(1);
    expect(map.get('msn_a')?.reason).toBe('HeldForReview');
    expect(blockersByMission(null).size).toBe(0);
  });

  it('separates reasons that need a person', () => {
    expect(blockerNeedsPerson('LandingFailed')).toBe(true);
    expect(blockerNeedsPerson('WaitingForCapacity')).toBe(false);
    expect(blockerTagClass('OverBudget')).toBe('tag failed');
    expect(blockerTagClass('WaitingOnDependency')).toBe('tag pending');
  });

  it('accepts whole budgets from 1 to 1440 minutes', () => {
    expect(parseBudgetMinutes(' 90 ')).toBe(90);
    expect(parseBudgetMinutes('0')).toBeNull();
    expect(parseBudgetMinutes('1441')).toBeNull();
    expect(parseBudgetMinutes('1.5')).toBeNull();
  });
});
