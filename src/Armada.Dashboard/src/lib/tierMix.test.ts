import { describe, expect, it } from 'vitest';
import type { StageOutcome } from 'armada-ai-client/types/models';
import { catalogKeys, catalogProblems } from '../test/catalogKeys';
import { tierMixOf } from './tierMix';

const outcome = (missionId: string, captainTier: string | null, disposition: string, hour: number) => ({ missionId, captainTier, disposition, endedUtc: `2026-12-18T0${hour}:00:00Z` }) as unknown as StageOutcome;

describe('tier mix', () => {
  it('counts missions and attempts by tier, and keeps the order in which a mission moved', () => {
    const mix = tierMixOf([outcome('m1', 'Standard', 'Completed', 3), outcome('m1', 'Economy', 'TieredUp', 2), outcome('m1', 'Economy', 'Relaunched', 1), outcome('m2', 'Standard', 'Completed', 1), outcome('m3', null, 'Completed', 1)]);
    expect(mix.tiers).toEqual([{ tier: 'Economy', attempts: 2, missions: 1 }, { tier: 'Standard', attempts: 2, missions: 2 }]);
    expect(mix.byMission.get('m1')).toEqual(['Economy', 'Standard']);
    expect([mix.unknown, mix.movedUp]).toEqual([1, 1]);
  });

  it('has every string of the tier mix and of a cancel in every locale', () => {
    const sources = import.meta.glob<string>(['/src/components/voyages/{VoyageTierMix,ContinuingMissionsDialog}.tsx', '/src/pages/{VoyageDetail,Voyages,Reliability}.tsx'], { eager: true, query: '?raw', import: 'default' });
    const keys = catalogKeys(sources);
    expect(keys).toContain('Cancelled, but not everything stopped');
    expect(catalogProblems(keys)).toEqual([]);
  });
});
