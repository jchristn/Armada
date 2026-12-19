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
    assert.deepStrictEqual(connectionPicks([], true).map((p) => p.act), ['setup']);
  });

  it('offers a code without an account, and unlinking with one', () => {
    assert.deepStrictEqual(accountPicks(connection, [], false).map((p) => p.act), ['code']);
    assert.deepStrictEqual(accountPicks(connection, [mine], true).map((p) => p.act), ['unlink', 'dashboard']);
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
    assert.deepStrictEqual(opened, ['/server?tab=chat']);
  });

  it('marks a message written in a channel', () => {
    const message = { id: 'msg_1', conversationId: 'ath_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'Ship it', chatSource: { provider: 'Teams', channelName: 'builds' } } as unknown as ConversationMessage;
    const state = conversationReducer(initialConversation('ath_1'), { type: 'event', event: { type: 'conversation.message', conversationId: 'ath_1', message } });
    assert.strictEqual(buildChatView(state, true, null).messages[0].source, 'Written in Microsoft Teams, #builds');
  });
});
