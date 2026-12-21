import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { adoptCompanyStructure, ApiError, previewCompanyStructure } from 'armada-ai-client';
import type { CompanyReorganizationPlan, CompanyReorganizationStep } from 'armada-ai-client/types/models';
import CompanyStructureNotice from './CompanyStructureNotice';
import { translateTemplate } from '../../i18n/runtime';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  return { ...actual, previewCompanyStructure: vi.fn(), adoptCompanyStructure: vi.fn() };
});
vi.mock('../../context/LocaleContext', () => ({
  useLocale: () => ({ t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params) }),
}));
const auth = { isAdmin: false, isTenantAdmin: true };
vi.mock('../../context/AuthContext', () => ({ useAuth: () => auth }));

const step = (over: Partial<CompanyReorganizationStep>): CompanyReorganizationStep => ({
  kind: 'Rename', roleKey: 'ceo', employeeId: 'emp_1', employeeName: 'Ask Armada', newName: 'CEO', managerName: null, note: null, done: false, error: null, ...over,
});
const plan = (over: Partial<CompanyReorganizationPlan> = {}): CompanyReorganizationPlan => ({
  tenantId: 'default', inPlace: false, applied: false, proposalId: 'aap_1', proposalStatus: 'Pending', declined: false,
  steps: [
    step({}),
    step({ kind: 'Hire', roleKey: 'vp-engineering', employeeId: null, employeeName: 'VP Engineering', newName: null, managerName: 'CEO' }),
    step({ roleKey: 'software-engineer', employeeName: 'Worker', newName: 'Software Engineer', managerName: 'Engineering Manager' }),
    step({ kind: 'Move', roleKey: 'product-manager', employeeName: 'Product Manager', newName: null, managerName: 'VP Product' }),
    step({ kind: 'KeepName', roleKey: 'code-reviewer', employeeName: 'Gatekeeper', newName: null, managerName: 'Engineering Manager' }),
  ],
  ...over,
});
const onApplied = vi.fn();
const show = () => render(<MemoryRouter><CompanyStructureNotice onApplied={onApplied} /></MemoryRouter>);

beforeEach(() => {
  vi.resetAllMocks();
  auth.isTenantAdmin = true;
  vi.mocked(previewCompanyStructure).mockResolvedValue(plan());
});

describe('CompanyStructureNotice', () => {
  it('shows every change before it can be applied, and applies it', async () => {
    vi.mocked(adoptCompanyStructure).mockResolvedValue(plan({ applied: true, steps: plan().steps.map((s) => ({ ...s, done: true })) }));
    show();
    const apply = await screen.findByRole('button', { name: 'Reorganize' });
    expect(apply).toBeDisabled();
    expect(screen.getByRole('link', { name: /Needs You/ })).toHaveAttribute('href', '/inbox');
    fireEvent.click(screen.getByRole('button', { name: 'Show the changes' }));
    expect(screen.getAllByRole('listitem').map((item) => item.textContent)).toEqual([
      'Ask Armada becomes CEO.',
      'VP Engineering is added and reports to CEO.',
      'Worker becomes Software Engineer and reports to Engineering Manager.',
      'Product Manager reports to VP Product.',
      'Gatekeeper keeps its name and reports to Engineering Manager.',
    ]);
    fireEvent.click(apply);
    expect(await screen.findByText('Your organization now has the company structure.')).toBeInTheDocument();
    expect(onApplied).toHaveBeenCalledTimes(1);
  });

  it('says which step did not go through, and why an apply was refused', async () => {
    vi.mocked(adoptCompanyStructure).mockRejectedValueOnce(new ApiError('A freeze holds this tenant.', 409, null));
    vi.mocked(adoptCompanyStructure).mockResolvedValueOnce(plan({ applied: true, steps: [step({ error: 'A freeze holds Ask Armada.' })] }));
    show();
    fireEvent.click(await screen.findByRole('button', { name: 'Show the changes' }));
    fireEvent.click(screen.getByRole('button', { name: 'Reorganize' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('A freeze holds this tenant.');
    expect(onApplied).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole('button', { name: 'Reorganize' }));
    expect(await screen.findByText('A freeze holds Ask Armada.')).toBeInTheDocument();
  });

  it('stays available after a decline', async () => {
    vi.mocked(previewCompanyStructure).mockResolvedValue(plan({ declined: true, proposalStatus: 'Rejected' }));
    show();
    expect(await screen.findByText(/You declined this in Needs You/)).toBeInTheDocument();
    expect(screen.queryByRole('link')).not.toBeInTheDocument();
  });

  it('shows nothing when it is in place, cannot be read, or the person may not change it', async () => {
    vi.mocked(previewCompanyStructure).mockResolvedValueOnce(plan({ inPlace: true, steps: [] })).mockRejectedValueOnce(new Error('offline'));
    for (let i = 0; i < 2; i++) {
      const { container, unmount } = show();
      await waitFor(() => expect(previewCompanyStructure).toHaveBeenCalledTimes(i + 1));
      expect(container).toBeEmptyDOMElement();
      unmount();
    }
    auth.isTenantAdmin = false;
    expect(show().container).toBeEmptyDOMElement();
    expect(previewCompanyStructure).toHaveBeenCalledTimes(2);
  });
});
