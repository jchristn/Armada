import { describe, expect, it } from 'vitest';
import { captainLaunchHost, captainLoginHostFilter, countCaptainsByLogin, pageOfSorted } from './loginsTab';
import { usageSummaryHeadline } from './runtimeLogins';
import { selectionReasonKey } from './usageSelection';
import { loginBlockerActions } from './assignmentAdvice';
import { previewBlockAdvice, summarizePreview } from './captainTargetPreview';
import type { CaptainSelectionPreview } from '../types/models';

describe('1.6.0 backend fields the dashboard consumes', () => {
  it('turns the includeUsage summary into the usage bars headline', () => {
    const headline = usageSummaryHeadline({ fiveHourUsedPercent: 38, fiveHourResetsUtc: '2026-11-28T15:00:00Z', weeklyUsedPercent: 10, observedUtc: '2026-11-28T10:00:00Z', stale: true, status: 'Ok', snapshotCount: 2 }, 'ConfigDirectory');
    expect(headline.fiveHour?.usedPercent).toBe(38);
    expect(headline.fiveHour?.resetsUtc).toBe('2026-11-28T15:00:00Z');
    expect(headline.weekly?.usedPercent).toBe(10);
    expect(headline.stale).toBe(true);
    expect(headline.status).toBe('Ok');
    expect(usageSummaryHeadline(null, 'ApiKey')).toMatchObject({ status: null, apiKey: true });
    expect(usageSummaryHeadline({ snapshotCount: 0, status: null }, 'ConfigDirectory').status).toBeNull();
  });

  it('counts captains per login from one list and pages a client sort', () => {
    const counts = countCaptainsByLogin([{ loginId: 'rlg_1' }, { loginId: 'rlg_1' }, { loginId: null }, { loginId: 'rlg_2' }]);
    expect(counts.get('rlg_1')).toBe(2);
    expect(counts.get('rlg_2')).toBe(1);
    expect(pageOfSorted([1, 2, 3, 4, 5], 2, 2)).toEqual([3, 4]);
  });

  it('filters the Login picker to the host the server says the captain launches on', () => {
    expect(captainLoginHostFilter({ launchesOnAdmiral: true, launchHarborId: null })).toBe('');
    expect(captainLoginHostFilter({ launchesOnAdmiral: false, launchHarborId: 'hbr_1' })).toBe('hbr_1');
    expect(captainLoginHostFilter({})).toBeUndefined();
    expect(captainLaunchHost({ launchesOnAdmiral: false, launchHarborId: 'hbr_2', usageCaptureHarborId: null })).toBe('hbr_2');
    expect(captainLaunchHost({ usageCaptureHarborId: 'hbr_3' })).toBe('hbr_3');
  });

  it('uses the shared reason text keys and clears the new blocker reasons', () => {
    expect(selectionReasonKey('LoginInactive')).toBe('usageSelection.reason.loginInactive');
    expect(selectionReasonKey('HarborLacksRuntimeLogins')).toBe('usageSelection.reason.harborLacksLogins');
    expect(selectionReasonKey('TieBreak')).toBe('usageSelection.reason.tieBreak');
    expect(loginBlockerActions({ reason: 'LoginInactive' as never, selectionReasonCode: null, untilUtc: null, selectionNextReconsiderUtc: null })[0]).toMatchObject({ text: 'usageSelection.reason.loginInactive', path: '/captains?tab=logins' });
    expect(previewBlockAdvice('HarborLacksRuntimeLogins').fixTo).toBe('/configuration?tab=harbors');
    expect(previewBlockAdvice('LoginInactive').text).toBe('usageSelection.reason.loginInactive');
  });

  it('carries the exact preview counts', () => {
    const preview = { missionId: '', mode: 'Enforce', strategy: 'MostRemainingAllowance', evaluatedUtc: '', reasonCode: 'NoEligibleCaptain', candidateCount: 3, eligibleCount: 0,
      candidates: { success: true, pageNumber: 1, pageSize: 5, totalPages: 1, totalRecords: 0, totalMs: 0, objects: [] } } as unknown as CaptainSelectionPreview;
    expect(summarizePreview(preview, [], [])).toMatchObject({ kind: 'blocked', candidateCount: 3, eligibleCount: 0 });
    expect(summarizePreview({ ...preview, candidateCount: undefined, eligibleCount: undefined }, [], []).candidateCount).toBeNull();
  });
});
