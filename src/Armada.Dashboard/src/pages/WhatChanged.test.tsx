import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { translateTemplate } from '../i18n/runtime';

const api = vi.hoisted(() => ({
  getUpgradeReport: vi.fn(), markUpgradeReportSeen: vi.fn(), enumerateEmployees: vi.fn(), getEmployeeByName: vi.fn(), listCaptains: vi.fn(), updateEmployee: vi.fn(), listFleets: vi.fn(), listVessels: vi.fn(), previewAuthority: vi.fn(), grantAuthority: vi.fn(),
}));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, formatDateTime: (utc: string) => utc }) };
});

import WhatChanged from './WhatChanged';

const finding = (kind: string, severity: string, subject: string) => ({ kind, severity, subject, message: `${subject} message`, count: 1 });
const REPORT = {
  id: 'upg_1', status: 'Completed', toProductVersion: '2.0.0', completedUtc: '2026-12-01',
  detail: {
    employees: [], counts: [], mismatches: [], clearTextFiles: [], dropped: ['table personas'],
    findings: [finding('NameNotResolved', 'Warning', 'Old name'), finding('Setting', 'Info', 'apiKey'), finding('AutoApprove', 'Warning', 'vessel shop')],
  },
};
const open = () => render(<MemoryRouter><WhatChanged /></MemoryRouter>);

describe('WhatChanged', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    api.markUpgradeReportSeen.mockResolvedValue({});
    api.enumerateEmployees.mockResolvedValue({ objects: [{ id: 'emp_1', name: 'Armada' }] });
  });

  it('shows what moved, how to sign in, the Harbors and the report, and marks itself seen', async () => {
    api.getUpgradeReport.mockResolvedValue({ report: REPORT, show: true, restricted: false, harbors: [{ id: 'hbr_1', name: 'Laptop', osPlatform: 'macOS' }] });
    open();
    expect(await screen.findByText('armada login')).toBeInTheDocument();
    for (const heading of ['What moved', 'Harbors to update', 'Please check', 'Acting without asking', 'Settings that moved']) expect(screen.getByRole('heading', { name: heading })).toBeInTheDocument();
    expect(screen.getByText('Laptop (macOS)')).toBeInTheDocument();
    expect(await screen.findByRole('link', { name: 'See what your executive may do' })).toHaveAttribute('href', '/employees/emp_1?tab=authority');
    await waitFor(() => expect(api.markUpgradeReportSeen).toHaveBeenCalledWith('Dashboard'));
  });

  it('keeps the captains that preferred an employee in 1.x with one press, and names those that are gone', async () => {
    const preference = { kind: 'CaptainPreference', severity: 'Warning', subject: 'Captains of Software Engineer', message: 'These captains preferred the work of Software Engineer.', count: 3, messageParams: { employee: 'Software Engineer', captains: 'claude-1, codex-2, gone-3' } };
    api.getUpgradeReport.mockResolvedValue({ report: { ...REPORT, detail: { ...REPORT.detail, findings: [preference] } }, show: false, restricted: false, harbors: [] });
    api.getEmployeeByName.mockResolvedValue({ id: 'emp_9', name: 'Software Engineer', captainPriorities: [{ captainId: 'cpt_2' }] });
    api.listCaptains.mockResolvedValue({ objects: [{ id: 'cpt_1', name: 'claude-1' }, { id: 'cpt_2', name: 'codex-2' }] });
    api.updateEmployee.mockImplementation((id: string, body: object) => Promise.resolve({ id, name: 'Software Engineer', ...body }));
    open();
    await userEvent.click(await screen.findByRole('button', { name: 'Keep as it was' }));
    expect(await screen.findByText('Added to the captain priorities of Software Engineer: claude-1. No longer here: gone-3.')).toBeInTheDocument();
    expect(api.getEmployeeByName).toHaveBeenCalledWith('Software Engineer');
    expect(api.updateEmployee).toHaveBeenCalledWith('emp_9', expect.objectContaining({ captainPriorities: [{ captainId: 'cpt_2' }, { captainId: 'cpt_1' }] }));
    expect(screen.queryByRole('button', { name: 'Keep as it was' })).not.toBeInTheDocument();
  });

  it('is seen in VS Code, not in the dashboard, when VS Code shows it in a tab', async () => {
    api.getUpgradeReport.mockResolvedValue({ report: REPORT, show: true, restricted: false, harbors: [] });
    document.documentElement.setAttribute('data-embed', 'vscode');
    try {
      open();
      await waitFor(() => expect(api.markUpgradeReportSeen).toHaveBeenCalledWith('VSCode'));
      expect(api.getUpgradeReport).toHaveBeenCalledWith('VSCode');
    } finally {
      document.documentElement.removeAttribute('data-embed');
    }
  });

  it('says nothing changed on a new installation and stores nothing', async () => {
    api.getUpgradeReport.mockResolvedValue({ report: null, show: false, restricted: false, harbors: [] });
    open();
    expect(await screen.findByText('Nothing changed')).toBeInTheDocument();
    expect(api.markUpgradeReportSeen).not.toHaveBeenCalled();
  });

  it('offers the grant in place of auto-approve, filled in, and gives it only on confirmation', async () => {
    api.listFleets.mockResolvedValue({ objects: [], totalRecords: 0, totalPages: 0 });
    api.listVessels.mockResolvedValue({ objects: [], totalRecords: 0, totalPages: 0 });
    api.previewAuthority.mockResolvedValue({ containment: null });
    api.grantAuthority.mockResolvedValue({});
    const report = { ...REPORT, detail: { ...REPORT.detail, findings: [finding('AutoApprove', 'Warning', 'conversation thr_1')] } };
    api.getUpgradeReport.mockResolvedValue({ report, show: true, restricted: false, harbors: [] });
    open();
    await userEvent.click(await screen.findByRole('button', { name: 'Let Armada send out work without asking' }));
    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).getByLabelText('What it may do')).toHaveValue('Dispatch');
    expect(api.grantAuthority).not.toHaveBeenCalled();
    await userEvent.click(within(dialog).getByRole('button', { name: 'Give permission' }));
    await waitFor(() => expect(api.grantAuthority).toHaveBeenCalledWith('emp_1', expect.objectContaining({ kind: 'Dispatch', reason: 'In place of auto-approve, which the update removed.' })));
    expect(await screen.findByText('Armada may now send out work without asking.')).toBeInTheDocument();
  });
});
