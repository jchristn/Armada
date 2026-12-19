import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({ enumerateFreezes: vi.fn(), getFreeze: vi.fn(), getEmployee: vi.fn(), listUsers: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/AuthContext', () => ({ useAuth: () => ({ isAdmin: true, isTenantAdmin: true }) }));
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, formatDateTime: (utc: string) => utc, formatRelativeTime: (utc: string) => utc }) };
});

import FreezeTable from './FreezeTable';

const FREEZE = {
  id: 'frz_1', tenantId: 'ten_1', scope: 'Lineage', scopeId: 'lin_1', reason: 'Too much work', cancel: false, placedBy: 'Guard',
  placedByUserId: null, placedByEmployeeId: null, guard: 'LineageWork', placedFrom: null, createdUtc: '2026-12-18T10:00:00Z',
  releasedUtc: null, releasedByUserId: null, releasedFrom: null, releaseReason: null, heldCount: 2, runningCount: 1, state: 'Active',
};

describe('FreezeTable', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    api.enumerateFreezes.mockResolvedValue({ objects: [FREEZE], totalRecords: 1, totalPages: 1, pageNumber: 1, pageSize: 25 });
    api.listUsers.mockResolvedValue({ objects: [], totalRecords: 0, totalPages: 0 });
    api.getFreeze.mockResolvedValue({
      freeze: FREEZE, failures: [],
      work: { heldCount: 2, runningCount: 1, held: [{ kind: 'Mission', id: 'msn_1', title: 'Fix it', status: 'Pending', running: false, employeeId: null, lineageId: 'lin_1' }], running: [] },
    });
  });

  it('lists what is frozen, who froze it and why, paged, and opens the work it holds', async () => {
    render(<MemoryRouter><FreezeTable tableKey="freezes" initialState="Active" /></MemoryRouter>);
    expect(await screen.findByText('Too much work')).toBeInTheDocument();
    await waitFor(() => expect(api.enumerateFreezes).toHaveBeenCalledWith(expect.objectContaining({ status: 'Active', maxResults: 25 })));
    expect(screen.getByText('Limit: too much work from one start')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Release Freeze' })).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Details' }));
    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).getByText('2 waiting, 1 running')).toBeInTheDocument();
    expect(within(dialog).getByRole('link', { name: 'Fix it' })).toHaveAttribute('href', '/missions/msn_1');
  });
});
