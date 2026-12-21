import * as assert from 'assert';
import { describe, it } from 'node:test';
import type { ChatConnection, ChatPerson, ConversationMessage } from 'armada-ai-client/types/models';
import { conversationReducer, initialConversation } from '@dashboard/lib/askConversation';
import { buildChatView } from '../../src/surfaces/ask/askViewModel';
import { accountPicks, connectionPicks, registerChatAccounts } from '../../src/surfaces/chat/chatAccounts';
import { MockFetch, page, useMock } from '../fakes/fetch';
import { fake } from '../fakes/vscode';

const connection = { id: 'chc_1', name: 'acme', provider: 'Slack', enabled: true, state: 'Failed', lastErrorCode: 'invalid_auth', lastError: 'Slack refused the token.' } as ChatConnection;
const mine = { id: 'chp_1', connectionId: 'chc_1', accountId: 'U1', accountName: 'dana', userId: 'usr_1' } as ChatPerson;

describe('Slack and Teams', () => {
  it('lists each connection with its state, and setup only for an admin', () => {
    const picks = connectionPicks([connection], false);
    assert.deepStrictEqual(picks.map((p) => [p.label, p.description, p.detail]), [['acme', 'Slack · Needs you to act', 'Slack refused the token.']]);
    const limited = { ...connection, state: 'Connected', lastError: null, lastErrorCode: null, missingPermissions: [{ permission: 'users:read', effect: 'People appear by their id.' }] } as ChatConnection;
    assert.strictEqual(connectionPicks([limited], true)[0].detail, 'The app was not allowed everything.');
    assert.deepStrictEqual(accountPicks(limited, [mine], true).map((p) => [p.label, p.detail])[0], ['$(warning) users:read', 'People appear by their id.']);
    assert.deepStrictEqual(connectionPicks([], true).map((p) => p.act), ['setup']);
  });

  it('offers a code without an account, and unlinking with one', () => {
    assert.deepStrictEqual(accountPicks({ ...connection, state: 'Connected' } as ChatConnection, [], false).map((p) => p.act), ['code']);
    assert.deepStrictEqual(accountPicks(connection, [], false), []);
    assert.deepStrictEqual(accountPicks(connection, [mine], true).map((p) => p.act), ['dashboard', 'unlink']);
    assert.deepStrictEqual(accountPicks(connection, [mine], false, [{ id: 'chl_1', channel: '#builds', purpose: 'Follow the team of Ava' }]).map((p) => [p.label, p.description, p.act]).slice(0, 2), [['Channels', '', 'heading'], ['#builds', 'Follow the team of Ava', 'dashboard']]);
  });

  it('opens the dashboard for the setup', async () => {
    const mock = new MockFetch();
    useMock(mock);
    mock.on('GET', '/api/v1/whoami', { json: { User: { Id: 'usr_1', IsAdmin: true } } });
    mock.on('POST', '/api/v1/chat/connections/enumerate', { json: page([]) });
    fake.reset();
    const opened: string[] = [];
    const command = registerChatAccounts(async (route) => { opened.push(route); return true; });
    fake.quickPick = [(items: never[]) => items[0]];
    await fake.registered.get('armada.chat.accounts')!();
    command.dispose();
    assert.deepStrictEqual(fake.messages, []);
    assert.deepStrictEqual(opened, ['/server?tab=integrations&part=chat']);
  });

  it('marks a message written in a channel', () => {
    const message = { id: 'msg_1', conversationId: 'ath_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'Ship it', chatSource: { provider: 'Teams', channelName: 'builds' } } as unknown as ConversationMessage;
    const state = conversationReducer(initialConversation('ath_1'), { type: 'event', event: { type: 'conversation.message', conversationId: 'ath_1', message } });
    assert.strictEqual(buildChatView(state, true, null).messages[0].source, 'Written in Microsoft Teams, #builds');
  });
});
