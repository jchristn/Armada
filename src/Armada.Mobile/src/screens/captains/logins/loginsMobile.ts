import { enumerateRuntimeLogins } from 'armada-ai-client';
import type { LoginBlockerAction } from '@dashboard/lib/assignmentAdvice';
import { loginBlockerActions } from '@dashboard/lib/assignmentAdvice';
import { previewBlockAdvice } from '@dashboard/lib/captainTargetPreview';
import { LOGIN_SELECTION_CODES, selectionReasonKey, selectionReasons } from '@dashboard/lib/usageSelection';
import type {
  Captain, CaptainSelectionPreview, EnumerationResult, MissionAssignmentBlocker, RuntimeLogin, RuntimeLoginDrainResult, RuntimeLoginQuery,
  RuntimeLoginTerminalResult, RuntimeLoginUsageSummary,
} from 'armada-ai-client/types/models';
import { sessionRequest, type ServerSession } from '../../../api/serverSession';

/*
 * The runtime login helpers the mobile screens use. Everything the shared dashboard code now carries (usage summary,
 * launch host, preview counts, drain fields, reason keys, block advice) comes from it; this module keeps only what
 * is mobile specific: the session-scoped open-terminal call and the extra "bind elsewhere" step for a Harbor that
 * cannot run logins.
 */

export { usageSummaryHeadline } from '@dashboard/lib/runtimeLogins';
export type { RuntimeLoginTerminalResult, RuntimeLoginUsageSummary };

/** A login row read with includeUsage (the shared RuntimeLogin carries `usage`). */
export type RuntimeLoginWithUsage = RuntimeLogin;

/** A captain with its launch host (shared Captain.launchHarborId and launchesOnAdmiral). */
export type CaptainWithLaunchHost = Captain;

/** A target preview with its exact counts (shared CaptainSelectionPreview.candidateCount and eligibleCount). */
export type CaptainSelectionPreviewWithCounts = CaptainSelectionPreview;

/** The full drain response (shared RuntimeLoginDrainResult). */
export type RuntimeLoginDrainOutcome = RuntimeLoginDrainResult;

/** The error code of a 409 from open-terminal when the login's host cannot open terminals. */
export const UNSUPPORTED_ON_HOST_CODE = 'RuntimeLoginUnsupportedOnHost';

/** One page of logins with each row's usage summary (the shared enumerate with includeUsage). */
export function listRuntimeLoginsWithUsage(query: RuntimeLoginQuery): Promise<EnumerationResult<RuntimeLogin>> {
  return enumerateRuntimeLogins({ ...query, includeUsage: true });
}

/** Open the sign-in terminal on the login's host with the active session (the shared client call is not session scoped). */
export function openRuntimeLoginTerminal(session: ServerSession, id: string): Promise<RuntimeLoginTerminalResult> {
  return sessionRequest<RuntimeLoginTerminalResult>(session, 'POST', `/api/v1/runtime-logins/${encodeURIComponent(id)}/open-terminal`, {}, undefined, 60000);
}

/** Every login reason key the mobile screens render (for the catalog test): the shared login selection keys. */
export const LOGIN_REASON_KEY_LIST: string[] = LOGIN_SELECTION_CODES.map((code) => selectionReasons[code]);

/** The catalog key of a selection reason code (shared). */
export const reasonKey = selectionReasonKey;

/** Preview advice for a blocked target (shared). */
export const targetBlockAdvice = previewBlockAdvice;

/**
 * The runtime login steps that clear a mission's hold: the shared actions, plus for HarborLacksRuntimeLogins the
 * mobile's second way out, binding the captain to a login on another host.
 */
export function blockerLoginActions(blocker: Pick<MissionAssignmentBlocker, 'reason' | 'selectionReasonCode' | 'untilUtc' | 'selectionNextReconsiderUtc'>): LoginBlockerAction[] {
  const actions = [...loginBlockerActions(blocker)];
  const codes = new Set([blocker.reason as string, blocker.selectionReasonCode ?? '']);
  if (codes.has('HarborLacksRuntimeLogins') && !actions.some((a) => a.code === 'HarborLacksRuntimeLogins.bind')) {
    actions.push({ code: 'HarborLacksRuntimeLogins.bind', text: selectionReasons.HarborLacksRuntimeLogins, label: 'Open Captains', path: '/captains', untilUtc: null });
  }
  return actions;
}
