import { describe, expect, it } from 'vitest';
import type { ChatConnection, ChatLink, ChatPost } from 'armada-ai-client/types/models';
import { translateTemplate } from '../i18n/runtime';
import { chatChannelId, chatChannelName, chatChannelProblem, chatConnectionBody, chatConnectionForm, chatConnectionReady, chatFeedThreads, chatFieldProblem, chatFreeName, chatHasWorked, CHAT_ANSWER_CHOICES, CHAT_ANSWER_TEXT, chatLinkBody, chatLinkForm, chatLinkProblem, chatPostBadge, chatPurposeText, chatRemedy, chatSettingsText, chatSourceText, chatStateBadge } from './chat';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
const connection = (over: Partial<ChatConnection> = {}) => ({ provider: 'Slack', delivery: 'Socket', enabled: true, state: 'Connected', lastErrorCode: null, lastEventUtc: null, ...over }) as ChatConnection;
const failed = (lastErrorCode: string, over: Partial<ChatConnection> = {}) => connection({ state: 'Failed', lastErrorCode, ...over });

describe('the credentials of a chat connection', () => {
  it('catches a token in the wrong field by its start', () => {
    expect(chatFieldProblem('appToken', 'xoxb-1')).toMatch(/This is the bot token/);
    expect(chatFieldProblem('botToken', 'xapp-1')).toMatch(/This is the app-level token/);
    expect(chatFieldProblem('botToken', 'xoxp-1')).toMatch(/of a person/);
    expect(chatFieldProblem('clientSecret', '11111111-2222-3333-4444-555555555555')).toMatch(/This is the ID of the secret/);
    expect([chatFieldProblem('botToken', ' xoxb-1 '), chatFieldProblem('appToken', ''), chatFieldProblem('appId', '11111111-2222-3333-4444-555555555555')]).toEqual([null, null, null]);
  });

  it('needs both tokens for a new connection, and keeps the stored ones on a change', () => {
    const form = chatConnectionForm('Slack');
    expect(chatConnectionReady(form)).toBe(false);
    expect(chatConnectionReady({ ...form, botToken: 'xoxb-1', appToken: 'xapp-1' })).toBe(true);
    expect(chatConnectionReady(form, true)).toBe(true);
    expect(chatConnectionBody({ ...form, botToken: 'xoxb-2' }, true)).toEqual({ name: 'Slack', botToken: 'xoxb-2', appToken: undefined });
  });
});

describe('the state of a chat connection', () => {
  it('is red only when a person has to act, and names the way out', () => {
    expect([chatStateBadge(failed('invalid_auth')).tone, chatRemedy(failed('invalid_auth'))]).toEqual(['failed', 'credentials']);
    expect(chatRemedy(failed('invalid_client', { provider: 'Teams' }))).toBe('credentials');
    expect([chatStateBadge(failed('unreachable')).tone, chatRemedy(failed('unreachable'))]).toEqual(['warning', null]);
    expect(chatRemedy(failed('missing_scope'))).toBe('app');
    expect(chatRemedy(failed('socket_mode_disabled', { provider: 'Teams' }))).toBe('https');
    expect(chatRemedy(failed('address_refused'))).toBe('address');
    expect([chatStateBadge(connection({ enabled: false })).text, chatRemedy(connection({ enabled: false }))]).toEqual(['Off', 'turn-on']);
  });

  it('does not call Teams over https connected before Microsoft has called', () => {
    const teams = connection({ provider: 'Teams', delivery: 'Https' });
    expect(chatStateBadge(teams).text).toBe('Waiting for Microsoft');
    expect(chatStateBadge({ ...teams, lastEventUtc: '2026-12-19T10:00:00Z' }).text).toBe('Connected');
    expect(chatStateBadge({ ...teams, delivery: 'Socket' }).text).toBe('Connected');
  });
});

describe('a linked channel', () => {
  it('reads the channel from the link that people copy', () => {
    expect(chatChannelId('Slack', 'https://acme.slack.com/archives/C0123ABCD/p1700000000')).toBe('C0123ABCD');
    expect(chatChannelId('Slack', 'https://app.slack.com/client/T01/G0123ABCD')).toBe('G0123ABCD');
    expect(chatChannelId('Teams', 'https://teams.microsoft.com/l/channel/19%3Aabc%40thread.tacv2/General?groupId=1')).toBe('19:abc@thread.tacv2');
    expect(chatChannelId('Slack', ' #Builds ')).toBe('#builds');
    expect(chatChannelProblem('Slack', 'builds')).toMatch(/Write its name with #/);
    expect(chatChannelProblem('Teams', 'https://example.com/%')).toMatch(/No channel found/);
  });

  it('says what is missing, and sends only what belongs to the kind', () => {
    const form = { ...chatLinkForm(undefined, { connectionId: 'chc_1' }), channel: 'C0123ABCD' };
    expect(chatLinkProblem(form, 'Slack')).toBe('Choose an executive.');
    expect(chatLinkProblem({ ...form, kind: 'Lineage' }, 'Slack')).toBe('Choose a piece of work.');
    expect(chatLinkProblem({ ...form, employeeId: 'emp_1', posters: 'NamedPeople' }, 'Slack')).toBe('Choose who may write.');
    expect(chatLinkProblem({ ...form, kind: 'NeedsYou' }, 'Slack')).toBeNull();
    expect(chatLinkBody({ ...form, kind: 'NeedsYou', employeeId: 'emp_1' }, 'Slack')).toEqual({ connectionId: 'chc_1', channelId: 'C0123ABCD', kind: 'NeedsYou', listen: 'Mentions', show: 'Summaries', posters: 'LinkedPeople', hasOutsidePeople: false, answerKinds: [] });
    expect(chatLinkBody({ ...form, direct: true, employeeId: 'emp_1' }, 'Slack').channelId).toBe('direct');
  });

  it('lets an office that reads everything be woken by people who have not linked an account, and no other kind', () => {
    const form = { ...chatLinkForm(undefined, { connectionId: 'chc_1' }), channel: 'C0123ABCD', employeeId: 'emp_1', listen: 'Everything' as const, outsidersMayWake: true };
    expect(chatLinkBody(form, 'Slack')).toMatchObject({ kind: 'Office', listen: 'Everything', outsidersMayWake: true });
    expect(chatLinkBody({ ...form, direct: true }, 'Slack')).not.toHaveProperty('outsidersMayWake');
    expect(chatLinkBody({ ...form, kind: 'NeedsYou' }, 'Slack')).not.toHaveProperty('outsidersMayWake');
    expect(chatLinkForm({ ...form, id: 'chl_1', channelId: 'C1', outsidersMayWake: true } as unknown as ChatLink).outsidersMayWake).toBe(true);
  });

  it('lets a NeedsYou link name the kinds that can be answered in chat, and no other kind', () => {
    const form = { ...chatLinkForm(undefined, { connectionId: 'chc_1', kind: 'NeedsYou' }), channel: 'C0123ABCD', answerKinds: ['failed', 'review'] };
    expect(chatLinkBody(form, 'Slack')).toMatchObject({ kind: 'NeedsYou', answerKinds: ['failed', 'review'] });
    expect(chatLinkBody({ ...form, kind: 'Office', employeeId: 'emp_1' }, 'Slack')).not.toHaveProperty('answerKinds');
    expect(chatLinkForm({ id: 'chl_1', channelId: 'C1', kind: 'NeedsYou', answerKinds: ['failed'] } as unknown as ChatLink).answerKinds).toEqual(['failed']);
    expect(chatLinkForm().answerKinds).toEqual([]);
    const link = { channelId: 'direct', kind: 'NeedsYou', show: 'Summaries', posters: 'LinkedPeople', userIds: [], answerKinds: [] } as unknown as ChatLink;
    expect(chatSettingsText(link, t)).toBe('The first lines, with a link · Answered only in Armada');
    expect(chatSettingsText({ ...link, answerKinds: ['failed', 'review'] }, t)).toBe('The first lines, with a link · 2 kinds can be answered in chat');
  });

  it('offers every kind the server lets chat answer, with the buttons its cards get, and never an approval', () => {
    // The same list as CHAT_ANSWER_KINDS of the SDK, which Services.ChatCards holds to InboxKindCatalog.ForChat.
    expect([...CHAT_ANSWER_CHOICES].sort()).toEqual(['cli_permission', 'deployment_approval', 'failed', 'landing_failed', 'proposal', 'review', 'wake_attention']);
    expect(CHAT_ANSWER_TEXT.review).toEqual({ name: 'Reviews of finished work', answers: 'Deny' });
    expect(CHAT_ANSWER_TEXT.landing_failed.answers).toBe('Retry landing, Cancel the work');
    expect(Object.values(CHAT_ANSWER_TEXT).some((text) => /approve/i.test(text.answers))).toBe(false);
  });

  it('reads as a sentence', () => {
    const link = { channelId: 'C1', channelName: 'builds', kind: 'Office', listen: 'Mentions', show: 'Summaries', posters: 'NamedPeople', userIds: ['usr_1'] } as unknown as ChatLink;
    expect(`${chatChannelName(link, t)}: ${chatPurposeText('Office', 'Ava', t)}`).toBe('#builds: talk to Ava');
    expect(chatSettingsText(link, t)).toBe('Only messages that mention the app · The first lines, with a link · 1 person may write');
    expect(chatPostBadge({ state: 'Waiting', errorCode: 'frozen' }).text).toBe('Held by a freeze');
    expect(chatSourceText({ provider: 'Teams', channelName: null }, t)).toBe('Written in Microsoft Teams');
  });
});

describe('setting up and following a team', () => {
  const post = (over: Partial<ChatPost>) => ({ linkId: 'chl_1', channelId: 'C1', state: 'Sent', sourceKey: 'feed', threadId: null, threadPostId: null, conversationId: null, ...over }) as ChatPost;

  it('gives a second connection of a service a name of its own', () => {
    expect([chatFreeName('Slack', []), chatFreeName('Slack', ['slack', 'Slack 2'])]).toEqual(['Slack', 'Slack 3']);
  });

  it('is set up once an answer or a test arrived, and not by the reply to a code', () => {
    const links = [{ id: 'chl_1', channelId: 'C1' }] as ChatLink[];
    expect(chatHasWorked([post({ linkId: null, channelId: 'D1' })], links)).toBe(false);
    expect(chatHasWorked([post({ linkId: null, channelId: 'D1', conversationId: 'ath_1' })], links)).toBe(true);
    expect([chatHasWorked([post({})], links), chatHasWorked([post({ state: 'Undelivered' })], links)]).toEqual([true, false]);
  });

  it('puts what was said below the work that it is about, the last one first', () => {
    const threads = chatFeedThreads([
      post({ id: 'reply', threadId: '17.1', createdUtc: '2026-12-19T10:03:00Z' }), post({ id: 'b', createdUtc: '2026-12-19T10:02:00Z' }),
      post({ id: 'a1', threadPostId: 'a', createdUtc: '2026-12-19T10:01:00Z' }), post({ id: 'a', providerMessageId: '17.1', createdUtc: '2026-12-19T10:00:00Z' }), post({ id: 'x', linkId: 'chl_2', createdUtc: '2026-12-19T10:00:00Z' }),
    ], 'chl_1');
    expect(threads.map(({ opening, replies }) => [opening.id, ...replies.map((reply) => reply.id)])).toEqual([['a', 'a1', 'reply'], ['b']]);
  });
});
