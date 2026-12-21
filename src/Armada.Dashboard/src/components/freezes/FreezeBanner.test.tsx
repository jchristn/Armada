import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({ enumerateFreezes: vi.fn(), releaseFreeze: vi.fn(), getEmployee: vi.fn() }));
const viewer = vi.hoisted(() => ({ isAdmin: false, isTenantAdmin: true }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/AuthContext', () => ({ useAuth: () => viewer }));
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, formatDateTime: (utc: string) => utc }) };
});

import FreezeBanner from './FreezeBanner';

const freeze = (scope: string, scopeId: string | null) => ({
  id: 'frz_1', tenantId: 'ten_1', scope, scopeId, reason: 'The release must wait.', cancel: false, placedBy: 'Person',
  placedByUserId: 'usr_1', placedByEmployeeId: null, guard: null, placedFrom: 'Dashboard', createdUtc: '2026-12-01T00:00:00Z',
  releasedUtc: null, releasedByUserId: null, releasedFrom: null, releaseReason: null, heldCount: 2, runningCount: 0, state: 'Active',
});
const open = () => render(<MemoryRouter><FreezeBanner /></MemoryRouter>);

describe('FreezeBanner', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    viewer.isAdmin = false;
    viewer.isTenantAdmin = true;
    api.getEmployee.mockResolvedValue({ id: 'emp_1', name: 'Builder' });
  });

  it('shows nothing while nothing is frozen', async () => {
    api.enumerateFreezes.mockResolvedValue({ objects: [], totalRecords: 0 });
    const { container } = open();
    await waitFor(() => expect(api.enumerateFreezes).toHaveBeenCalledWith({ status: 'Active', maxResults: 25 }));
    expect(container).toBeEmptyDOMElement();
  });

  it('names the one frozen employee, why, and releases it with a note', async () => {
    api.enumerateFreezes.mockResolvedValue({ objects: [freeze('Employee', 'emp_1')], totalRecords: 1 });
    api.releaseFreeze.mockResolvedValue({});
    open();
    expect(await screen.findByRole('link', { name: 'Builder' })).toHaveAttribute('href', '/employees/emp_1');
    expect(screen.getByText(/The release must wait\./)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'See freezes' })).toHaveAttribute('href', '/server?tab=security&part=guards');
    await userEvent.click(screen.getByRole('button', { name: 'Release Freeze' }));
    await userEvent.type(screen.getByLabelText('Note (optional)'), 'Done');
    await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Release Freeze' }));
    await waitFor(() => expect(api.releaseFreeze).toHaveBeenCalledWith('frz_1', 'Done'));
  });

  it('names the freeze of everything among several, and offers a tenant admin no release of a server freeze', async () => {
    api.enumerateFreezes.mockResolvedValue({ objects: [{ ...freeze('Lineage', 'lin_1'), id: 'frz_2' }, freeze('Server', null)], totalRecords: 2 });
    open();
    expect(await screen.findByText(/All work on this server.*2 freezes hold work back\./)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Release Freeze' })).not.toBeInTheDocument();
  });

  it('says what a release of work that a limit stopped allows, and where to give it another limit', async () => {
    api.enumerateFreezes.mockResolvedValue({ objects: [{ ...freeze('Lineage', 'lin_1'), placedBy: 'Guard', guard: 'LineageWork', subjectTitle: 'Empty cart' }], totalRecords: 1 });
    open();
    expect(await screen.findByRole('link', { name: 'Empty cart' })).toHaveAttribute('href', '/lineages/lin_1');
    await userEvent.click(screen.getByRole('button', { name: 'Release Freeze' }));
    expect(within(screen.getByRole('dialog')).getByRole('link', { name: 'Open Needs You' })).toHaveAttribute('href', '/inbox');
  });
});
