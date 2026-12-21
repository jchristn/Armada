import { render, screen } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { previewCompanyStructure } from 'armada-ai-client';
import type { CompanyReorganizationPlan } from 'armada-ai-client/types/models';
import CompanyStructureRequest from './CompanyStructureRequest';
import { translateTemplate } from '../../i18n/runtime';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  return { ...actual, previewCompanyStructure: vi.fn() };
});
vi.mock('../../context/LocaleContext', () => ({
  useLocale: () => ({ t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params) }),
}));

const plan: CompanyReorganizationPlan = {
  tenantId: 'default', inPlace: false, applied: false, proposalId: 'aap_1', proposalStatus: 'Pending', declined: false,
  steps: [{ kind: 'Rename', roleKey: 'software-engineer', employeeId: 'emp_1', employeeName: 'Worker', newName: 'Software Engineer', managerName: 'Engineering Manager', note: null, done: false, error: null }],
};

describe('CompanyStructureRequest', () => {
  beforeEach(() => { vi.resetAllMocks(); });

  it('lists each change as a sentence of its own', async () => {
    vi.mocked(previewCompanyStructure).mockResolvedValue(plan);
    render(<CompanyStructureRequest text="stored" />);
    expect((await screen.findByRole('listitem')).textContent).toBe('Worker becomes Software Engineer and reports to Engineering Manager.');
    expect(screen.queryByText('stored')).toBeNull();
  });

  it('keeps the stored text when the changes cannot be read', async () => {
    vi.mocked(previewCompanyStructure).mockRejectedValue(new Error('offline'));
    render(<CompanyStructureRequest text="stored" />);
    expect(await screen.findByText('stored')).toBeTruthy();
  });
});
