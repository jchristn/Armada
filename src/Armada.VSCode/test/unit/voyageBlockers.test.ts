import * as assert from 'assert';
import { describe, it } from 'node:test';
import type { VoyageProgress } from 'armada-ai-client/types/models';
import { voyageBlockerLines } from '../../src/surfaces/ops/opsTrees';

function progress(blockers: VoyageProgress['blockers']): VoyageProgress {
  return {
    voyage: { id: 'vyg_1', title: 'Gateway', status: 'InProgress' } as VoyageProgress['voyage'],
    totalMissions: 3, completedMissions: 1, failedMissions: 0, inProgressMissions: 1, missionCountsByStatus: {}, vesselId: null, vesselCount: 1, blockers,
  };
}

describe('voyage tree tooltip blockers (R17-6.5)', () => {
  it('names the main blocker and counts the others', () => {
    const lines = voyageBlockerLines(progress({
      voyageId: 'vyg_1', voyageStatus: 'InProgress', finished: false, summary: 'main', mainReason: 'HeldForReview', runningMissions: 0, blockerCount: 3,
      computedUtc: '2026-12-03T00:00:00Z',
      blockers: [{ reason: 'HeldForReview', missionId: 'msn_1', missionTitle: 'A', employeeName: null, missionStatus: 'Review', detailCode: null, captainId: null,
        sinceUtc: '2026-12-03T00:00:00Z', estimatedClearUtc: null, summary: 'Stage A is held for review.', actions: [] }],
    }));
    assert.strictEqual(lines.length, 2);
    assert.ok(lines[0].startsWith('**Held for review:**'));
    assert.ok(lines[1].includes('2 more blockers'));
    assert.ok(lines[1].includes('armada voyage why vyg_1'));
  });

  it('adds nothing without blockers or for a finished voyage', () => {
    assert.deepStrictEqual(voyageBlockerLines(progress(undefined)), []);
    assert.deepStrictEqual(voyageBlockerLines(progress({
      voyageId: 'vyg_1', voyageStatus: 'Complete', finished: true, summary: 'done', mainReason: null, runningMissions: 0, blockerCount: 0, computedUtc: '', blockers: [],
    })), []);
  });
});
