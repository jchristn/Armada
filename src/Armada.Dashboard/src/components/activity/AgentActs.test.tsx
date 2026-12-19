import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({
  enumerateAgentActs: vi.fn(), enumerateEmployees: vi.fn(), getEmployee: vi.fn(), enumerateAuthority: vi.fn(), revokeAuthority: vi.fn(), listUsers: vi.fn(),
}));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, formatDateTime: (utc: string) => utc, formatRelativeTime: (utc: string) => utc }) };
});

import AgentActs from './AgentActs';

const page = <T,>(objects: T[]) => ({ objects, totalRecords: objects.length, totalPages: 1, pageNumber: 1, pageSize: 25 });
const ACT = {
  id: 'act_1', tenantId: 'ten_1', employeeId: 'emp_1', peerId: null, userId: 'usr_1', runTokenId: null, turnId: null, missionId: null, lineageId: 'lin_1',
  tool: 'armada_dispatch', readOnly: false, decision: 'Allowed', authorityItemId: 'aut_1', proposalId: null, result: 'Succeeded', errorCode: null,
  subjectId: null, summary: 'Sent out a mission', durationMs: 10, createdUtc: '2026-12-18T10:00:00Z',
};
const ITEM = {
  id: 'aut_1', tenantId: 'ten_1', employeeId: 'emp_1', kind: 'Dispatch', scopes: [], delegable: false, parallelLimit: null, headcountLimit: null, depthLimit: null,
  grantedByUserId: 'usr_1', grantedByEmployeeId: null, sourceItemId: null, reason: null, expiresUtc: null, revokedUtc: null, revokedByUserId: null,
  stoppedNoticeUtc: null, state: 'Active', createdUtc: '2026-12-01T00:00:00Z',
};

describe('AgentActs', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    api.enumerateAgentActs.mockResolvedValue(page([ACT]));
    api.enumerateEmployees.mockResolvedValue(page([{ id: 'emp_1', name: 'Builder' }]));
    api.getEmployee.mockResolvedValue({ id: 'emp_1', name: 'Builder' });
    api.enumerateAuthority.mockResolvedValue(page([ITEM]));
    api.listUsers.mockResolvedValue(page([{ id: 'usr_1', firstName: 'Ana', lastName: 'Ruiz', email: 'ana@example.com' }]));
    api.revokeAuthority.mockResolvedValue({});
  });

  it('lists what was done without asking, by whom, for whom, and the permission behind it', async () => {
    render(<MemoryRouter initialEntries={['/activity?source=agent-acts&lineage=lin_1']}><AgentActs /></MemoryRouter>);
    expect(await screen.findByText('Sent out a mission')).toBeInTheDocument();
    await waitFor(() => expect(api.enumerateAgentActs).toHaveBeenCalledWith(expect.objectContaining({ decision: 'Allowed', includeReads: false, lineageId: 'lin_1' })));
    expect(screen.getByText('Only the acts of one lineage.')).toBeInTheDocument();
    expect(await screen.findByText('Ana Ruiz')).toBeInTheDocument();
    const permission = await screen.findByRole('link', { name: 'Start work' });
    expect(permission).toHaveAttribute('href', '/employees/emp_1?tab=authority&item=aut_1');
  });

  it('opens the acts that a number in a brief counted', async () => {
    render(<MemoryRouter initialEntries={['/activity?source=agent-acts&employee=emp_1&decision=Refused&createdAfter=2026-12-17T08:00:00Z']}><AgentActs /></MemoryRouter>);
    await waitFor(() => expect(api.enumerateAgentActs).toHaveBeenCalledWith(expect.objectContaining({ decision: 'Refused', employeeId: 'emp_1', createdAfter: '2026-12-17T08:00:00Z' })));
    const note = screen.getByText(/Only the acts since 2026-12-17T08:00:00Z/);
    await userEvent.click(within(note).getByRole('button', { name: 'Show all' }));
    await waitFor(() => expect(api.enumerateAgentActs).toHaveBeenLastCalledWith(expect.objectContaining({ createdAfter: null })));
  });

  it('reads also what was only read, and takes a permission back', async () => {
    render(<MemoryRouter><AgentActs /></MemoryRouter>);
    await userEvent.click(await screen.findByRole('checkbox', { name: 'Also what it only read' }));
    await waitFor(() => expect(api.enumerateAgentActs).toHaveBeenLastCalledWith(expect.objectContaining({ includeReads: true })));
    await userEvent.click(await screen.findByRole('button', { name: 'Take back' }));
    const dialog = await screen.findByRole('dialog');
    await userEvent.click(within(dialog).getByRole('button', { name: 'Take back' }));
    await waitFor(() => expect(api.revokeAuthority).toHaveBeenCalledWith('emp_1', 'aut_1'));
  });
});
