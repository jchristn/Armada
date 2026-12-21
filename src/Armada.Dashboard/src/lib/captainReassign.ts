import type { Captain, CaptainReadiness } from 'armada-ai-client/types/models';
import { canHostExecutive } from './firstAnswer';

// A reply that waits for its captain can be moved to another one. Which waits that helps, and what is offered.

/** Waits that another captain can end. A freeze, host memory and the limits of a tenant or of wakes hold every captain alike. */
const CAPTAIN_WAITS: readonly string[] = [
  'NoCaptains', 'NoIdleCaptain', 'NoEligibleCaptain', 'NoCaptainInAllowedSet', 'CaptainConcurrencyLimit', 'LaunchFailing',
  'RuntimeMissionLimit', 'EndpointMissionLimit', 'EndpointUnavailable',
  'LoginConcurrencyLimit', 'LoginInactive', 'LoginSignedOut', 'AllowanceExhausted', 'HarborLacksRuntimeLogins',
];

/** Whether another captain can end the wait. A full Harbor holds only the captains that run there, unless the conversation itself is tied to it. */
export function otherCaptainHelps(waitReason: string | null | undefined, conversationHarborId?: string | null): boolean {
  if (!waitReason) return false;
  return CAPTAIN_WAITS.includes(waitReason) || (waitReason === 'PlacementWaiting' && !conversationHarborId);
}

/** Captains by their own record, for a server that does not say which can answer. Turns are not counted there. */
export function captainsByState(captains: Captain[]): CaptainReadiness[] {
  const state = (captain: Captain) => (captain.state === 'Idle' ? 'Ready' : captain.state === 'Quarantined' ? 'Paused' : 'Busy');
  return captains
    .filter((captain) => captain.active !== false && canHostExecutive(captain))
    .map((captain) => ({ captainId: captain.id, captainName: captain.name, state: state(captain) }))
    .sort((a, b) => Number(b.state === 'Ready') - Number(a.state === 'Ready'));
}
