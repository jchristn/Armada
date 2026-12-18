import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({ enumerateOfficeMembers: vi.fn(), setOfficeMember: vi.fn(), removeOfficeMember: vi.fn(), listUsers: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/AuthContext', () => ({ useAuth: () => ({ user: { user: { id: 'usr_owner' } }, isTenantAdmin: false }) }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, formatDateTime: (utc: string) => utc }) };
});

import ExecutiveMembers from './ExecutiveMembers';

const person = (id: string, firstName: string) => ({ id, firstName, lastName: null, email: `${id}@example.com`, tenantId: 'ten_1', active: true });
const EXECUTIVE = { id: 'emp_c', name: 'Cora', tenantId: 'ten_1', ownerUserId: 'usr_owner' } as never;
const MEMBER = { employeeId: 'emp_c', userId: 'usr_ana', tenantId: 'ten_1', canApprove: false, addedByUserId: 'usr_owner', createdUtc: '2026-12-18T10:00:00Z' };

describe('ExecutiveMembers', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    api.enumerateOfficeMembers.mockResolvedValue({ objects: [MEMBER], totalRecords: 1, totalPages: 1 });
    api.listUsers.mockResolvedValue({ objects: [person('usr_owner', 'Olga'), person('usr_ana', 'Ana'), person('usr_ben', 'Ben')], totalRecords: 3, totalPages: 1 });
    api.setOfficeMember.mockResolvedValue({});
    api.removeOfficeMember.mockResolvedValue({});
  });

  it('lets the owner add a person, let a member approve, and remove one', async () => {
    render(<ExecutiveMembers executive={EXECUTIVE} />);
    expect(await screen.findByText('Olga is responsible for Cora and can always talk to it and approve. Members can talk to it too.')).toBeInTheDocument();
    await userEvent.click(await screen.findByRole('checkbox', { name: 'Ana may approve' }));
    await waitFor(() => expect(api.setOfficeMember).toHaveBeenCalledWith('emp_c', 'usr_ana', true));
    await userEvent.selectOptions(screen.getByLabelText('Add a person'), 'usr_ben');
    await userEvent.click(screen.getByRole('button', { name: 'Add' }));
    await waitFor(() => expect(api.setOfficeMember).toHaveBeenCalledWith('emp_c', 'usr_ben', false));
    await userEvent.click(screen.getByRole('button', { name: 'Remove' }));
    await userEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Remove' }));
    await waitFor(() => expect(api.removeOfficeMember).toHaveBeenCalledWith('emp_c', 'usr_ana'));
  });
});
