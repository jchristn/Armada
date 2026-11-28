import type { CaptainSelectionCandidateView, CaptainSelectionStrategy, CaptainTargetSource } from '../types/models';

export const selectionStrategyKey: Record<CaptainSelectionStrategy, string> = {
  FirstAvailable: 'usageSelection.firstAvailable', MostRemainingAllowance: 'usageSelection.mostRemaining', MostUsedAllowance: 'usageSelection.mostUsed',
};
export const selectionReasons: Record<string, string> = {
  SelectedForHeadroom: 'usageSelection.reason.selected', SelectedByRouting: 'usageSelection.reason.routed',
  AuthorizedFallback: 'usageSelection.reason.fallback', SufficientHeadroom: 'usageSelection.reason.headroom',
  BelowReserve: 'usageSelection.reason.reserve', AccountQuotaExhausted: 'usageSelection.reason.exhausted', AccountCooldown: 'usageSelection.reason.cooldown',
  UsageIdentityUnknown: 'usageSelection.reason.identity', UsageConfigurationChanged: 'usageSelection.reason.configuration',
  UsageMissing: 'usageSelection.reason.missing', FutureObservation: 'usageSelection.reason.future', UsageStale: 'usageSelection.reason.stale',
  UsageNotAuthoritative: 'usageSelection.reason.authority', UsageUncertainDebt: 'usageSelection.reason.debt', NoApplicableWindows: 'usageSelection.reason.windows',
  UsageEvidenceInvalid: 'usageSelection.reason.invalid', UsageModelUnknown: 'usageSelection.reason.model', UsageScopeUnknown: 'usageSelection.reason.scope',
  AwaitingFreshUsage: 'usageSelection.reason.reset', NoEligibleCaptain: 'usageSelection.reason.eligible', CaptainConcurrencyLimit: 'usageSelection.reason.capacity',
  CandidateLimitExceeded: 'usageSelection.reason.limit', SelectionPersistenceUnavailable: 'usageSelection.reason.persistence',
  UsageHostMismatch: 'usageSelection.reason.host', UsageHostUnresolved: 'usageSelection.reason.hostUnknown', MissionScopeUnavailable: 'usageSelection.reason.missionScope',
  MissionNotPending: 'usageSelection.reason.notPending', VesselMissing: 'usageSelection.reason.vessel', VesselMisconfigured: 'usageSelection.reason.vesselConfiguration',
  RequestedCaptainInactive: 'usageSelection.reason.inactive', CaptainInactive: 'usageSelection.reason.inactive', CaptainQuarantined: 'usageSelection.reason.quarantine',
  ReviewAuthorExcluded: 'usageSelection.reason.review', CaptainScopeMismatch: 'usageSelection.reason.ownership', WorkerEnvelopeIncompatible: 'usageSelection.reason.envelope',
  PlacementWaiting: 'usageSelection.reason.placement', LaunchRetryPending: 'usageSelection.reason.retry', VoyageNotRunnable: 'usageSelection.reason.voyage',
  FallbackPermissionRequired: 'usageSelection.reason.fallbackPermission', RoutingPreferenceExcluded: 'usageSelection.reason.routing', AuthorizedReserveException: 'usageSelection.reason.exception',
  // 1.6.0 runtime login and captain target codes (plain English catalog keys).
  LoginMismatch: 'This captain is not bound to the login the target names.',
  TargetMismatch: 'This captain is not the captain, runtime or model the target names.',
  LoginSignedOut: 'This captain\'s login is signed out, expired, unreachable or drained.',
  LoginConcurrencyLimit: 'This captain\'s login is already running its maximum number of missions.',
  LoginCooldown: 'This captain\'s login is cooling down after a provider limit.',
  ApiKeyLogin: 'This captain\'s login uses an API key, so it has no plan limits to compare.',
  LessRemainingAllowance: 'Another login has more allowance left.',
  MoreRemainingAllowance: 'This login has more allowance left than the others.',
  UnknownUsageRankedLast: 'Ranked after logins with known usage because this login has not reported usage.',
  ApiKeyRankedAfterSubscription: 'Ranked after subscription logins with known allowance because it uses an API key.',
  MoreApiKeySpend: 'This API key login spent more tokens in the recent window.',
  LowerRoutingPreference: 'A captain earlier in the routing order was preferred.',
  TieBreak: 'Tied on allowance; chosen by fewer active missions, then outcome score.',
};

/** Where a target or strategy came from, as English catalog keys. */
export const targetSourceText: Record<CaptainTargetSource, string> = {
  Mission: 'from the mission',
  Voyage: 'from the voyage',
  Stage: 'from the pipeline stage',
  Persona: 'from the persona',
  Server: 'from the server setting',
};

/** Usage band names as English catalog keys. */
export const selectionBandText: Record<CaptainSelectionCandidateView['band'], string> = {
  Comfortable: 'Comfortable',
  Constrained: 'Constrained',
  Unknown: 'Unknown',
  Blocked: 'Blocked',
};

/** Routing buckets with an operator name; any other bucket is shown as its code split into words. */
const routingBucketText: Record<string, string> = {
  RequestedTarget: 'Requested target',
  WorkerEnvelopeEscalation: 'Escalation',
  RepairCaptain: 'Repair captain',
};

/** Operator text for a routing bucket code: an English catalog key when known, else the code split into words. */
export function routingBucketLabel(code: string | null | undefined): string {
  if (!code) return '';
  return routingBucketText[code] ?? code.replace(/([a-z])([A-Z])/g, '$1 $2');
}

/** Codes added in 1.6.0 for runtime logins and captain targets. */
export const LOGIN_SELECTION_CODES: readonly string[] = ['LoginMismatch', 'TargetMismatch', 'LoginSignedOut', 'LoginConcurrencyLimit', 'LoginCooldown', 'ApiKeyLogin',
  'LessRemainingAllowance', 'MoreRemainingAllowance', 'UnknownUsageRankedLast', 'ApiKeyRankedAfterSubscription', 'MoreApiKeySpend', 'LowerRoutingPreference', 'TieBreak'];

/** Every English catalog key the 1.6.0 additions render (for the i18n catalog test). */
export const LOGIN_SELECTION_KEYS: string[] = [
  ...LOGIN_SELECTION_CODES.map((c) => selectionReasons[c]),
  ...Object.values(targetSourceText), ...Object.values(selectionBandText), ...Object.values(routingBucketText),
];
export function selectionReasonKey(code?: string | null): string {
  return code ? selectionReasons[code] ?? 'usageSelection.reason.routing' : 'usageSelection.reason.eligible';
}
export function selectionOutcomeKey(row: CaptainSelectionCandidateView, preview = false): string {
  if (preview && (row.actualSelection || row.hypotheticalSelection)) return 'usageSelection.proposed';
  return row.actualSelection ? 'usageSelection.selected' : row.hypotheticalSelection ? 'usageSelection.proposed'
    : row.band === 'Blocked' ? 'usageSelection.blocked' : row.band === 'Unknown' ? 'usageSelection.unknownState' : 'usageSelection.eligible';
}
