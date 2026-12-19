import type { CaptainAssignmentOverride, Mission, Voyage, VoyageProgress } from 'armada-ai-client/types/models';

/** Pure logic of the voyage detail page, shared by the dashboard (pages/VoyageDetail.tsx) and the mobile app. */

export interface VoyageProgressSummary {
  total: number;
  completed: number;
  failed: number;
  /** Rounded percentage of completed missions (0 when there are none). */
  percent: number;
}

/** Missions per page on the voyage detail's missions table (the server pages them; the voyage carries the counts). */
export const VOYAGE_MISSION_PAGE_SIZE = 50;

/** Progress from the voyage detail's server counts (GET /api/v1/voyages/{id}), so it covers every mission, not one page. */
export function voyageProgressFromDetail(detail: Pick<VoyageProgress, 'totalMissions' | 'missionCountsByStatus'> | null | undefined): VoyageProgressSummary {
  const total = detail?.totalMissions ?? 0;
  const counts = detail?.missionCountsByStatus ?? {};
  const completed = counts['Complete'] ?? 0;
  const failed = counts['Failed'] ?? 0;
  const percent = total > 0 ? Math.round((completed / total) * 100) : 0;
  return { total, completed, failed, percent };
}

export function voyageProgress(missions: readonly Pick<Mission, 'status'>[]): VoyageProgressSummary {
  const completed = missions.filter((m) => m.status === 'Complete').length;
  const failed = missions.filter((m) => m.status === 'Failed').length;
  const percent = missions.length > 0 ? Math.round((completed / missions.length) * 100) : 0;
  return { total: missions.length, completed, failed, percent };
}

/** A voyage still running can be cancelled; one that is not can be deleted. */
export function isVoyageActive(status: string | null | undefined): boolean {
  return status === 'Open' || status === 'InProgress';
}

/** The voyage's per-employee captain assignments (an empty list for none). */
export function voyageCaptainAssignments(voyage: Pick<Voyage, 'captainAssignments'>): CaptainAssignmentOverride[] {
  return voyage.captainAssignments ?? [];
}

/** A playbook delivery mode for display: 'InlineFullContent' becomes 'Inline Full Content'. */
export function formatDeliveryMode(value: string): string {
  return value.replace(/([a-z])([A-Z])/g, '$1 $2').trim();
}

/**
 * Start failed missions again as they were defined (a copy would lose the employee, the duty and the place in the voyage).
 * A restart can bring back others of the list, which then need none of their own.
 */
export async function restartMissions(missions: Pick<Mission, 'id'>[], restart: (id: string) => Promise<Mission>): Promise<void> {
  const started = new Set<string>();
  for (const { id } of missions) {
    if (started.has(id)) continue;
    const mission = await restart(id);
    started.add(mission.id);
    (mission.restoredMissionIds ?? []).forEach((restored) => started.add(restored));
  }
}

/** getVoyage answers the voyage with its mission counts (VoyageProgress); a bare voyage has no counts. */
export interface VoyageResponseParts {
  voyage: Voyage;
  detail: VoyageProgress | null;
}

export function splitVoyageResponse(raw: unknown): VoyageResponseParts {
  const value = raw as VoyageProgress | Voyage;
  if (value && typeof value === 'object' && 'voyage' in value && value.voyage) {
    const detail = value as VoyageProgress;
    return { voyage: detail.voyage, detail: { ...detail, missionCountsByStatus: detail.missionCountsByStatus ?? {} } };
  }
  return { voyage: value as Voyage, detail: null };
}
