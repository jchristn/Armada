import type { CaptainTier, StageOutcome } from 'armada-ai-client/types/models';

/** Which capability tiers did some work, read from its stage outcomes. No React and no DOM. */

export const CAPTAIN_TIERS: readonly CaptainTier[] = ['Economy', 'Standard', 'Premium'];

export interface TierCount { tier: CaptainTier; attempts: number; missions: number }

export interface TierMix {
  /** The tiers that ran something, the lowest first. */
  tiers: TierCount[];
  /** Attempts whose captain had no recorded tier. */
  unknown: number;
  /** Attempts that ended in a move to a higher tier. */
  movedUp: number;
  /** The tiers of each mission in the order they ran, each named once in a row. */
  byMission: Map<string, CaptainTier[]>;
}

export function tierMixOf(outcomes: readonly Pick<StageOutcome, 'missionId' | 'captainTier' | 'disposition' | 'endedUtc'>[]): TierMix {
  const byMission = new Map<string, CaptainTier[]>();
  const missions = new Map<CaptainTier, Set<string>>();
  const attempts = new Map<CaptainTier, number>();
  let unknown = 0;
  let movedUp = 0;
  for (const outcome of [...outcomes].sort((a, b) => Date.parse(a.endedUtc) - Date.parse(b.endedUtc))) {
    if (outcome.disposition === 'TieredUp') movedUp++;
    const tier = outcome.captainTier;
    if (!tier) { unknown++; continue; }
    attempts.set(tier, (attempts.get(tier) ?? 0) + 1);
    missions.set(tier, (missions.get(tier) ?? new Set()).add(outcome.missionId));
    const path = byMission.get(outcome.missionId) ?? [];
    if (path[path.length - 1] !== tier) path.push(tier);
    byMission.set(outcome.missionId, path);
  }
  return { tiers: CAPTAIN_TIERS.filter((tier) => attempts.has(tier)).map((tier) => ({ tier, attempts: attempts.get(tier)!, missions: missions.get(tier)!.size })), unknown, movedUp, byMission };
}
