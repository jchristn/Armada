import { act, fireEvent, render, screen, within } from '@testing-library/react';
import Credentials from './Credentials';
import {
  createHarborCredential, getCredentialApprovals, listCredentials, listTenants, listUsers, revealCredential, rotateCredential, updateCredential, updateCredentialApprovals,
} from 'armada-ai-client';
import type { Credential } from 'armada-ai-client/types/models';

const translate = (text: string, params?: Record<string, string | number | null | undefined>) => {
  if (!params) return text;
  return Object.entries(params).reduce(
    (current, [key, value]) => current.split(`{{${key}}}`).join(value == null ? '' : String(value)),
    text,
  );
};
const localeValue = { t: translate, formatDateTime: (v: string | null | undefined) => v ?? '', formatRelativeTime: (v: string | null | undefined) => v ?? '' };
const notifications = { pushToast: vi.fn() };

vi.mock('armada-ai-client', () => ({
  listCredentials: vi.fn(),
  listUsers: vi.fn(),
  listTenants: vi.fn(),
  createCredential: vi.fn(),
  createHarnessCredential: vi.fn(),
  createHarborCredential: vi.fn(),
  createProvisioningCredential: vi.fn(),
  createEnrollmentCode: vi.fn(),
  updateCredential: vi.fn(),
  deleteCredential: vi.fn(),
  rotateCredential: vi.fn(),
  rotateCredentialsIssuedBeforeUpgrade: vi.fn(),
  revealCredential: vi.fn(),
  listReveals: vi.fn(async () => ({ success: true, totalRecords: 0, totalMs: 1, objects: [] })),
  getCredentialApprovals: vi.fn(async () => ({ credentialId: 'crd_1', approvals: [] })),
  updateCredentialApprovals: vi.fn(),
  enumerateExecutives: vi.fn(async () => ({ objects: [], totalRecords: 0 })),
  previewAuthority: vi.fn(),
  listHarbors: vi.fn(async () => []),
  listVessels: vi.fn(async () => ({ success: true, totalRecords: 0, totalMs: 1, objects: [] })),
  apiErrorMessage: (_: unknown, fallback: string) => fallback,
}));
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => notifications }));
vi.mock('../../lib/useAutoRefresh', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../lib/useAutoRefresh')>()),
  useAutoRefresh: () => ({ seconds: 30, setSeconds: vi.fn() }),
}));
const auth = { user: { user: { id: 'usr_1' }, tenant: { id: 'ten_1' } }, isAdmin: true, isTenantAdmin: true };
vi.mock('../../context/AuthContext', () => ({ useAuth: () => auth }));
vi.mock('../../lib/useProxySessionContext', () => ({ useProxySessionContext: () => null }));

const credential: Credential = {
  id: 'crd_1', tenantId: 'ten_1', userId: 'usr_1', name: 'CI token', bearerToken: null, kind: 'Harness', scope: null,
  expiresUtc: '2030-01-01T10:00:30Z', client: null, issuedBeforeUpgrade: false, lastUsedUtc: null, isProtected: false, active: true,
  createdUtc: '2026-10-01T00:00:00Z', lastUpdateUtc: '2026-10-01T00:00:00Z',
};

function page<T>(objects: T[]) {
  return { success: true, totalRecords: objects.length, totalMs: 1, objects } as never;
}

describe('Credentials table', () => {
  beforeEach(() => {
    localStorage.clear();
    vi.mocked(listCredentials).mockResolvedValue(page([credential]));
    vi.mocked(listUsers).mockResolvedValue(page([]));
    vi.mocked(listTenants).mockResolvedValue(page([]));
  });

  it('puts refresh controls in the toolbar and locks Name and ID in the column chooser', async () => {
    const { container } = render(<Credentials />);
    await screen.findByText('CI token');
    const bar = container.querySelector('.data-table .pagination-bar') as HTMLElement;
    expect(within(bar).getByTitle('Refresh credentials')).toBeInTheDocument();
    expect(within(bar).getByLabelText('Auto-refresh interval')).toBeInTheDocument();
    expect(container.querySelector('.view-actions .auto-refresh-select')).toBeNull();
    await act(async () => { fireEvent.click(within(bar).getByRole('button', { name: /^Columns/ })); });
    const menu = screen.getByRole('menu', { name: 'Choose visible columns' });
    expect(within(menu).getByRole('menuitemcheckbox', { name: /^Name/ })).toHaveAttribute('aria-disabled', 'true');
    expect(within(menu).getByRole('menuitemcheckbox', { name: /^ID/ })).toHaveAttribute('aria-disabled', 'true');
    fireEvent.click(within(menu).getByRole('menuitemcheckbox', { name: /^Expires/ }));
    expect(screen.queryByText('2030-01-01T10:00:30Z')).not.toBeInTheDocument();
  });

  async function act_(label: string) {
    await screen.findByText('CI token');
    fireEvent.click(screen.getByRole('button', { name: /actions/i }));
    fireEvent.click(await screen.findByRole('menuitem', { name: label }));
  }

  it('keeps the exact expiry when only the name is edited', async () => {
    vi.mocked(updateCredential).mockResolvedValue(credential);
    render(<Credentials />);
    await act_('Edit');
    fireEvent.change(screen.getByPlaceholderText('e.g., CI/CD Token'), { target: { value: 'Renamed' } });
    await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Save' })); });
    expect(updateCredential).toHaveBeenCalledWith('crd_1', expect.objectContaining({ name: 'Renamed', expiresUtc: '2030-01-01T10:00:30Z' }));
  });

  it('creates a Harbor credential and shows its value once', async () => {
    vi.mocked(createHarborCredential).mockResolvedValue({ ...credential, kind: 'Harbor', bearerToken: 'ahb_value' });
    render(<Credentials />);
    await screen.findByText('CI token');
    fireEvent.click(screen.getByRole('button', { name: /\+ Credential/ }));
    fireEvent.change(screen.getByRole('combobox', { name: /^Kind/ }), { target: { value: 'Harbor' } });
    expect(screen.getAllByRole('option', { name: 'Harbor token' }).length).toBeGreaterThan(0);
    fireEvent.change(screen.getByPlaceholderText('hbr_...'), { target: { value: 'hbr_1' } });
    fireEvent.submit(screen.getByRole('button', { name: 'Create' }).closest('form')!);
    expect(await screen.findByDisplayValue('ahb_value')).toBeInTheDocument();
    expect(createHarborCredential).toHaveBeenCalledWith(expect.objectContaining({ harborId: 'hbr_1', userId: 'usr_1' }));
    fireEvent.click(screen.getByRole('button', { name: 'Done' }));
    expect(screen.queryByDisplayValue('ahb_value')).not.toBeInTheDocument();
  });

  it('replaces a token after asking', async () => {
    vi.mocked(rotateCredential).mockResolvedValue({ ...credential, bearerToken: 'new_value' });
    render(<Credentials />);
    await act_('Replace');
    expect(rotateCredential).not.toHaveBeenCalled();
    await act(async () => { fireEvent.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Replace' })); });
    expect(screen.getByDisplayValue('new_value')).toBeInTheDocument();
  });

  it('reveals a token for a reason and hides it after thirty seconds', async () => {
    vi.mocked(revealCredential).mockResolvedValue({ revealId: 'rvl_1', credentialId: 'crd_1', bearerToken: 'old_value' });
    render(<Credentials />);
    await act_('Show token');
    vi.useFakeTimers();
    try {
      fireEvent.change(screen.getByRole('textbox', { name: 'Reason' }), { target: { value: 'moved the server' } });
      await act(async () => { fireEvent.submit(screen.getByRole('textbox', { name: 'Reason' }).closest('form')!); });
      expect(revealCredential).toHaveBeenCalledWith('crd_1', 'moved the server');
      expect(screen.getByDisplayValue('old_value')).toBeInTheDocument();
      for (let i = 0; i < 31; i++) await act(async () => { vi.advanceTimersByTime(1000); });
      expect(screen.queryByDisplayValue('old_value')).not.toBeInTheDocument();
    } finally {
      vi.useRealTimers();
    }
  });

  it('lends an approval only after naming what it covers', async () => {
    vi.mocked(getCredentialApprovals).mockResolvedValue({ credentialId: 'crd_1', approvals: [] });
    vi.mocked(updateCredentialApprovals).mockResolvedValue({ credentialId: 'crd_1', approvals: [{ kind: 'Deployment', vesselId: null, expiresUtc: null, lentByUserId: 'usr_1', lentUtc: null, lastUsedUtc: null }] });
    render(<Credentials />);
    await act_('Lend approvals');
    await screen.findByText('Nothing is lent. The agent must ask you for every approval.');
    fireEvent.change(screen.getByRole('combobox', { name: /^Approval/ }), { target: { value: 'Deployment' } });
    fireEvent.submit(screen.getByRole('button', { name: 'Lend' }).closest('form')!);
    const question = screen.getByRole('alertdialog');
    expect(question).toHaveTextContent('Approve deployments. Where: Every vessel.');
    await act(async () => { fireEvent.click(within(question).getByRole('button', { name: 'Lend' })); });
    expect(updateCredentialApprovals).toHaveBeenCalledWith('crd_1', [{ kind: 'Deployment', vesselId: null, expiresUtc: null }]);
    expect(await screen.findByRole('button', { name: 'Take back' })).toBeInTheDocument();
  });
});
