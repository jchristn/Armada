import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  checkChatChannel,
  configureClient,
  createChatConnection,
  createChatLink,
  createChatLinkCode,
  deleteChatConnection,
  deleteChatLink,
  enumerateChatConnections,
  enumerateChatLinks,
  enumerateChatPeople,
  enumerateChatPosts,
  getChatConnection,
  getChatLink,
  getChatManifest,
  testChatLink,
  unlinkChatPerson,
  updateChatConnection,
  updateChatLink,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

describe('chat: Slack and Microsoft Teams', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
  });

  const calls: [string, () => Promise<unknown>, string, string, unknown][] = [
    ['lists connections', () => enumerateChatConnections({ maxResults: 5 }, { provider: 'Slack' }), 'POST', 'connections/enumerate', { Provider: 'Slack' }],
    ['reads a connection by name', () => getChatConnection('our slack'), 'GET', 'connections/our slack', null],
    ['connects Slack', () => createChatConnection({ name: 'a', provider: 'Slack', botToken: 'xoxb-1', appToken: 'xapp-1' }), 'POST', 'connections', { Name: 'a', Provider: 'Slack', BotToken: 'xoxb-1', AppToken: 'xapp-1' }],
    ['changes only what is given', () => updateChatConnection('chc_1', { enabled: false, name: undefined }), 'PUT', 'connections/chc_1', { Enabled: false }],
    ['deletes a connection', () => deleteChatConnection('chc_1'), 'DELETE', 'connections/chc_1', null],
    ['checks a channel', () => checkChatChannel('chc_1', 'C1'), 'POST', 'connections/chc_1/check-channel', { ChannelId: 'C1' }],
    ['reads a manifest', () => getChatManifest('Slack'), 'GET', 'manifests/Slack', null],
    ['makes a link code', () => createChatLinkCode('chc_1'), 'POST', 'connections/chc_1/link-code', null],
    ['lists links of an employee', () => enumerateChatLinks(undefined, { employeeId: 'emp_1' }), 'POST', 'links/enumerate', { EmployeeId: 'emp_1' }],
    ['reads a link', () => getChatLink('chl_1'), 'GET', 'links/chl_1', null],
    ['links a channel', () => createChatLink({ connectionId: 'chc_1', channelId: 'C1', kind: 'Office', employee: 'VP' }), 'POST', 'links', { ConnectionId: 'chc_1', ChannelId: 'C1', Kind: 'Office', Employee: 'VP' }],
    ['changes a link', () => updateChatLink('chl_1', { show: 'Full' }), 'PUT', 'links/chl_1', { Show: 'Full' }],
    ['deletes a link', () => deleteChatLink('chl_1'), 'DELETE', 'links/chl_1', null],
    ['tests a link', () => testChatLink('chl_1'), 'POST', 'links/chl_1/test', null],
    ['lists linked accounts', () => enumerateChatPeople(undefined, { connectionId: 'chc_1' }), 'POST', 'people/enumerate', { ConnectionId: 'chc_1' }],
    ['unlinks an account', () => unlinkChatPerson('chp_1'), 'DELETE', 'people/chp_1', null],
    ['lists undelivered posts', () => enumerateChatPosts(undefined, { state: 'Undelivered' }), 'POST', 'posts/enumerate', { State: 'Undelivered' }],
  ];

  it.each(calls)('%s', async (_name, call, method, path, body) => {
    const fetchMock = vi.fn().mockImplementation(async () => new Response('{}', { status: 200, headers: { 'Content-Type': 'application/json' } }));
    vi.stubGlobal('fetch', fetchMock);
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    expect(decodeURIComponent(new URL(url, 'http://localhost').pathname)).toBe(`/api/v1/chat/${path}`);
    expect(init.method).toBe(method);
    if (body) expect(JSON.parse(String(init.body))).toMatchObject(body as object);
  });
});
