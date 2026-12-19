import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { enumerateSecrets, grantSecret, listRegistries, listVessels, previewSecretGrant } from 'armada-ai-client';
import { translateTemplate } from '../../i18n/runtime';
import GrantSecretDialog from './GrantSecretDialog';

vi.mock('armada-ai-client', async (importOriginal) => ({
  ...await importOriginal<typeof import('armada-ai-client')>(), enumerateSecrets: vi.fn(), grantSecret: vi.fn(), listRegistries: vi.fn(), listVessels: vi.fn(), previewSecretGrant: vi.fn(),
  listHarbors: vi.fn(async () => []), listEmployeeToolGrants: vi.fn(async () => ({ grants: [] })),
}));
const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params), locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '', formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));

const page = (objects: unknown[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;
const preview = (over = {}) => ({
  grant: null, summary: '', refusal: null, receivingRuns: 1, later: '', warnings: ['Lower-trust captains share that computer.'], warningKeys: [''],
  runs: [{ missionId: 'msn_1', title: 'Publish the library', vesselName: 'shared-lib', withheld: null, message: null }, { missionId: 'msn_2', title: 'Other work', vesselName: 'billing', withheld: 'Vessel', message: 'Another vessel.' }],
  containment: { level: 'SharedAccount', protects: 'Nothing here stops a captain that sets out to bypass Armada.', protectsKey: '', reason: 'Same account.', reasonKey: '', reasonParams: null, recommendation: null, recommendationKey: null }, ...over,
}) as never;
const granted = vi.fn();
const show = () => render(<MemoryRouter><GrantSecretDialog employee={{ id: 'emp_1', name: 'Rhea' }} start={{ employeeId: 'emp_1', secretId: 'sec_1', vesselIds: ['vsl_1'] }} onClose={() => {}} onGranted={granted} /></MemoryRouter>);

beforeEach(() => {
  vi.clearAllMocks();
  vi.mocked(enumerateSecrets).mockResolvedValue(page([{ id: 'sec_1', name: 'ci-nuget', kind: 'RegistryKey', location: 'Admiral', harborId: null, hasValue: true }]));
  vi.mocked(listVessels).mockResolvedValue(page([{ id: 'vsl_1', name: 'shared-lib' }]));
  vi.mocked(listRegistries).mockResolvedValue(page([{ id: 'reg_1', name: 'nuget.org', kind: 'NuGet', secretId: 'sec_1', packages: [] }]));
  vi.mocked(previewSecretGrant).mockResolvedValue(preview());
});

describe('GrantSecretDialog', () => {
  it('warns and says what protects the value before it can be given', async () => {
    show();
    const give = await screen.findByRole('button', { name: 'I understand, give it' });
    expect(screen.getByText('Lower-trust captains share that computer.')).toBeInTheDocument();
    expect(screen.getByRole('note')).toHaveTextContent('Nothing here stops a captain that sets out to bypass Armada.');
    expect(screen.getByRole('link', { name: 'Publish the library' })).toBeInTheDocument();
    expect(grantSecret).not.toHaveBeenCalled();
    vi.mocked(grantSecret).mockResolvedValue({ id: 'sgr_1' } as never);
    await waitFor(() => expect(give).toBeEnabled());
    fireEvent.click(give);
    await waitFor(() => expect(granted).toHaveBeenCalledWith({ id: 'sgr_1' }));
    expect(grantSecret).toHaveBeenCalledWith(expect.objectContaining({ employee: 'emp_1', secret: 'sec_1', variableName: 'NUGET_API_KEY', scopes: [{ kind: 'Vessel', value: 'vsl_1' }, { kind: 'Registry', value: 'reg_1' }] }));
  });

  it('does not offer to give what the server would refuse', async () => {
    vi.mocked(previewSecretGrant).mockResolvedValue(preview({ refusal: 'Rhea works elsewhere.', warnings: [], warningKeys: [] }));
    show();
    expect(await screen.findByText('Rhea works elsewhere.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Give it' })).toBeDisabled();
  });
});
