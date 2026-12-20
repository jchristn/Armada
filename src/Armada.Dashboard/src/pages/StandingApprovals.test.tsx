import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { StandingApproval } from 'armada-ai-client/types/models';
import { createStandingApproval, enumerateStandingApprovals, revokeStandingApproval } from 'armada-ai-client';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import pageSource from './StandingApprovals.tsx?raw';
import dialogSource from '../components/standingApprovals/StandingApprovalDialog.tsx?raw';
import tableSource from '../lib/standingApprovals.ts?raw';
import cardSource from '../components/approvals/ProposalApproval.tsx?raw';
import hubSource from './ServerHub.tsx?raw';
import type { I18nCatalog } from '../i18n/runtime';
import { translateTemplate } from '../i18n/runtime';
import StandingApprovals from './StandingApprovals';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  const none = { success: true, totalRecords: 0, totalMs: 1, objects: [] };
  return {
    ...actual, enumerateStandingApprovals: vi.fn(), createStandingApproval: vi.fn(), revokeStandingApproval: vi.fn(),
    listUsers: vi.fn(async () => ({ ...none, totalRecords: 1, objects: [{ id: 'usr_1', firstName: 'Ada', lastName: 'Admin', email: 'ada@example.com' }] })),
    getEmployee: vi.fn(async (id: string) => ({ id, name: 'Builder' })),
  };
});
vi.mock('../lib/employees', async (original) => ({ ...(await original<object>()), listWorkingEmployees: async () => [{ id: 'emp_b', name: 'Builder' }] }));
const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params), locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '', formatDate: (v: string | null | undefined) => v ?? '', formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const pushToast = vi.fn();
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));
const auth = { isTenantAdmin: true, isAdmin: false, user: { user: { id: 'usr_1', tenantId: 'default' } } };
vi.mock('../context/AuthContext', () => ({ useAuth: () => auth }));
vi.mock('../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));

const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;
const approval = (over: Partial<StandingApproval> = {}): StandingApproval => ({
  id: 'sap_1', tenantId: 'default', scope: 'Employee', employeeId: 'emp_b', acts: ['StoreCommand'], reason: null, grantedByUserId: 'usr_1', grantedByServerAdmin: false,
  createdUtc: '2026-12-01', revokedUtc: null, revokedByUserId: null, lastUsedUtc: null, useCount: 2, active: true, ...over,
});
const show = () => render(<MemoryRouter><StandingApprovals /></MemoryRouter>);

beforeEach(() => {
  vi.clearAllMocks();
  auth.isTenantAdmin = true;
});

describe('Settings > Auto-approve', () => {
  it('says it is off by default and what turning it on allows', async () => {
    vi.mocked(enumerateStandingApprovals).mockResolvedValue(page([]));
    show();
    expect(await screen.findByText('Auto-approve is off')).toBeInTheDocument();
    expect(screen.getByText('What turning it on allows')).toBeInTheDocument();
    expect(screen.getByText(/Each request is approved at once in your name\. Nobody is asked/)).toBeInTheDocument();
    expect(screen.getByText(/It never applies while a freeze holds the work/)).toBeInTheDocument();
  });

  it('turns one on only after the person confirms what it allows', async () => {
    vi.mocked(enumerateStandingApprovals).mockResolvedValue(page([]));
    vi.mocked(createStandingApproval).mockResolvedValue(approval());
    show();
    await screen.findByText('Auto-approve is off');
    fireEvent.click(screen.getByRole('button', { name: 'Turn on auto-approve' }));
    const dialog = await screen.findByRole('dialog', { name: 'Turn on auto-approve' });
    const submit = within(dialog).getByRole('button', { name: 'Turn on' });
    expect(submit).toBeDisabled();
    await within(dialog).findByRole('option', { name: 'Builder' });
    fireEvent.change(within(dialog).getByLabelText('Employee'), { target: { value: 'emp_b' } });
    fireEvent.click(within(dialog).getByRole('checkbox', { name: 'Store commands that Armada runs later on your hosts' }));
    fireEvent.click(submit);
    const confirm = await screen.findByRole('alertdialog', { name: 'Turn on auto-approve?' });
    expect(confirm).toHaveTextContent('From now on, when Builder asks to do this, it is approved at once in your name and nobody is asked: Store commands that Armada runs later on your hosts.');
    expect(createStandingApproval).not.toHaveBeenCalled();
    fireEvent.click(within(confirm).getByRole('button', { name: 'Turn on' }));
    await waitFor(() => expect(createStandingApproval).toHaveBeenCalledWith({ scope: 'Employee', employeeId: 'emp_b', acts: ['StoreCommand'], reason: null }));
    expect(pushToast).toHaveBeenCalledWith('success', 'Auto-approve is on.');
  });

  it('lists who turned one on and revokes it', async () => {
    vi.mocked(enumerateStandingApprovals).mockResolvedValue(page([approval()]));
    vi.mocked(revokeStandingApproval).mockResolvedValue(approval({ active: false }));
    show();
    expect(await screen.findByText('Ada Admin')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Revoke' }));
    const confirm = await screen.findByRole('alertdialog', { name: 'Revoke auto-approve?' });
    fireEvent.click(within(confirm).getByRole('button', { name: 'Revoke' }));
    await waitFor(() => expect(revokeStandingApproval).toHaveBeenCalledWith('sap_1'));
  });

  it('offers no way to turn one on to somebody who is not an admin', async () => {
    auth.isTenantAdmin = false;
    vi.mocked(enumerateStandingApprovals).mockResolvedValue(page([]));
    show();
    await screen.findByText('Auto-approve is off');
    expect(screen.queryByRole('button', { name: 'Turn on auto-approve' })).toBeNull();
  });

  it('has its strings in every locale with the same placeholders', () => {
    const CALL = /\bt\(\s*'((?:[^'\\]|\\.)*)'/g;
    const TABLE = /^ {2}(?:\w+): '((?:[^'\\]|\\.)+)',?$/gm;
    const keys = new Set<string>(['Auto-approve', 'Whether the employees\' requests to run or store commands on your hosts are approved at once. Off unless an admin turns it on.']);
    for (const source of [pageSource, dialogSource, cardSource]) for (const match of source.matchAll(CALL)) keys.add(match[1].replace(/\\'/g, "'"));
    for (const match of tableSource.matchAll(TABLE)) keys.add(match[1].replace(/\\'/g, "'"));
    expect(hubSource).toContain("label: 'Auto-approve'");
    const catalog = JSON.parse(catalogSource) as I18nCatalog;
    const slots = (text: string) => (text.match(/\{\{\w+\}\}/g) ?? []).sort().join();
    const wrong: string[] = [];
    for (const { code } of catalog.supportedLocales) {
      if (code === catalog.defaultLocale) continue;
      for (const key of keys) {
        const found = catalog.locales[code]?.phrases?.[key] ?? catalog.locales[code]?.terms?.[key];
        if (found === undefined || slots(found) !== slots(key)) wrong.push(`${code}: ${key}`);
      }
    }
    expect(wrong).toEqual([]);
  });
});
