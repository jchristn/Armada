import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import type { Proposal } from 'armada-ai-client/types/models';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({
  getInboxItem: vi.fn(), answerInboxItem: vi.fn(), approveHireRequest: vi.fn(), previewRetune: vi.fn(), listUsers: vi.fn(async () => ({ objects: [], totalRecords: 0 })),
  getEmployeeTemplate: vi.fn(async (id: string) => ({ id, title: 'Build Engineer' })),
  getEmployee: vi.fn(async (id: string) => ({ id, name: id === 'emp_dir' ? 'Director' : 'Engineer' })),
}));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, formatDateTime: (utc: string) => utc, formatRelativeTime: (utc: string) => utc }) };
});
vi.mock('../../context/AuthContext', () => ({ useAuth: () => ({ user: { user: { id: 'usr_1' } } }) }));
const pushToast = vi.hoisted(() => vi.fn());
vi.mock('../../context/NotificationContext', () => ({ useOptionalNotifications: () => ({ pushToast }) }));

import ProposalApproval from './ProposalApproval';

const proposal = (over: Partial<Proposal>): Proposal => ({
  id: 'prp_1', conversationId: '', employeeId: 'emp_dir', toolName: 'hire_employee', source: 'Captain', status: 'Pending', summaryText: 'Hire an engineer', approvers: [], ...over,
} as Proposal);

function show(item: Proposal) {
  api.getInboxItem.mockResolvedValue({ proposal: item });
  return render(<MemoryRouter><ProposalApproval proposalId={item.id} /></MemoryRouter>);
}

describe('hire and retune requests in Needs You', () => {
  beforeEach(() => vi.clearAllMocks());

  it('approving and allowing from now on says that it was done', async () => {
    api.answerInboxItem.mockResolvedValue({ proposal: { id: 'prp_1', status: 'Executed' } });
    show(proposal({ toolName: 'dispatch', summaryText: 'Dispatch the fix', standingAllow: { employeeId: 'emp_dir', employeeName: 'Director', kind: 'Dispatch', kindText: 'start work', scopes: [], revokeHref: '', approvedBefore: 0, deniedBefore: 0 } as never }));
    fireEvent.click(await screen.findByRole('button', { name: 'Approve and allow from now on' }));
    fireEvent.click(await screen.findByRole('button', { name: 'Approve and allow' }));
    await waitFor(() => expect(api.answerInboxItem).toHaveBeenCalledWith('prp_1', expect.objectContaining({ option: 'approve_and_allow' })));
    await waitFor(() => expect(pushToast).toHaveBeenCalledWith('success', 'Approved "Dispatch the fix" and allowed it from now on.'));
  });

  it('a request approved by auto-approve says so and links to it', async () => {
    show(proposal({ toolName: 'run_check', status: 'Executed', standingApprovalId: 'sap_1', decidedByUserId: 'usr_1', summaryText: 'Run make test' }));
    expect(await screen.findByText(/Approved at once by auto-approve/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'See auto-approve' })).toHaveAttribute('href', '/server?tab=security&part=auto-approve');
  });

  it('a hire request shows the employee it would hire, and can be approved as changed', async () => {
    api.approveHireRequest.mockResolvedValue({ id: 'prp_1', status: 'Approved' });
    show(proposal({ argumentsBasis: '0A1B2C3D4E5F6071', argumentsText: JSON.stringify({ Name: 'Ada', Title: 'Engineer', ParentEmployeeId: 'emp_dir', Duties: ['Build', 'Test'], Instructions: 'Build the API.', TemplateId: 'etp_1', Authority: [{ Kind: 'Dispatch', Scopes: [{ Kind: 'Vessel', Value: '*' }] }] }) }));
    const hire = await screen.findByRole('region', { name: 'The employee it would hire' });
    expect(hire).toHaveTextContent('Ada');
    expect(await within(hire).findByText('Director')).toBeInTheDocument();
    expect(hire).toHaveTextContent('Build, Test');
    expect(hire).toHaveTextContent('Permissions asked forStart work (Every vessel)');
    expect(await within(hire).findByText('Build Engineer')).toBeInTheDocument();
    expect(within(hire).getByLabelText('Instructions', { selector: 'pre' })).toHaveTextContent('Build the API.');
    fireEvent.click(within(hire).getByRole('button', { name: 'Edit and approve' }));
    const dialog = await screen.findByRole('dialog', { name: 'Edit the hire of Ada' });
    fireEvent.change(within(dialog).getByRole('textbox', { name: 'Title' }), { target: { value: 'Senior engineer' } });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Approve as changed' }));
    await waitFor(() => expect(api.approveHireRequest).toHaveBeenCalledWith('prp_1', { hire: expect.objectContaining({ name: 'Ada', title: 'Senior engineer', duties: ['Build', 'Test'] }), argumentsBasis: '0A1B2C3D4E5F6071' }));
  });

  it('a retune request shows the diff of the definition and the findings it cites', async () => {
    api.previewRetune.mockResolvedValue({
      employeeId: 'emp_eng', employeeName: 'Engineer', classes: ['Instructions'], origin: 'SelfInitiated', lockedFields: [], matchesRevision: null, effect: 'BecomesRequest', allowed: false,
      needsApproval: true, refusals: [], projectProfileId: null, explanation: '',
      changes: [
        { field: 'PromptTemplateName', class: 'Instructions', before: 'employee.worker', after: 'employee.emp_eng.r2' },
        { field: 'PromptTemplateContent', class: 'Instructions', before: 'Be brief.\nWrite tests.', after: 'Be brief.\nWrite tests first.' },
      ],
      evidence: [{ id: 'fnd_1', kind: 'Finding', found: true, concernsEmployee: true, recurred: true, detail: 'Tests missing' }],
    });
    show(proposal({ toolName: 'retune_employee', argumentsText: JSON.stringify({ employeeId: 'emp_eng', instructions: 'Write tests first.', evidence: ['fnd_1'] }) }));
    const retune = await screen.findByRole('region', { name: 'What the retune would change' });
    expect(await within(retune).findByText('Write tests first.')).toBeInTheDocument();
    expect(within(retune).getByText('Write tests.').parentElement).toHaveTextContent('Removed: Write tests.');
    expect(retune).toHaveTextContent('1 line added, 1 removed');
    expect(retune).not.toHaveTextContent('employee.emp_eng.r2');
    expect(retune).toHaveTextContent('fnd_1 has recurred since');
    expect(api.previewRetune).toHaveBeenCalledWith('emp_eng', { instructions: 'Write tests first.', evidence: ['fnd_1'] });
  });

  it('another request shows neither', async () => {
    show(proposal({ toolName: 'dispatch', argumentsText: '{"title":"x"}' }));
    expect(await screen.findByText('Hire an engineer')).toBeInTheDocument();
    expect(screen.queryByRole('region')).toBeNull();
  });
});
