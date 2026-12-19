/**
 * Home (System Status) logic shared by the dashboard and the mobile app: the /api/v1/status snapshot shape the
 * Home page reads, voyage progress, the alert banners, and the recent-missions filter.
 */
import type { MissionSummary } from 'armada-ai-client/types/models';

/** One row of POST /api/v1/voyages/progress/enumerate (the status snapshot carries only the voyage counts). */
export interface VoyageProgress {
  voyage: {
    id: string;
    title: string;
    status: string;
  };
  totalMissions: number;
  completedMissions: number;
  failedMissions: number;
  /** Vessel of the voyage's earliest mission, or null. */
  vesselId?: string | null;
  /** Distinct vessels the voyage's missions target. */
  vesselCount?: number;
}

/** Active voyages the Home page lists (one page; the Voyages tab pages the rest). */
export const HOME_VOYAGE_PAGE_SIZE = 10;

export interface DashboardStatusData {
  totalCaptains: number;
  idleCaptains: number;
  workingCaptains: number;
  stalledCaptains: number;
  activeVoyages: number;
  inProgressVoyages?: number;
  openVoyages?: number;
  memoryPressureDeferrals?: number;
  missionsByStatus: Record<string, number>;
  recentEvents: Array<{
    id: string;
    eventType: string;
    message: string;
    createdUtc: string;
  }>;
}

export interface DashboardAlert {
  level: 'error' | 'warning';
  message: string;
  action?: string;
  link?: string;
}

/** Statuses offered by the Home recent-missions status filter. */
export const RECENT_MISSION_STATUSES = ['Pending', 'Blocked', 'Assigned', 'InProgress', 'WaitingForApproval', 'AwaitingAnswer', 'AwaitingAmendment', 'Testing', 'Review', 'Complete', 'Failed', 'Cancelled'];

/** Completed share of a voyage's missions, as a whole percentage. */
export function voyagePercent(vp: VoyageProgress): number {
  if (!vp.totalMissions) return 0;
  return Math.round((vp.completedMissions / vp.totalMissions) * 100);
}

/** Sum of missions over every status. */
export function totalMissionCount(status: Pick<DashboardStatusData, 'missionsByStatus'> | null | undefined): number {
  if (!status?.missionsByStatus) return 0;
  return Object.values(status.missionsByStatus).reduce((sum, n) => sum + n, 0);
}

/**
 * The Home alert banners for a status snapshot (stalled captains, failures, landing failures, blocked dispatch). Only an
 * administrator may restart work or captains, so a member is told to ask an executive.
 */
export function dashboardAlerts(status: DashboardStatusData | null | undefined, t: Translate, member = false): DashboardAlert[] {
  if (!status) return [];
  if (member) return dashboardAlerts(status, t).map((alert) => ({ ...alert, action: t('Ask an executive what to do about it.'), link: '/executives' }));
  const result: DashboardAlert[] = [];
  const ms = status.missionsByStatus || {};
  const stalledCount = status.stalledCaptains ?? 0;
  const failedCount = (ms['Failed'] ?? 0);
  const landingFailedCount = (ms['LandingFailed'] ?? 0);
  const pendingCount = (ms['Pending'] ?? 0);
  const idleCount = status.idleCaptains ?? 0;
  const workingCount = status.workingCaptains ?? 0;
  const totalCaptains = status.totalCaptains ?? 0;

  if (stalledCount > 0) {
    result.push({
      level: 'error',
      message: t('{{count}} captain(s) stalled -- recovery attempts exhausted.', { count: stalledCount }),
      action: t('Stop and restart stalled captains to resume work.'),
      link: '/captains',
    });
  }

  if (failedCount > 0) {
    result.push({
      level: 'warning',
      message: t('{{count}} mission(s) failed.', { count: failedCount }),
      action: t('Review and restart failed missions.'),
      link: '/missions',
    });
  }

  if (landingFailedCount > 0) {
    result.push({
      level: 'warning',
      message: t('{{count}} mission(s) failed to land -- work was produced but could not be merged.', { count: landingFailedCount }),
      action: t('Retry landing or restart these missions.'),
      link: '/missions',
    });
  }

  if (pendingCount > 0 && idleCount > 0 && workingCount === 0) {
    result.push({
      level: 'warning',
      message: t('{{pending}} pending mission(s) but no captains are working. {{idle}} captain(s) idle.', { pending: pendingCount, idle: idleCount }),
      action: t('Vessels may have concurrent mission limits blocking dispatch, or missions may be assigned to a vessel with an active mission.'),
    });
  }

  if (totalCaptains === 0 && pendingCount > 0) {
    result.push({
      level: 'error',
      message: t('{{count}} pending mission(s) but no captains exist.', { count: pendingCount }),
      action: t('Create a captain to start processing missions.'),
      link: '/captains',
    });
  }

  return result;
}

export interface RecentMissionFilters {
  status: string;
  vesselId: string;
  captainId: string;
}

/** The Home recent-missions filter (empty values match everything). */
export function filterRecentMissions(missions: MissionSummary[], filters: RecentMissionFilters): MissionSummary[] {
  return missions.filter((m) => {
    if (filters.status && m.status !== filters.status) return false;
    if (filters.vesselId && m.vesselId !== filters.vesselId) return false;
    if (filters.captainId && m.captainId !== filters.captainId) return false;
    return true;
  });
}

/** Whether a mission can be restarted (or, when Pending, started) from a row menu; matches the server's restart rule. */
export function canRestartFromHome(status: string): boolean {
  return status === 'Pending' || status === 'Failed' || status === 'Cancelled' || status === 'LandingFailed';
}

/** Fleet action runs link from the Home KPI: Pending when nothing runs but some wait, else Running. */
export function activeFleetActionRunsLink(runs: { pending: number; running: number } | null): string {
  return runs && runs.running === 0 && runs.pending > 0
    ? '/fleet-actions?tab=runs&status=Pending'
    : '/fleet-actions?tab=runs&status=Running';
}

export type ServerHealthIndicator = 'healthy' | 'warning' | 'error';

/** The sidebar health light for a /api/v1/status/health response (either property casing). */
export function serverHealthIndicator(data: Record<string, unknown> | null | undefined): ServerHealthIndicator {
  if (!data) return 'error';
  const status = String(data.status || data.Status || '').toLowerCase();
  if (status === 'healthy' || status === 'ok') return 'healthy';
  if (status === 'degraded' || status === 'warning') return 'warning';
  return 'error';
}

// ---------------------------------------------------------------------------------------------------------------
// Runtime login attention items (1.6.0)

/** The Logins tab of the Captains hub. */
export const LOGINS_TAB_LINK = '/captains?tab=logins';

/** Counts of logins that need an operator, from the health route or computed from the login list. */
export interface LoginAttentionCounts {
  signedOut: number;
  expired: number;
  expiring: number;
  unreachable: number;
}

/** The counts from GET /api/v1/status/health's RuntimeLogins block, or null when the server does not report it. */
export function loginAttentionFromHealth(health: Record<string, unknown> | null | undefined): LoginAttentionCounts | null {
  const block = health?.runtimeLogins as Partial<LoginAttentionCounts> | null | undefined;
  if (!block || typeof block !== 'object') return null;
  const n = (v: unknown) => (typeof v === 'number' && Number.isFinite(v) ? v : 0);
  return { signedOut: n(block.signedOut), expired: n(block.expired), expiring: n(block.expiring), unreachable: n(block.unreachable) };
}

type Translate = (text: string, params?: Record<string, string | number | null | undefined>) => string;

/**
 * The Home alert banners for logins: signed out or expired (error: their captains wait), unreachable hosts and
 * sign-ins expiring soon (warnings). Each links to the Logins tab. Messages are already translated.
 */
export function runtimeLoginAlerts(counts: LoginAttentionCounts | null | undefined, t: Translate): DashboardAlert[] {
  if (!counts) return [];
  const result: DashboardAlert[] = [];
  const out = counts.signedOut + counts.expired;
  if (out > 0) {
    result.push({
      level: 'error',
      message: t('Runtime logins signed out or expired: {{count}}.', { count: out }),
      action: t('Captains on these logins wait. Sign them in again on their host, then verify.'),
      // Open the tab already filtered to the logins that need it, when they share one status.
      link: counts.expired === 0 ? `${LOGINS_TAB_LINK}&status=SignedOut` : counts.signedOut === 0 ? `${LOGINS_TAB_LINK}&status=Expired` : LOGINS_TAB_LINK,
    });
  }
  if (counts.unreachable > 0) {
    result.push({
      level: 'warning',
      message: t('Runtime logins on an unreachable host: {{count}}.', { count: counts.unreachable }),
      action: t('Check that their Harbor is connected, then verify the logins.'),
      link: LOGINS_TAB_LINK,
    });
  }
  if (counts.expiring > 0) {
    result.push({
      level: 'warning',
      message: t('Runtime login sign-ins expiring soon: {{count}}.', { count: counts.expiring }),
      action: t('Sign them in again before they expire so their captains keep running.'),
      link: LOGINS_TAB_LINK,
    });
  }
  return result;
}
