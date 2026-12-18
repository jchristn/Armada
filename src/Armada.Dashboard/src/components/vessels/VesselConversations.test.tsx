import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({
  enumerateConversations: vi.fn(), createConversation: vi.fn(),
  getEmployee: vi.fn(async (id: string) => ({ id, name: 'Ask Armada' })),
}));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, formatDateTime: (utc: string) => utc, formatRelativeTime: (utc: string) => utc }) };
});

import VesselConversations from './VesselConversations';

const vessel = { id: 'vsl_1', name: 'api' } as never;

function Where() {
  const location = useLocation();
  return <output data-testid="where">{`${location.pathname}|${JSON.stringify(location.state ?? null)}`}</output>;
}

function renderIt() {
  return render(
    <MemoryRouter initialEntries={['/vessels/vsl_1#conversations']}>
      <Routes><Route path="*" element={<><VesselConversations vessel={vessel} /><Where /></>} /></Routes>
    </MemoryRouter>,
  );
}

describe('VesselConversations', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    api.enumerateConversations.mockResolvedValue({ objects: [{ id: 'cnv_1', title: 'Plan the cache', employeeId: 'emp_ask', messageCount: 4, lastMessageUtc: '2026-12-17T00:00:00Z', pinned: false, archived: false, captainId: null }], totalRecords: 1 });
  });

  it('lists the conversations on the vessel where the Planning tab was, and opens one', async () => {
    renderIt();
    const table = await screen.findByRole('table', { name: 'Conversations' });
    expect(await within(table).findByText('Plan the cache')).toBeInTheDocument();
    expect(api.enumerateConversations).toHaveBeenCalledWith(expect.objectContaining({ vesselId: 'vsl_1', includeArchived: false }));
    fireEvent.click(screen.getByRole('checkbox', { name: 'Show archived' }));
    await waitFor(() => expect(api.enumerateConversations).toHaveBeenLastCalledWith(expect.objectContaining({ includeArchived: true })));
    fireEvent.click(within(table).getByText('Plan the cache'));
    expect(screen.getByTestId('where')).toHaveTextContent('/conversations/cnv_1');
  });

  it('starts a conversation on the vessel with a planning prompt left to edit', async () => {
    api.createConversation.mockResolvedValue({ id: 'cnv_2' });
    renderIt();
    fireEvent.click(await screen.findByRole('button', { name: 'Plan in a conversation' }));
    await waitFor(() => expect(api.createConversation).toHaveBeenCalledWith({ title: 'Plan work on api', vesselId: 'vsl_1', objectiveId: null }));
    await waitFor(() => expect(screen.getByTestId('where')).toHaveTextContent('/conversations/cnv_2|{"draft":"Help me plan a change to api.'));
  });
});
