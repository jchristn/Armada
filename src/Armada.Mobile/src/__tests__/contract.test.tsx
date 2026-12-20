import { readdirSync, readFileSync } from 'fs';
import { join, relative } from 'path';
import { act, screen, waitFor } from '@testing-library/react-native';
import { Text } from 'react-native';
import * as client from 'armada-ai-client';
import { CONTRACT_VERSION } from 'armada-ai-client/contract';
import { LEGACY_HOME, LEGACY_ROUTES, legacyPathWorks, legacyRouteWorks } from '../contract/legacy/routes';
import { legacyRequest, modernRecord } from '../contract/legacy/records';
import { routeTitle } from '../contract/legacy/LegacyScreen';
import { legacyCategories } from '../contract/legacy/push';
import { answerLegacyProposal, legacyItemWaits } from '../contract/legacy/requests';
import { applyContract, contractMode, contractProblemOf } from '../contract/serverContract';
import { UpdateAppScreen } from '../contract/UpdateAppScreen';
import WorkLayout from '../app/(app)/(work)/_layout';
import { matchRoute } from '../navigation/routeMatch';
import { readItemState } from '../approvals/decisions';
import { parsePushData } from '../push/payload';
import { createPushApi } from '../push/pushApi';
import { PUSH_CATEGORIES, pushCategories } from '../push/types';
import { explorerAuthHeaders } from '../screens/system/ApiExplorerLogic';
import { contractSocketFactory } from '../socket/nativeSocket';
import { createProxySocketFactory } from '../proxy/proxySocket';
import { MissionsHubScreen } from '../screens/operations/MissionsHubScreen';
import { page, renderW4, renderW4Routes, resetW4 } from '../test/w4';

jest.mock('armada-ai-client', () => require('../test/w4Client').autoMockClient());

const api = client as jest.Mocked<typeof client>;
const ONE = { status: 'healthy', version: '1.8.0', contractVersion: '1.0' };

const ROUTES = {
  '(work)/_layout': WorkLayout,
  '(work)/home': () => <Text>Home</Text>,
  '(work)/missions/index': () => <MissionsHubScreen />,
  '(work)/dispatch': () => <Text>Dispatch form</Text>,
};

beforeEach(async () => {
  await resetW4();
  jest.clearAllMocks();
  api.listMissionSummaries.mockResolvedValue(page([]) as never);
  api.listVessels.mockResolvedValue(page([]) as never);
});

describe('what a contract means for the app', () => {
  it('keeps the essentials for 1.x, asks for an update for a later major, and lets the rest through', () => {
    const mode = (health: unknown) => contractMode(contractProblemOf(health) ?? null);
    expect(mode(ONE)).toBe('legacy');
    expect(mode({ status: 'healthy', version: '1.3.0' })).toBe('legacy');
    expect(mode({ status: 'healthy', contractVersion: CONTRACT_VERSION })).toBeNull();
    expect(mode({ status: 'healthy', contractVersion: '2.7' })).toBeNull();
    expect(mode({ status: 'healthy', contractVersion: '3.0' })).toBe('updateApp');
    expect(mode({ status: 'healthy', contractVersion: 'odd' })).toBeNull();
    expect(contractProblemOf({ hello: 'world' })).toBeUndefined();
    expect(contractProblemOf(undefined)).toBeUndefined();
  });

  it('lists only routes that exist, and reads paths the same way', () => {
    expect(legacyRouteWorks('missions/[id]')).toBe(true);
    expect(legacyRouteWorks('dispatch')).toBe(false);
    for (const path of ['/missions', '/missions/msn_1?tab=log', '/voyages/vyg_1', '/inbox?modelAlert=x', LEGACY_HOME, '/notification-center']) expect([path, legacyPathWorks(path)]).toEqual([path, true]);
    for (const path of ['/missions/msn_1/x', '/captains/cpt_1', '/ask/ath_1', '/organization', '/voyages/create/x', '/']) expect([path, legacyPathWorks(path)]).toEqual([path, false]);
    for (const route of LEGACY_ROUTES.filter((name) => name.includes('/'))) expect(matchRoute(`/${route.replace('/index', '').replace('[id]', 'x_1')}`)).not.toBeNull();
  });

  it('gives the records of a 1.x Admiral their 2.0 names', () => {
    expect(modernRecord({ objects: [{ persona: 'Worker', escalationCount: 1, title: 'persona' }], totalRecords: 1 }))
      .toEqual({ objects: [{ employeeName: 'Worker', tierUpCount: 1, title: 'persona' }], totalRecords: 1 });
    expect(modernRecord({ type: 'mission.escalated', data: { missionId: 'msn_1' } })).toEqual({ type: 'mission.tiered_up', data: { missionId: 'msn_1' } });
    expect(modernRecord({ disposition: 'Escalated', escalated: true, escalatedFromModel: 'm' })).toEqual({ disposition: 'TieredUp', tieredUp: true, tieredUpFromModel: 'm' });
    expect(modernRecord({ persona: 'old', employeeName: 'new' })).toEqual({ employeeName: 'new' });
    expect(modernRecord({ type: 'ask.proposal', data: { threadId: 'ath_1' } })).toEqual({ type: 'proposal.changed', data: { conversationId: 'ath_1' } });
    expect(modernRecord({ kind: 'ask_proposal', entityType: 'ask_proposal', threadId: 'ath_1' })).toEqual({ kind: 'proposal', entityType: 'proposal', conversationId: 'ath_1' });
    expect(modernRecord(null)).toBeNull();
  });

  it('asks a 1.x Admiral for pages by number, and reads its page numbers as tokens', () => {
    expect(legacyRequest('/api/v1/missions?maxResults=50&voyageId=vyg_1', undefined).path).toBe('/api/v1/missions?voyageId=vyg_1&pageNumber=1&pageSize=50');
    expect(legacyRequest('/api/v1/missions?maxResults=50&skip=100', undefined).path).toBe('/api/v1/missions?pageNumber=3&pageSize=50');
    expect(legacyRequest('/api/v1/missions?maxResults=50&continuationToken=2', undefined).path).toBe('/api/v1/missions?pageNumber=2&pageSize=50');
    expect(legacyRequest('/api/v1/x/enumerate', { Status: 'Failed', MaxResults: 10, ContinuationToken: '4' }).body).toEqual({ Status: 'Failed', PageNumber: 4, PageSize: 10 });
    expect(legacyRequest('/api/v1/conversations/ath_1/proposals/aap_1/approve', {}).path).toBe('/api/v1/ask/threads/ath_1/proposals/aap_1/approve');
    expect(legacyRequest('/api/v1/conversations/ath_1/proposals/aap_1/deny', {}).path).toBe('/api/v1/ask/threads/ath_1/proposals/aap_1/reject');
    expect(legacyRequest('/api/v1/missions/msn_1', { title: 't' })).toEqual({ path: '/api/v1/missions/msn_1', body: { title: 't' } });
    expect(modernRecord({ objects: [], pageNumber: 1, totalPages: 3 })).toMatchObject({ continuationToken: '2' });
    expect(modernRecord({ objects: [], pageNumber: 3, totalPages: 3 })).not.toHaveProperty('continuationToken');
  });
});

describe('against an Admiral on 1.x', () => {
  it('shows missions under a banner, without the tabs that need 2.0', async () => {
    api.getHealth.mockResolvedValue(ONE);
    await renderW4Routes(ROUTES, '/missions');
    expect(await screen.findByTestId('legacy-admiral-banner')).toHaveTextContent(/This server runs Armada 1\.8\.0/);
    expect(screen.getByTestId('missions-hub')).toBeTruthy();
    expect(screen.getByText('Voyages')).toBeTruthy();
    expect(screen.queryByText('Merge Queue')).toBeNull();
  });

  it('says that another screen needs a 2.0 Admiral', async () => {
    api.getHealth.mockResolvedValue(ONE);
    await renderW4Routes(ROUTES, '/dispatch');
    expect(await screen.findByText('This screen needs a 2.0 Admiral')).toBeTruthy();
    expect(screen.queryByText('Dispatch form')).toBeNull();
  });

  it('names the page in the header and opens the Work tab on the missions', async () => {
    expect(routeTitle('captains/[id]')).toBe('Captains');
    expect(routeTitle('organization')).toBe('Organization');
    expect(routeTitle('something-new')).toBe('Armada');
    api.getHealth.mockResolvedValue(ONE);
    await renderW4Routes(ROUTES, '/home');
    expect(await screen.findByTestId('missions-hub')).toBeTruthy();
  });

  it('a 2.0 Admiral shows every screen as it is', async () => {
    api.getHealth.mockResolvedValue({ status: 'healthy', version: '2.0.0', contractVersion: CONTRACT_VERSION });
    await renderW4Routes(ROUTES, '/dispatch');
    expect(await screen.findByText('Dispatch form')).toBeTruthy();
    expect(screen.queryByTestId('legacy-admiral-banner')).toBeNull();
  });
});

describe('where the bridge to 1.x ends', () => {
  it('only the files it lists use it', () => {
    const src = join(__dirname, '..');
    const files = readdirSync(src, { recursive: true, withFileTypes: true })
      .filter((entry) => entry.isFile() && /\.tsx?$/.test(entry.name))
      .map((entry) => relative(src, join(entry.parentPath, entry.name)))
      .filter((file) => !file.startsWith('__tests__') && !file.startsWith(join('contract', 'legacy')));
    const users = files.filter((file) => /(\.\/|contract\/)legacy\//.test(readFileSync(join(src, file), 'utf8'))).sort();
    const listed = readFileSync(join(src, 'contract/legacy/server.ts'), 'utf8').match(/^ \* {3}\S+\.tsx?$/gm)!.map((line) => line.slice(5)).sort();
    expect(users).toEqual(listed);
  });
});

describe('requests of a 1.x Admiral', () => {
  it('are answered in their conversation, without a reason', async () => {
    api.denyProposal.mockResolvedValue({ id: 'aap_1' } as never);
    await answerLegacyProposal('ath_1', 'aap_1', false);
    expect(api.denyProposal).toHaveBeenCalledWith('ath_1', 'aap_1');
    expect(api.answerInboxItem).not.toHaveBeenCalled();
  });

  it('still wait while they are listed, and nothing is said about them while the Admiral is away', async () => {
    api.getInbox.mockResolvedValue([{ kind: 'proposal', entityId: 'aap_1' }] as never);
    expect(await legacyItemWaits('proposal', 'aap_1')).toBe(true);
    expect(await legacyItemWaits('proposal', 'aap_2')).toBe(false);
    api.getInbox.mockRejectedValue(new Error('offline'));
    await expect(legacyItemWaits('proposal', 'aap_1')).rejects.toThrow('offline');
  });

  it('an unanswered decision is checked in that list and not by a route 1.x does not have', async () => {
    applyContract(contractProblemOf(ONE)!);
    api.getInbox.mockResolvedValue([{ kind: 'proposal', entityId: 'aap_1' }] as never);
    expect(await readItemState('proposal', 'aap_1')).toEqual({ waiting: true });
    expect(api.getInboxItem).not.toHaveBeenCalled();
    applyContract(null);
  });
});

describe('against an Admiral of a later major', () => {
  it('asks to update the app and keeps the other servers in reach', async () => {
    api.getHealth.mockResolvedValue({ status: 'healthy', version: '3.1.0', contractVersion: '3.0' });
    const h = await renderW4(<UpdateAppScreen />);
    await waitFor(() => expect(contractMode(h.auth().contract)).toBe('updateApp'));
    expect(screen.getByText('Update this app')).toBeTruthy();
    expect(screen.getByText(/This server runs Armada 3\.1\.0/)).toBeTruthy();
    api.getHealth.mockResolvedValue({ status: 'healthy', contractVersion: CONTRACT_VERSION });
    await act(async () => { await h.auth().retry(); });
    expect(h.auth().contract).toBeNull();
  });
});

describe('the contract header', () => {
  const calls: unknown[][] = [];
  class FakeWebSocket {
    onopen = null; onmessage = null; onclose = null; onerror = null; readyState = 0;
    constructor(...args: unknown[]) { calls.push(args); }
    send() { /* unused */ }
    close() { /* unused */ }
  }
  const header = { 'X-Armada-Contract': CONTRACT_VERSION };
  const original = globalThis.WebSocket;
  beforeEach(() => { calls.length = 0; (globalThis as { WebSocket: unknown }).WebSocket = FakeWebSocket; });
  afterEach(() => { globalThis.WebSocket = original; });

  it('is on the upgrade of the socket, directly and through the proxy in both modes', () => {
    contractSocketFactory('ws://h:1/ws');
    expect(calls[0]).toEqual(['ws://h:1/ws', null, { headers: header }]);
    createProxySocketFactory({ proxyToken: () => 'tok' }).factory('wss://p/ws');
    expect(calls[1][2]).toEqual({ headers: header });
    createProxySocketFactory({ proxyToken: () => 'tok', initialMode: 'header' }).factory('wss://p/ws');
    expect(calls[2][2]).toEqual({ headers: { ...header, 'X-Armada-Proxy-Session': 'tok' } });
  });

  it('is on the requests of the API explorer, whatever the host headers say', () => {
    expect(explorerAuthHeaders('tok', { 'X-Armada-Contract': '1.0' })).toEqual({ ...header, 'X-Token': 'tok' });
  });
});

describe('pushes of a 1.x Admiral', () => {
  it('are asked for only in the categories it has', () => {
    // PushCategoryEnum of v1.7.0.
    expect(legacyCategories(PUSH_CATEGORIES).sort()).toEqual(['AskProposal', 'CaptainStalled', 'CliPermission', 'DeploymentApproval', 'LandingFailed', 'MissionEscalated', 'MissionFailed', 'MissionReview', 'ModelAlert', 'RecoveryExhausted', 'RuntimeLogin', 'VoyageFinished']);
  });

  it('are read under the new names', () => {
    expect(parsePushData({ kind: 'escalated', url: '/missions/msn_1', category: 'MissionEscalated' })).toEqual(expect.objectContaining({ kind: 'tiered_up', category: 'MissionTieredUp', path: '/missions/msn_1' }));
    expect(pushCategories(['MissionEscalated', 'ModelAlert', 'Nope', 3])).toEqual(['MissionTieredUp', 'ModelAlert']);
  });

  it('are asked for by the old name once the new one is refused', async () => {
    const sent: unknown[] = [];
    const fetchImpl = jest.fn(async (_url: string, init: { body?: string }) => {
      const { Categories } = JSON.parse(init.body ?? '{}') as { Categories: string[] };
      sent.push(Categories);
      const refused = Categories.includes('MissionTieredUp');
      return { ok: !refused, status: refused ? 400 : 200, text: async () => (refused ? '{"Message":"unknown category"}' : JSON.stringify({ Id: 'pdv_1', Categories })) };
    });
    await createPushApi(fetchImpl).updateCategories({ baseUrl: 'http://h', token: 't', headers: null }, 'pdv_1', ['MissionTieredUp', 'ModelAlert', 'Brief']);
    expect(sent).toEqual([['MissionTieredUp', 'ModelAlert', 'Brief'], ['MissionEscalated', 'ModelAlert']]);
  });
});
