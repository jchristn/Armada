import { fireEvent, screen, waitFor } from '@testing-library/react-native';
import { Linking } from 'react-native';
import * as client from 'armada-ai-client';
import type { ChatConnection, ChatPerson, ConversationMessage } from 'armada-ai-client/types/models';
import { MessageView } from '../components/ask/MessageView';
import { ChatTab } from '../screens/system/ChatTab';
import { renderW4, resetW4 } from '../test/w4';

jest.mock('armada-ai-client', () => require('../test/w4Client').autoMockClient());
const api = client as jest.Mocked<typeof client>;

const connection = { id: 'chc_1', name: 'acme', provider: 'Slack', delivery: 'Socket', enabled: true, state: 'Connected', lastError: null, lastErrorCode: null } as ChatConnection;
const mine = { id: 'chp_1', connectionId: 'chc_1', accountId: 'U1', accountName: 'dana', userId: 'usr_1', lastSeenUtc: null } as ChatPerson;
const page = <T,>(objects: T[]) => ({ objects, totalRecords: objects.length }) as never;

beforeEach(async () => {
  await resetW4();
  jest.clearAllMocks();
  api.enumerateChatConnections.mockResolvedValue(page([connection]));
  api.enumerateChatPeople.mockResolvedValue(page([]));
  api.enumerateChatLinks.mockResolvedValue(page([]));
  api.enumerateEmployees.mockResolvedValue(page([]));
});

it('gives a person a code for their own account, and leaves the setup to the dashboard', async () => {
  api.createChatLinkCode.mockResolvedValue({ code: 'K7PM2XQ9', expiresUtc: '2026-12-19T12:00:00Z', instruction: '' });
  const open = jest.spyOn(Linking, 'openURL').mockResolvedValue(true);
  await renderW4(<ChatTab />, 'tenantAdmin');
  expect(await screen.findByText('Connected')).toBeOnTheScreen();
  await fireEvent.press(screen.getByTestId('chat-code-chc_1'));
  expect(await screen.findByText('link K7PM2XQ9')).toBeOnTheScreen();
  await fireEvent.press(screen.getByTestId('chat-setup'));
  expect(open).toHaveBeenCalledWith(expect.stringContaining('/dashboard/server?tab=integrations&part=chat'));
});

it('unlinks only the own account, after a question, and shows no setup to a person who may not', async () => {
  api.enumerateChatPeople.mockResolvedValue(page([mine, { ...mine, id: 'chp_2', userId: 'usr_2', accountName: 'robin' }]));
  await renderW4(<ChatTab />, 'user');
  expect(await screen.findByText('Linked as dana')).toBeOnTheScreen();
  expect(screen.queryByText('Linked as robin')).toBeNull();
  expect(screen.queryByTestId('chat-setup')).toBeNull();
  await fireEvent.press(screen.getByTestId('chat-unlink-chp_1'));
  expect(api.unlinkChatPerson).not.toHaveBeenCalled();
  await fireEvent.press(await screen.findByTestId('chat-unlink-confirm'));
  await waitFor(() => expect(api.unlinkChatPerson).toHaveBeenCalledWith('chp_1'));
});

it('names the linked channels and what each is for', async () => {
  const link = { id: 'chl_1', connectionId: 'chc_1', channelId: 'C1', channelName: 'builds', kind: 'TeamFeed', employeeId: 'emp_1', enabled: true };
  api.enumerateChatLinks.mockResolvedValue(page([link, { ...link, id: 'chl_2', channelName: 'off', enabled: false }]));
  api.enumerateEmployees.mockResolvedValue(page([{ id: 'emp_1', name: 'Ava' }]));
  await renderW4(<ChatTab />, 'user');
  expect(await screen.findByText('#builds')).toBeOnTheScreen();
  expect(screen.getByText('Follow the team of Ava')).toBeOnTheScreen();
  expect(screen.queryByText('#off')).toBeNull();
});

it('says why a connection does not work, and what a person without one can do', async () => {
  api.enumerateChatConnections.mockResolvedValue(page([{ ...connection, state: 'Failed', lastErrorCode: 'invalid_auth', lastError: 'Slack refused the token. Make a new one and enter it here.' }]));
  await renderW4(<ChatTab />, 'user');
  expect(await screen.findByText('Needs you to act')).toBeOnTheScreen();
  expect(screen.getByText('Slack refused the token. Make a new one and enter it here.')).toBeOnTheScreen();
  expect(screen.getByText('You can link your chat account here once the connection works.')).toBeOnTheScreen();
  expect(screen.queryByTestId('chat-code-chc_1')).toBeNull();
});

it('tells a person without a connection whom to ask', async () => {
  api.enumerateChatConnections.mockResolvedValue(page([]));
  await renderW4(<ChatTab />, 'user');
  expect(await screen.findByText('No chat service is connected yet. Ask an admin of your organization to do it.')).toBeOnTheScreen();
});

it('marks a message that was written in a channel', async () => {
  const message = { id: 'msg_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'Ship it', createdUtc: '2026-12-19T11:00:00Z', chatSource: { provider: 'Slack', channelName: 'builds', isDirect: false, deletedUtc: '2026-12-19T11:05:00Z' } } as unknown as ConversationMessage;
  await renderW4(<MessageView message={message} proposal={null} captainName="Ava" onProposalDecided={() => undefined} />);
  expect(await screen.findByText('Written in Slack, #builds · deleted there since')).toBeOnTheScreen();
});
