import { enumerateRuntimeLogins } from '@dashboard/api/client';
import type { LoginBlockerAction } from '@dashboard/lib/assignmentAdvice';
import { loginBlockerActions } from '@dashboard/lib/assignmentAdvice';
import type { PreviewBlockAdvice } from '@dashboard/lib/captainTargetPreview';
import { previewBlockAdvice } from '@dashboard/lib/captainTargetPreview';
import type { LoginUsageHeadline } from '@dashboard/lib/runtimeLogins';
import { selectionReasonKey } from '@dashboard/lib/usageSelection';
import type {
  Captain, CaptainSelectionPreview, EnumerationResult, HostPlatform, MissionAssignmentBlocker, RuntimeLogin, RuntimeLoginDrainResult,
  RuntimeLoginMode, RuntimeLoginQuery, UsageSnapshotView, UsageWindow,
} from '@dashboard/types/models';
import { sessionRequest, type ServerSession } from '../../../api/serverSession';

/*
 * Mobile-side equivalents of the 1.6.0 backend fix-up fields (merge b1b0678aa) that the shared dashboard client,
 * models and libs do not carry yet in this tree. Each one names the shared member it stands in for; when the shared
 * code gains it, the shared one replaces the definition here.
 */

/** RuntimeLoginUsageSummary: the compact usage a login row carries with includeUsage (shared: RuntimeLogin.usage). */
export interface RuntimeLoginUsageSummary {
  fiveHourUsedPercent: number | null;
  fiveHourResetsUtc: string | null;
  weeklyUsedPercent: number | null;
  weeklyResetsUtc: string | null;
  remainingPercent: number | null;
  band: 'Comfortable' | 'Constrained' | 'Unknown' | 'Blocked';
  observedUtc: string | null;
  stale: boolean;
  status: UsageSnapshotView['status'] | null;
  snapshotCount: number;
}

/** A login row read with includeUsage. */
export type RuntimeLoginWithUsage = RuntimeLogin & { usage?: RuntimeLoginUsageSummary | null };

/** The launch host fields of a captain response (shared: Captain.launchHarborId and launchesOnAdmiral). */
export type CaptainWithLaunchHost = Captain & { launchHarborId?: string | null; launchesOnAdmiral?: boolean };

/** The exact match counts of a target preview (shared: CaptainSelectionPreview.candidateCount and eligibleCount). */
export type CaptainSelectionPreviewWithCounts = CaptainSelectionPreview & { candidateCount?: number; eligibleCount?: number };

/** The full drain response (shared: RuntimeLoginDrainResult). */
export type RuntimeLoginDrainOutcome = RuntimeLoginDrainResult & {
  changed?: boolean;
  runningMissionCount?: number;
  holdReasonCode?: string;
  checkedUtc?: string;
};

/** POST /api/v1/runtime-logins/{id}/open-terminal (shared: RuntimeLoginTerminalResult). */
export interface RuntimeLoginTerminalResult {
  loginId: string;
  harborId: string | null;
  hostPlatform: HostPlatform;
  opened: boolean;
  message: string | null;
  command: string | null;
  workingDirectory: string | null;
}

/** The error code of a 409 from open-terminal when the login's host cannot open terminals. */
export const UNSUPPORTED_ON_HOST_CODE = 'RuntimeLoginUnsupportedOnHost';

/** One page of logins with each row's usage summary (shared: listRuntimeLogins with includeUsage). */
export function listRuntimeLoginsWithUsage(query: RuntimeLoginQuery): Promise<EnumerationResult<RuntimeLoginWithUsage>> {
  const body: RuntimeLoginQuery & { includeUsage: boolean } = { ...query, includeUsage: true };
  return enumerateRuntimeLogins(body) as Promise<EnumerationResult<RuntimeLoginWithUsage>>;
}

/** Open the sign-in terminal on the login's host (shared: openRuntimeLoginTerminal), with the active session. */
export function openRuntimeLoginTerminal(session: ServerSession, id: string): Promise<RuntimeLoginTerminalResult> {
  return sessionRequest<RuntimeLoginTerminalResult>(session, 'POST', `/api/v1/runtime-logins/${encodeURIComponent(id)}/open-terminal`, {}, undefined, 60000);
}

function summaryWindow(name: string, minutes: number, used: number | null | undefined, resets: string | null | undefined): UsageWindow | null {
  if (used === null || used === undefined) return null;
  return { name, usedPercent: used, used: null, limit: null, unit: null, windowMinutes: minutes, resetsUtc: resets ?? null, model: null, scope: null } as UsageWindow;
}

/** The row's usage headline from the compact summary (shared: usageSummaryHeadline). Unknown stays unknown. */
export function usageSummaryHeadline(summary: RuntimeLoginUsageSummary | null | undefined, mode?: RuntimeLoginMode): LoginUsageHeadline {
  const apiKey = mode === 'ApiKey';
  if (!summary || (summary.snapshotCount === 0 && !summary.status)) {
    return { fiveHour: null, weekly: null, capturedUtc: null, stale: false, status: null, apiKey };
  }
  return {
    fiveHour: summaryWindow('five_hour', 300, summary.fiveHourUsedPercent, summary.fiveHourResetsUtc),
    weekly: summaryWindow('seven_day', 10080, summary.weeklyUsedPercent, summary.weeklyResetsUtc),
    capturedUtc: summary.observedUtc ?? null,
    stale: !!summary.stale,
    status: summary.status ?? 'Ok',
    apiKey,
  };
}

/** Login selection codes and their shared usageSelection.reason.* keys (translated in every locale). */
const LOGIN_REASON_KEYS: Record<string, string> = {
  LoginMismatch: 'usageSelection.reason.loginMismatch',
  TargetMismatch: 'usageSelection.reason.targetMismatch',
  LoginSignedOut: 'usageSelection.reason.loginSignedOut',
  LoginInactive: 'usageSelection.reason.loginInactive',
  LoginConcurrencyLimit: 'usageSelection.reason.loginConcurrency',
  LoginCooldown: 'usageSelection.reason.loginCooldown',
  ApiKeyLogin: 'usageSelection.reason.apiKeyLogin',
  HarborLacksRuntimeLogins: 'usageSelection.reason.harborLacksLogins',
  LessRemainingAllowance: 'usageSelection.reason.lessRemaining',
  MoreRemainingAllowance: 'usageSelection.reason.moreRemaining',
  UnknownUsageRankedLast: 'usageSelection.reason.unknownRankedLast',
  ApiKeyRankedAfterSubscription: 'usageSelection.reason.apiKeyAfterSubscription',
  MoreApiKeySpend: 'usageSelection.reason.moreApiKeySpend',
  LowerRoutingPreference: 'usageSelection.reason.lowerPreference',
  TieBreak: 'usageSelection.reason.tieBreak',
};

/** Every login reason key this module renders (for the catalog test). */
export const LOGIN_REASON_KEY_LIST: string[] = Object.values(LOGIN_REASON_KEYS);

/** The catalog key of a selection reason code: the shared login keys first, then the shared lib's map. */
export function reasonKey(code?: string | null): string {
  return (code && LOGIN_REASON_KEYS[code]) || selectionReasonKey(code);
}

const LOGINS_TAB = '/captains?tab=logins';

/** Preview advice for the codes the shared lib does not know yet (LoginInactive, HarborLacksRuntimeLogins). */
export function targetBlockAdvice(reasonCode: string | null | undefined): PreviewBlockAdvice {
  if (reasonCode === 'LoginInactive') return { text: LOGIN_REASON_KEYS.LoginInactive, fixLabel: 'Open Logins', fixTo: LOGINS_TAB };
  if (reasonCode === 'HarborLacksRuntimeLogins') return { text: LOGIN_REASON_KEYS.HarborLacksRuntimeLogins, fixLabel: 'Open Harbors', fixTo: '/configuration?tab=harbors' };
  return previewBlockAdvice(reasonCode);
}

/**
 * The runtime login steps that clear a mission's hold: the shared actions plus LoginInactive (reactivate the drained
 * login) and, for HarborLacksRuntimeLogins, binding the captain to another login besides updating the Harbor.
 */
export function blockerLoginActions(blocker: Pick<MissionAssignmentBlocker, 'reason' | 'selectionReasonCode' | 'untilUtc' | 'selectionNextReconsiderUtc'>): LoginBlockerAction[] {
  const actions = [...loginBlockerActions(blocker)];
  const codes = new Set([blocker.reason as string, blocker.selectionReasonCode ?? '']);
  if (codes.has('LoginInactive') && !actions.some((a) => a.code === 'LoginInactive')) {
    actions.push({ code: 'LoginInactive', text: LOGIN_REASON_KEYS.LoginInactive, label: 'Open Logins', path: LOGINS_TAB, untilUtc: null });
  }
  if (codes.has('HarborLacksRuntimeLogins') && !actions.some((a) => a.code === 'HarborLacksRuntimeLogins.bind')) {
    actions.push({ code: 'HarborLacksRuntimeLogins.bind', text: LOGIN_REASON_KEYS.HarborLacksRuntimeLogins, label: 'Open Captains', path: '/captains', untilUtc: null });
  }
  return actions;
}
