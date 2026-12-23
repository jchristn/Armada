import type { CaptainSelectionCandidateView, CaptainSelectionStrategy, CaptainTargetSource } from 'armada-ai-client/types/models';

export const selectionStrategyKey: Record<CaptainSelectionStrategy, string> = {
  // One set of operator terms on every surface: Lowest usage and Drain one login first (the plan's ML-15.4 terms).
  FirstAvailable: 'First available', MostRemainingAllowance: 'Lowest usage', MostUsedAllowance: 'Drain one login first', Fastest: 'Fastest',
};
export const selectionReasons: Record<string, string> = {
  SelectedForHeadroom: 'usageSelection.reason.selected', SelectedByRouting: 'usageSelection.reason.routed',
  AuthorizedFallback: 'usageSelection.reason.fallback', SufficientHeadroom: 'usageSelection.reason.headroom',
  BelowReserve: 'usageSelection.reason.reserve', AccountQuotaExhausted: 'usageSelection.reason.exhausted', AccountCooldown: 'usageSelection.reason.cooldown',
  UsageIdentityUnknown: 'usageSelection.reason.identity', UsageCaptureDisabled: 'usageSelection.reason.captureDisabled', UsageConfigurationChanged: 'usageSelection.reason.configuration',
  UsageMissing: 'usageSelection.reason.missing', FutureObservation: 'usageSelection.reason.future', UsageStale: 'usageSelection.reason.stale',
  UsageNotAuthoritative: 'usageSelection.reason.authority', UsageUncertainDebt: 'usageSelection.reason.debt', NoApplicableWindows: 'usageSelection.reason.windows',
  UsageEvidenceInvalid: 'usageSelection.reason.invalid', UsageModelUnknown: 'usageSelection.reason.model', UsageScopeUnknown: 'usageSelection.reason.scope',
  AwaitingFreshUsage: 'usageSelection.reason.reset', NoEligibleCaptain: 'usageSelection.reason.eligible', CaptainConcurrencyLimit: 'usageSelection.reason.capacity',
  AtCapacity: 'usageSelection.reason.atCapacity',
  CandidateLimitExceeded: 'usageSelection.reason.limit', SelectionPersistenceUnavailable: 'usageSelection.reason.persistence',
  UsageHostMismatch: 'usageSelection.reason.host', UsageHostUnresolved: 'usageSelection.reason.hostUnknown', MissionScopeUnavailable: 'usageSelection.reason.missionScope',
  MissionNotPending: 'usageSelection.reason.notPending', VesselMissing: 'usageSelection.reason.vessel', VesselMisconfigured: 'usageSelection.reason.vesselConfiguration',
  RequestedCaptainInactive: 'usageSelection.reason.inactive', CaptainInactive: 'usageSelection.reason.inactive', CaptainQuarantined: 'usageSelection.reason.quarantine',
  ReviewAuthorExcluded: 'usageSelection.reason.review', CaptainScopeMismatch: 'usageSelection.reason.ownership', WorkerEnvelopeIncompatible: 'usageSelection.reason.envelope',
  PlacementWaiting: 'usageSelection.reason.placement', LaunchRetryPending: 'usageSelection.reason.retry', VoyageNotRunnable: 'usageSelection.reason.voyage',
  FallbackPermissionRequired: 'usageSelection.reason.fallbackPermission', RoutingPreferenceExcluded: 'usageSelection.reason.routing', AuthorizedReserveException: 'usageSelection.reason.exception',
  // 1.6.0 runtime login and captain target codes: the shared reason text keys every surface renders.
  LoginMismatch: 'usageSelection.reason.loginMismatch',
  TargetMismatch: 'usageSelection.reason.targetMismatch',
  LoginSignedOut: 'usageSelection.reason.loginSignedOut',
  LoginInactive: 'usageSelection.reason.loginInactive',
  NotInAllowedSet: 'usageSelection.reason.allowedSet',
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
  SlowerStageDuration: 'usageSelection.reason.slowerStage',
};

/** Where a target or strategy came from, as English catalog keys. */
export const targetSourceText: Record<CaptainTargetSource, string> = {
  Mission: 'from the mission',
  Voyage: 'from the voyage',
  Stage: 'from the pipeline stage',
  Employee: 'from the employee',
  Server: 'from the server setting',
  Executive: 'from the employee that asked for the work',
};

/** Usage band names as English catalog keys. */
export const selectionBandText: Record<CaptainSelectionCandidateView['band'], string> = {
  Comfortable: 'Comfortable',
  Constrained: 'Constrained',
  Unknown: 'Unknown',
  Blocked: 'Blocked',
};

/** The band beside the login a mission runs as: "Usage unknown" rather than a bare "Unknown" (a host default login has no reading). */
export function runsAsBandText(band: CaptainSelectionCandidateView['band']): string {
  return band === 'Unknown' ? 'Usage unknown' : selectionBandText[band] ?? band;
}

/** Routing buckets with an operator name; any other bucket is shown as its code split into words. */
const routingBucketText: Record<string, string> = {
  RequestedTarget: 'Requested target',
  WorkerEnvelopeTierUp: 'Tier-up',
  RepairCaptain: 'Repair captain',
};

/** Operator text for a routing bucket code: an English catalog key when known, else the code split into words. */
export function routingBucketLabel(code: string | null | undefined): string {
  if (!code) return '';
  return routingBucketText[code] ?? code.replace(/([a-z])([A-Z0-9])/g, '$1 $2');
}

/** Codes added in 1.6.0 for runtime logins and captain targets. */
export const LOGIN_SELECTION_CODES: readonly string[] = ['LoginMismatch', 'TargetMismatch', 'LoginSignedOut', 'LoginInactive', 'LoginConcurrencyLimit', 'LoginCooldown', 'ApiKeyLogin',
  'HarborLacksRuntimeLogins', 'LessRemainingAllowance', 'MoreRemainingAllowance', 'UnknownUsageRankedLast', 'ApiKeyRankedAfterSubscription', 'MoreApiKeySpend', 'LowerRoutingPreference', 'TieBreak',
  'UsageCaptureDisabled'];

/** Every English catalog key the 1.6.0 additions render (for the i18n catalog test). */
export const LOGIN_SELECTION_KEYS: string[] = [
  ...LOGIN_SELECTION_CODES.map((c) => selectionReasons[c]),
  ...Object.values(targetSourceText), ...Object.values(selectionBandText), 'Usage unknown', ...Object.values(routingBucketText),
];
export function selectionReasonKey(code?: string | null): string {
  return code ? selectionReasons[code] ?? 'usageSelection.reason.routing' : 'usageSelection.reason.eligible';
}
export function selectionOutcomeKey(row: CaptainSelectionCandidateView, preview = false): string {
  if (preview && (row.actualSelection || row.hypotheticalSelection)) return 'usageSelection.proposed';
  return row.actualSelection ? 'usageSelection.selected' : row.hypotheticalSelection ? 'usageSelection.proposed'
    : row.band === 'Blocked' ? 'usageSelection.blocked' : row.band === 'Unknown' ? 'usageSelection.unknownState' : 'usageSelection.eligible';
}

/** R17-1.4: a captain whose own mission slots are all in use; its counts and expected free slot explain the wait. */
export function isAtCapacity(row: Pick<CaptainSelectionCandidateView, 'reasonCode'>): boolean {
  return row.reasonCode === 'AtCapacity';
}
