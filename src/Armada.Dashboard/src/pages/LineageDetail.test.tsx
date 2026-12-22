import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { translateTemplate } from '../i18n/runtime';

const api = vi.hoisted(() => ({ getLineage: vi.fn(), closeLineage: vi.fn(), getEmployee: vi.fn(), listUsers: vi.fn() }));
const auth = vi.hoisted(() => ({ isAdmin: false, isTenantAdmin: false, user: { user: { id: 'usr_1' } } }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => auth }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
vi.mock('../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, formatDateTime: (utc: string) => utc, formatRelativeTime: (utc: string) => utc }) };
});

import LineageDetail from './LineageDetail';

const LINEAGE = {
  id: 'lin_1', tenantId: 'ten_1', rootKind: 'Conversation', rootReference: 'ath_1', rootEmployeeId: 'emp_1', direct: false,
  people: [{ userId: 'usr_1', addedUtc: '2026-12-18T09:00:00Z' }], causedByLineageId: null, rootLineageId: 'lin_1', originHop: 0, originDepth: 0,
  missionCount: 3, turnCount: 1, highestHop: 1, greatestDepth: 1, state: 'Open', createdUtc: '2026-12-18T09:00:00Z', lastActivityUtc: '2026-12-18T10:00:00Z',
  closedUtc: null, closedByUserId: null,
};
const DETAIL = {
  lineage: LINEAGE, rootTotals: { lineages: 2, turns: 1, missions: 3, highestHop: 1, greatestDepth: 1, work: 4 }, hold: null,
  missions: [{ id: 'msn_1', title: 'Fix the build', status: 'Complete', employeeId: 'emp_1', voyageId: null, hop: 1, depth: 1, createdUtc: '2026-12-18T09:30:00Z' }],
  caused: [{ ...LINEAGE, id: 'lin_2', title: 'Repair the refund export', causedByLineageId: 'lin_1', createdUtc: '2026-12-18T09:45:00Z' }],
  guardEvents: [],
};
const open = () => render(<MemoryRouter initialEntries={['/lineages/lin_1']}><Routes><Route path="/lineages/:id" element={<LineageDetail />} /></Routes></MemoryRouter>);

describe('LineageDetail', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    api.getLineage.mockResolvedValue(DETAIL);
    api.getEmployee.mockResolvedValue({ id: 'emp_1', name: 'Armada' });
    api.listUsers.mockResolvedValue({ objects: [{ id: 'usr_1', firstName: 'Ana', lastName: null, email: 'ana@example.com' }], totalRecords: 1, totalPages: 1 });
    api.closeLineage.mockResolvedValue({});
  });

  it('shows the facts and a timeline from the start to what it caused', async () => {
    open();
    expect(await screen.findByRole('link', { name: 'Fix the build' })).toHaveAttribute('href', '/missions/msn_1');
    expect(screen.getByText('3 missions, 1 answer, 2 lineages')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Repair the refund export' })).toHaveAttribute('href', '/lineages/lin_2');
    expect(screen.getByRole('link', { name: 'What employees did here' })).toHaveAttribute('href', '/activity?source=agent-acts&lineage=lin_1');
    expect(screen.getByText('Showing 1 of 3 missions.')).toBeInTheDocument();
    const steps = within(document.querySelector('.lineage-timeline') as HTMLElement).getAllByRole('listitem');
    expect(steps[0]).toHaveTextContent('Started');
  });

  it('lets a person of the lineage close it after confirming', async () => {
    open();
    await userEvent.click(await screen.findByRole('button', { name: 'Close' }));
    // The confirm button says Close (the lineage action); the X of the dialog is also named Close and only cancels.
    const confirm = within(await screen.findByRole('alertdialog')).getAllByRole('button', { name: 'Close' }).find((button) => !button.classList.contains('dialog-close'));
    await userEvent.click(confirm as HTMLElement);
    await waitFor(() => expect(api.closeLineage).toHaveBeenCalledWith('lin_1'));
    expect(screen.getByRole('button', { name: 'Freeze' })).toBeInTheDocument();
  });

  it('links an administrator to the trace and the log lines of the lineage', async () => {
    api.getLineage.mockResolvedValue({ ...DETAIL, lineage: { ...LINEAGE, traceParent: '00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01' } });
    auth.isAdmin = true;
    try {
      open();
      const trace = decodeURIComponent((await screen.findByRole('link', { name: 'Trace' })).getAttribute('href')!);
      expect(trace).toContain('"query":"0af7651916cd43dd8448eb211c80319c"');
      expect(trace).toContain('armada-tempo');
      expect(decodeURIComponent(screen.getByRole('link', { name: 'Log lines' }).getAttribute('href')!)).toContain('armada_lineage_id=\\"lin_1\\"');
    } finally {
      auth.isAdmin = false;
    }
  });

  it('shows no such link to others, or when nothing collected traces', async () => {
    open();
    await screen.findByText('What employees did here');
    expect(screen.queryByRole('link', { name: 'Trace' })).toBeNull();
    expect(screen.queryByRole('link', { name: 'Log lines' })).toBeNull();
  });

  it('says so when the lineage does not exist', async () => {
    const { ApiError } = await import('armada-ai-client');
    api.getLineage.mockRejectedValue(new ApiError('gone', 404, null));
    open();
    expect(await screen.findByText('Lineage not found.')).toBeInTheDocument();
  });
});
