/**
 * Pure logic of the captain target picker's live "will run on" preview (1.6.0): the preview request for a draft,
 * a summary of the preview response (who runs it, on which login, how much allowance is left, the runner-up), and
 * a plain sentence plus a fix link for each reason the work would wait. No React, no network.
 */
import type { Captain, CaptainSelectionPreview, CaptainTargetPreviewRequest, RuntimeLogin } from 'armada-ai-client/types/models';
import { buildCaptainTarget, targetDraftError, type CaptainTargetDraft } from './captainTarget';
import { loginIdentity, runtimeLabel } from './runtimeLogins';

/** How long the picker waits after the last change before asking for a preview. */
export const PREVIEW_DEBOUNCE_MS = 400;

/** The preview request for a draft, or null when there is nothing to preview (an incomplete draft). */
export function buildTargetPreviewRequest(draft: CaptainTargetDraft, options: { employee?: string; vesselId?: string } = {}): CaptainTargetPreviewRequest | null {
  if (targetDraftError(draft)) return null;
  const request: CaptainTargetPreviewRequest = { target: buildCaptainTarget(draft), maxResults: 5 };
  if (options.employee && options.employee !== '*') request.employee = options.employee;
  if (options.vesselId) request.vesselId = options.vesselId;
  return request;
}

/** A blocked preview's explanation: an English catalog key and where the operator fixes it. */
export interface PreviewBlockAdvice {
  text: string;
  fixLabel: string | null;
  fixTo: string | null;
}

/** Plain operator sentences for the reasons a target matches no free captain right now. */
export function previewBlockAdvice(reasonCode: string | null | undefined): PreviewBlockAdvice {
  switch (reasonCode) {
    case 'LoginSignedOut': return { text: 'usageSelection.reason.loginSignedOut', fixLabel: 'Open Logins', fixTo: '/captains?tab=logins' };
    case 'LoginInactive': return { text: 'usageSelection.reason.loginInactive', fixLabel: 'Open Logins', fixTo: '/captains?tab=logins' };
    case 'HarborLacksRuntimeLogins': return { text: 'usageSelection.reason.harborLacksLogins', fixLabel: 'Open Harbors', fixTo: '/configuration?tab=harbors' };
    case 'LoginConcurrencyLimit': return { text: 'The login already runs its maximum number of missions. The work waits for one to finish.', fixLabel: 'Open Logins', fixTo: '/captains?tab=logins' };
    case 'LoginCooldown':
    case 'AccountCooldown': return { text: 'The login is cooling down after a provider limit. The work waits until the cooldown ends.', fixLabel: 'Open Logins', fixTo: '/captains?tab=logins' };
    case 'AccountQuotaExhausted':
    case 'BelowReserve': return { text: 'The matching logins have too little allowance left right now.', fixLabel: 'Open Logins', fixTo: '/captains?tab=logins' };
    case 'LoginMismatch': return { text: 'No captain is bound to this login. Bind a captain to it first.', fixLabel: 'Open Captains', fixTo: '/captains' };
    case 'TargetMismatch':
    case 'NoEligibleCaptain': return { text: 'No captain matches this choice. Add a captain or pick another target.', fixLabel: 'Open Captains', fixTo: '/captains' };
    case 'CaptainConcurrencyLimit': return { text: 'Every matching captain is busy. The work waits for one to be free.', fixLabel: null, fixTo: null };
    default: return { text: 'No matching captain can take the work right now.', fixLabel: 'Open Captains', fixTo: '/captains' };
  }
}

/** What the preview area shows for a response. */
export interface PreviewSummary {
  /** `selected`: a captain would run it now; `blocked`: the work would wait (or fall back). */
  kind: 'selected' | 'blocked';
  captainName: string | null;
  /** The login identity (account email or name), or null for the host default login or an unknown login. */
  loginText: string | null;
  runtime: string | null;
  band: CaptainSelectionPreview['selectedBand'] | null;
  availablePercent: number | null;
  runnerUpName: string | null;
  reasonCode: string;
  /** Captains the target matched and how many could take work now; null from a server before the counts. */
  candidateCount: number | null;
  eligibleCount: number | null;
}

/** Summarize a preview response with names from the lists the picker already loaded. */
export function summarizePreview(preview: CaptainSelectionPreview, captains: Pick<Captain, 'id' | 'name' | 'runtime' | 'loginId' | 'login'>[], logins: Pick<RuntimeLogin, 'id' | 'name' | 'accountEmail'>[]): PreviewSummary {
  const captainId = preview.actualCaptainId || preview.hypotheticalCaptainId || null;
  const rows = preview.candidates?.objects ?? [];
  const captain = captainId ? captains.find((c) => c.id === captainId) : undefined;
  const row = captainId ? rows.find((r) => r.captainId === captainId) : undefined;
  const loginId = preview.selectedLoginId ?? row?.loginId ?? captain?.loginId ?? null;
  const login = loginId ? logins.find((l) => l.id === loginId) : undefined;
  const loginText = login ? loginIdentity(login) : captain?.login ? loginIdentity(captain.login) : null;
  const runnerUpId = preview.runnerUpCaptainId ?? null;
  const runnerUp = runnerUpId ? captains.find((c) => c.id === runnerUpId)?.name ?? rows.find((r) => r.captainId === runnerUpId)?.captainName ?? runnerUpId : null;
  return {
    kind: captainId ? 'selected' : 'blocked',
    captainName: captainId ? captain?.name ?? row?.captainName ?? captainId : null,
    loginText,
    runtime: captain ? runtimeLabel(captain.runtime) : null,
    band: preview.selectedBand ?? row?.band ?? null,
    availablePercent: preview.selectedAvailablePercent ?? row?.availablePercent ?? null,
    runnerUpName: runnerUp,
    reasonCode: preview.reasonCode,
    candidateCount: typeof preview.candidateCount === 'number' ? preview.candidateCount : null,
    eligibleCount: typeof preview.eligibleCount === 'number' ? preview.eligibleCount : null,
  };
}
