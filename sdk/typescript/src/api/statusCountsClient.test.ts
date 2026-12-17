import { afterEach, expect, it, vi } from 'vitest';
import { configureClient, getStatus, getVoyage } from './client.ts';

afterEach(() => { configureClient({ baseUrl: '', headers: null, platform: null }); vi.unstubAllGlobals(); });

function answer(body: unknown) {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(JSON.stringify(body), { status: 200 })));
}

it('keeps mission statuses as written in the counts of a voyage', async () => {
  answer({ Voyage: { Id: 'vyg_1' }, TotalMissions: 2, MissionCountsByStatus: { Complete: 2, LandingFailed: 0 } });
  const progress = await getVoyage('vyg_1');
  expect(progress.missionCountsByStatus).toEqual({ Complete: 2, LandingFailed: 0 });
});

it('keeps mission statuses as written in the counts of the status snapshot', async () => {
  answer({ TotalCaptains: 1, MissionsByStatus: { Pending: 3, LandingFailed: 1 } });
  expect((await getStatus() as unknown as { missionsByStatus: Record<string, number> }).missionsByStatus).toEqual({ Pending: 3, LandingFailed: 1 });
});
