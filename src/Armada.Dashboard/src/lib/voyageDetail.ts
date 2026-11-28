import type { CaptainAssignmentOverride, Mission, Voyage, VoyageProgress } from '../types/models';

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

function camelKeys(value: unknown): Record<string, unknown> {
  if (!value || typeof value !== 'object') return {};
  return Object.fromEntries(Object.entries(value as Record<string, unknown>).map(([k, v]) => [k ? k.charAt(0).toLowerCase() + k.slice(1) : k, v]));
}

/**
 * The per-persona captain overrides recorded in the legacy JSON column (an empty list for none or unparseable JSON).
 * Keys are read in either casing, since the stored JSON predates the camelCase client.
 */
export function parseCaptainOverrides(json: string | null | undefined): CaptainAssignmentOverride[] {
  if (!json) return [];
  try {
    const parsed: unknown = JSON.parse(json);
    return Array.isArray(parsed) ? parsed.map((row) => camelKeys(row) as unknown as CaptainAssignmentOverride) : [];
  } catch {
    return [];
  }
}

/**
 * The voyage's per-persona captain assignments. 1.6.0 voyages store them as rows (`captainAssignments`, from the
 * voyage_captain_assignments table) and leave the JSON column empty; older voyages have only the JSON. Rows win;
 * the JSON is read only when there are none.
 */
export function voyageCaptainAssignments(voyage: Pick<Voyage, 'captainAssignments' | 'captainOverridesJson'>): CaptainAssignmentOverride[] {
  if (voyage.captainAssignments && voyage.captainAssignments.length > 0) return voyage.captainAssignments;
  return parseCaptainOverrides(voyage.captainOverridesJson);
}

/** A playbook delivery mode for display: 'InlineFullContent' becomes 'Inline Full Content'. */
export function formatDeliveryMode(value: string): string {
  return value.replace(/([a-z])([A-Z])/g, '$1 $2').trim();
}

/** The createMission payload that retries a failed mission with the same parameters. */
export function retryMissionPayload(m: Pick<Mission, 'title' | 'description' | 'vesselId' | 'voyageId' | 'priority'>): Partial<Mission> {
  return {
    title: m.title,
    description: m.description || undefined,
    vesselId: m.vesselId || undefined,
    voyageId: m.voyageId || undefined,
    priority: m.priority,
  } as Partial<Mission>;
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
