import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { configureClient, getExecutiveReadiness, reassignConversationCaptain } from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('moving a waiting reply', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => { vi.unstubAllGlobals(); });

  it.each(['cpt_2', null])('posts the captain, also when it is %s', async (captainId) => {
    const fetchMock = stub({ Id: 'ath_1', CaptainId: captainId });
    expect((await reassignConversationCaptain('ath_1', captainId)).captainId).toBe(captainId);
    const [url, init] = onlyCallArgs(fetchMock);
    expect(String(url)).toContain('/api/v1/conversations/ath_1/captain-reassign');
    expect(init?.method).toBe('POST');
    expect(JSON.parse(String(init?.body))).toEqual({ CaptainId: captainId });
  });

  it('asks for the captains to choose from', async () => {
    const fetchMock = stub({ State: 'Ready', Captains: [{ CaptainId: 'cpt_2', CaptainName: 'Bo', State: 'Busy' }] });
    expect((await getExecutiveReadiness('emp_1', null, { includeCaptains: true })).captains).toEqual([{ captainId: 'cpt_2', captainName: 'Bo', state: 'Busy' }]);
    expect(String(onlyCallArgs(fetchMock)[0])).toMatch(/\/executives\/emp_1\/readiness\?includeCaptains=true$/);
  });
});
