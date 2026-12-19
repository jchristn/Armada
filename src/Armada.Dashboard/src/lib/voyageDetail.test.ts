import { describe, expect, it, vi } from 'vitest';
import type { Mission, Voyage, VoyageProgress } from 'armada-ai-client/types/models';
import { formatDeliveryMode, isVoyageActive, voyageCaptainAssignments, restartMissions, splitVoyageResponse, voyageProgress, voyageProgressFromDetail } from './voyageDetail';

describe('voyage detail helpers', () => {
  it('summarizes progress', () => {
    expect(voyageProgress([])).toEqual({ total: 0, completed: 0, failed: 0, percent: 0 });
    expect(voyageProgress([{ status: 'Complete' }, { status: 'Failed' }, { status: 'InProgress' }])).toEqual({ total: 3, completed: 1, failed: 1, percent: 33 });
  });

  it('knows which voyages are still running', () => {
    expect(isVoyageActive('Open')).toBe(true);
    expect(isVoyageActive('InProgress')).toBe(true);
    expect(isVoyageActive('Complete')).toBe(false);
    expect(isVoyageActive(null)).toBe(false);
  });

  it('formats delivery modes', () => {
    expect(formatDeliveryMode('InlineFullContent')).toBe('Inline Full Content');
    expect(formatDeliveryMode('AttachIntoWorktree')).toBe('Attach Into Worktree');
  });

  it('restarts each failed mission once, and not one that another restart brought back', async () => {
    const restart = vi.fn((id: string) => Promise.resolve({ id, restoredMissionIds: id === 'msn_1' ? ['msn_2'] : null } as Mission));
    await restartMissions([{ id: 'msn_1' }, { id: 'msn_2' }, { id: 'msn_3' }], restart);
    expect(restart.mock.calls).toEqual([['msn_1'], ['msn_3']]);
  });

  it('splits the voyage detail (counts, no embedded missions) and a bare voyage', () => {
    const voyage = { id: 'vyg_1' } as Voyage;
    const detail = { voyage, totalMissions: 3, completedMissions: 1, failedMissions: 1, inProgressMissions: 1, missionCountsByStatus: { Complete: 1, Failed: 1, InProgress: 1 }, vesselId: 'vsl_1', vesselCount: 1 } as VoyageProgress;
    expect(splitVoyageResponse(detail)).toEqual({ voyage, detail });
    expect(splitVoyageResponse({ voyage })?.detail?.missionCountsByStatus).toEqual({});
    expect(splitVoyageResponse(voyage)).toEqual({ voyage, detail: null });
  });

  it('computes progress from the server counts, not from one page of missions', () => {
    expect(voyageProgressFromDetail(null)).toEqual({ total: 0, completed: 0, failed: 0, percent: 0 });
    expect(voyageProgressFromDetail({ totalMissions: 2500, missionCountsByStatus: { Complete: 1250, Failed: 10 } })).toEqual({ total: 2500, completed: 1250, failed: 10, percent: 50 });
  });
  it('reads the assignment rows', () => {
    expect(voyageCaptainAssignments({ captainAssignments: [{ employeeName: 'Worker', loginId: 'rlg_1' }] })).toEqual([{ employeeName: 'Worker', loginId: 'rlg_1' }]);
    expect(voyageCaptainAssignments({ captainAssignments: null })).toEqual([]);
  });
});
