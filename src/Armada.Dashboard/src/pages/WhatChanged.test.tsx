import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { translateTemplate } from '../i18n/runtime';

const api = vi.hoisted(() => ({
  getUpgradeReport: vi.fn(), markUpgradeReportSeen: vi.fn(), enumerateEmployees: vi.fn(), listFleets: vi.fn(), listVessels: vi.fn(), previewAuthority: vi.fn(), grantAuthority: vi.fn(),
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
