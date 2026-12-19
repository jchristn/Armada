import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({
  enumerateChatConnections: vi.fn(), enumerateChatLinks: vi.fn(), enumerateChatPosts: vi.fn(), createChatLink: vi.fn(), updateChatLink: vi.fn(), checkChatChannel: vi.fn(), getEmployee: vi.fn(), getLineage: vi.fn(),
  enumerateEmployees: vi.fn(), enumerateLineages: vi.fn(), listUsers: vi.fn(),
}));
const auth = vi.hoisted(() => ({ value: { isAdmin: false, isTenantAdmin: true } }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => undefined }));
vi.mock('../../context/AuthContext', () => ({ useAuth: () => auth.value }));
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, formatDateTime: (utc: string) => utc, formatRelativeTime: (utc: string) => utc }) };
});

import ChatLinksCard from './ChatLinksCard';

const page = <T,>(objects: T[]) => ({ objects, totalRecords: objects.length, totalPages: 1, pageNumber: 1, pageSize: 25 });
const CONNECTION = { id: 'chc_1', name: 'Acme Slack', provider: 'Slack', enabled: true, state: 'Connected' };
const LINK = { id: 'chl_1', connectionId: 'chc_1', channelId: 'C0123ABCD', channelName: 'builds', kind: 'Lineage', employeeId: null, lineageId: 'lin_1', posters: 'LinkedPeople', userIds: [], listen: 'Mentions', show: 'Summaries', hasOutsidePeople: true, enabled: true };
const show = (card: React.ReactElement) => render(<MemoryRouter>{card}</MemoryRouter>);

describe('ChatLinksCard', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    auth.value = { isAdmin: false, isTenantAdmin: true };
    api.enumerateChatConnections.mockResolvedValue(page([CONNECTION]));
    api.enumerateChatLinks.mockResolvedValue(page([LINK, { ...LINK, id: 'chl_2', channelName: 'other', lineageId: 'lin_2' }]));
    api.getEmployee.mockResolvedValue({ id: 'emp_1', name: 'Ava' });
    api.enumerateChatPosts.mockResolvedValue(page([]));
    api.enumerateEmployees.mockResolvedValue(page([{ id: 'emp_1', name: 'Ava', hasOffice: true, duties: ['Converse'], status: 'Active' }]));
    api.enumerateLineages.mockResolvedValue(page([]));
    api.listUsers.mockResolvedValue(page([]));
    api.getLineage.mockResolvedValue({ lineage: { id: 'lin_1', rootKind: 'Conversation', title: 'Partial refunds' } });
    api.createChatLink.mockResolvedValue({ ...LINK, id: 'chl_3' });
  });

  it('shows on a piece of work only the channels that follow it, and warns about people from outside', async () => {
    show(<ChatLinksCard lineage={{ id: 'lin_1', name: 'Partial refunds' }} />);
    expect(await screen.findByText('#builds')).toBeInTheDocument();
    expect(screen.queryByText('#other')).toBeNull();
    expect(screen.getByRole('listitem')).toHaveTextContent('follow the work "Partial refunds"');
    expect(screen.getByRole('listitem')).toHaveTextContent('People from outside read this channel.');
  });

  it('stays away from a page of somebody who cannot link anything', async () => {
    auth.value = { isAdmin: false, isTenantAdmin: false };
    api.enumerateChatLinks.mockResolvedValue(page([]));
    const { container } = show(<ChatLinksCard employee={{ id: 'emp_1', name: 'Ava', hasOffice: true }} />);
    await waitFor(() => expect(api.enumerateChatLinks).toHaveBeenCalled());
    expect(container).toBeEmptyDOMElement();
  });

  it('links the channel of a pasted link to the executive of the page, after the service said that it can', async () => {
    api.enumerateChatLinks.mockResolvedValue(page([]));
    api.checkChatChannel.mockResolvedValue({ channelId: 'C0123ABCD', ready: true, name: 'builds', message: 'The app is in this channel.', linkId: null });
    show(<ChatLinksCard employee={{ id: 'emp_1', name: 'Ava', hasOffice: true }} />);
    await userEvent.click(await screen.findByRole('button', { name: 'Link a channel' }));
    const dialog = screen.getByRole('dialog');
    expect(within(dialog).queryByText('What is it for?')).toBeNull();
    fireEvent.change(within(dialog).getByLabelText('Name or link of the channel'), { target: { value: 'https://acme.slack.com/archives/C0123ABCD' } });
    expect(await within(dialog).findByText(/The app is in this channel/)).toBeInTheDocument();
    await userEvent.click(within(dialog).getByRole('button', { name: 'Link it' }));
    await waitFor(() => expect(api.createChatLink).toHaveBeenCalledWith(expect.objectContaining({ connectionId: 'chc_1', channelId: 'C0123ABCD', kind: 'Office', employee: 'emp_1' })));
  });

  it('does not link a channel that has a link already', async () => {
    api.checkChatChannel.mockResolvedValue({ channelId: 'C0123ABCD', ready: false, name: 'builds', message: 'This channel is linked already. Change that link, or delete it first.', linkId: 'chl_1' });
    show(<ChatLinksCard employee={{ id: 'emp_1', name: 'Ava', hasOffice: true }} />);
    await userEvent.click(await screen.findByRole('button', { name: 'Link a channel' }));
    fireEvent.change(screen.getByLabelText('Name or link of the channel'), { target: { value: 'C0123ABCD' } });
    expect(await screen.findByText(/This channel is linked already/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Link it' })).toBeDisabled();
  });

  it('follows a team without asking again whose, and refuses a channel that strangers read', async () => {
    api.enumerateChatLinks.mockResolvedValue(page([]));
    api.checkChatChannel.mockImplementation(async (_: string, channelId: string) => ({ channelId, ready: true, name: 'x', message: 'The app is in this channel.', linkId: null, hasOutsidePeople: channelId === 'C0PARTNER1' }));
    show(<ChatLinksCard employee={{ id: 'emp_1', name: 'Ava', hasOffice: true }} />);
    await userEvent.click(await screen.findByRole('button', { name: 'Follow its team' }));
    const dialog = screen.getByRole('dialog', { name: 'Follow the team of Ava' });
    expect(within(dialog).queryByLabelText('Manager')).toBeNull();
    fireEvent.change(within(dialog).getByLabelText('Name or link of the channel'), { target: { value: 'C0PARTNER1' } });
    expect(await within(dialog).findByText(/Choose a channel that only your own people read/)).toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'Link it' })).toBeDisabled();
    fireEvent.change(within(dialog).getByLabelText('Name or link of the channel'), { target: { value: 'C0TEAM0001' } });
    await waitFor(() => expect(within(dialog).getByRole('button', { name: 'Link it' })).toBeEnabled());
    await userEvent.click(within(dialog).getByRole('button', { name: 'Link it' }));
    await waitFor(() => expect(api.createChatLink).toHaveBeenCalledWith(expect.objectContaining({ channelId: 'C0TEAM0001', kind: 'TeamFeed', employee: 'emp_1' })));
  });

  it('lets an admin choose which kinds of Needs You can be answered in chat, and says so in the list', async () => {
    const needsYou = { ...LINK, id: 'chl_9', channelId: 'direct', channelName: null, kind: 'NeedsYou', lineageId: null, hasOutsidePeople: false, answerKinds: ['failed'] };
    api.enumerateChatLinks.mockResolvedValue(page([needsYou]));
    api.updateChatLink.mockResolvedValue({ ...needsYou, answerKinds: ['failed', 'review'] });
    show(<ChatLinksCard all />);
    expect(await screen.findByText(/1 kind can be answered in chat/)).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Actions for Direct messages' }));
    await userEvent.click(await screen.findByRole('menuitem', { name: 'Edit' }));
    const dialog = screen.getByRole('dialog');
    const group = within(dialog).getByRole('group', { name: 'Answered in chat' });
    expect(within(group).getAllByRole('checkbox')).toHaveLength(7);
    expect(within(group).getByRole('checkbox', { name: /Missions that failed/ })).toBeChecked();
    expect(within(group).getByText('Reviews of finished work').parentElement).toHaveTextContent('Buttons: Deny');
    expect(within(dialog).getByText(/every approval stays in Armada/)).toBeInTheDocument();
    await userEvent.click(within(group).getByRole('checkbox', { name: /Reviews of finished work/ }));
    await userEvent.click(within(dialog).getByRole('button', { name: 'Save' }));
    await waitFor(() => expect(api.updateChatLink).toHaveBeenCalledWith('chl_9', expect.objectContaining({ answerKinds: ['failed', 'review'] })));
  });

  it('turns a feed off with one button', async () => {
    api.enumerateChatLinks.mockResolvedValue(page([{ ...LINK, kind: 'TeamFeed', employeeId: 'emp_1', lineageId: null, hasOutsidePeople: false }]));
    api.updateChatLink.mockResolvedValue({ ...LINK, enabled: false });
    show(<ChatLinksCard all />);
    await userEvent.click(await screen.findByRole('button', { name: 'Turn off' }));
    await waitFor(() => expect(api.updateChatLink).toHaveBeenCalledWith('chl_1', expect.objectContaining({ enabled: false })));
  });
});
