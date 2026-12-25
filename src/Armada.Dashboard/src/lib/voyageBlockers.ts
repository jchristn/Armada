import type { Translate } from './deploymentApprovalLabel';
import { serverWords } from './serverWords';
import type { VoyageBlocker, VoyageBlockerAction, VoyageBlockerActionKind, VoyageBlockerReason, VoyageBlockerReport } from 'armada-ai-client/types/models';

/** English labels (translation keys) per blocker reason; the TUI uses the same strings. */
export const BLOCKER_REASON_LABEL: Record<VoyageBlockerReason, string> = {
  WaitingForCapacity: 'Waiting for capacity',
  Frozen: 'Frozen',
  WaitingOnDependency: 'Waiting on another stage',
  HeldForReview: 'Held for review',
  WaitingForApproval: 'Waiting for approval',
  AwaitingAnswer: 'Waiting for an answer',
  AwaitingAmendment: 'Waiting for a plan change',
  AwaitingLanding: 'Awaiting landing',
  LandingInProgress: 'Landing in progress',
  LandingFailed: 'Landing failed',
  BackingOff: 'Backing off',
  OverBudget: 'Over budget',
  PausedForPerson: 'Needs a person',
  RecoveryPending: 'Recovery pending',
  NoEligibleCaptain: 'No eligible captain',
  Unknown: 'Unknown',
};

/** English labels (translation keys) per suggested action. */
export const BLOCKER_ACTION_LABEL: Record<VoyageBlockerActionKind, string> = {
  RetryLanding: 'Retry landing',
  ReleaseHold: 'Release hold',
  ExtendBudget: 'Extend budget',
  ChooseCaptain: 'Choose captain',
  RestartStage: 'Restart stage',
  EditVessel: 'Change parallel voyages',
};

/** The dashboard path of the vessel an EditVessel action names (its path is PUT /api/v1/vessels/{id}); null for any other. */
export function blockerVesselPath(action: Pick<VoyageBlockerAction, 'kind' | 'path'>, editForm = true): string | null {
  if (action.kind !== 'EditVessel') return null;
  const id = action.path.split('/').pop();
  return id ? `/vessels/${encodeURIComponent(id)}${editForm ? '?edit=1' : ''}` : null;
}

/** Why a stage waits, in the reader's language. Text that Armada stored, such as an error, is quoted as it was written. */
export function blockerSummary(t: Translate, blocker: Pick<VoyageBlocker, 'summary' | 'summaryKey' | 'summaryParams'>): string {
  return serverWords(t, { key: blocker.summaryKey, params: blocker.summaryParams }, blocker.summary);
}

/** Reasons that wait for a person rather than clearing by themselves. */
export function blockerNeedsPerson(reason: VoyageBlockerReason): boolean {
  return reason === 'Frozen' || reason === 'LandingFailed' || reason === 'OverBudget' || reason === 'PausedForPerson'
    || reason === 'NoEligibleCaptain' || reason === 'HeldForReview' || reason === 'WaitingForApproval' || reason === 'AwaitingAnswer';
}

/** The tag class for a reason chip. */
export function blockerTagClass(reason: VoyageBlockerReason): string {
  if (reason === 'LandingFailed' || reason === 'NoEligibleCaptain' || reason === 'PausedForPerson' || reason === 'OverBudget') return 'tag failed';
  if (reason === 'Frozen' || reason === 'HeldForReview' || reason === 'WaitingForApproval' || reason === 'AwaitingAnswer' || reason === 'AwaitingAmendment' || reason === 'BackingOff' || reason === 'RecoveryPending') return 'tag review';
  if (reason === 'LandingInProgress') return 'tag working';
  return 'tag pending';
}

/** Each stage's blocker by mission ID. */
export function blockersByMission(report: VoyageBlockerReport | null | undefined): Map<string, VoyageBlocker> {
  const map = new Map<string, VoyageBlocker>();
  for (const b of report?.blockers ?? []) if (b.missionId) map.set(b.missionId, b);
  return map;
}

/** A stage budget the person may enter: whole minutes from 1 to 1440 above the time already run. */
export function parseBudgetMinutes(text: string): number | null {
  const trimmed = text.trim();
  if (!/^\d+$/.test(trimmed)) return null;
  const value = Number(trimmed);
  return value >= 1 && value <= 1440 ? value : null;
}
