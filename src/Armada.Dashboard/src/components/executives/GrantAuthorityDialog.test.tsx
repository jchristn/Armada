import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { listFleets, listRegistries, listVessels, previewAuthority } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { translateTemplate } from '../../i18n/runtime';
import GrantAuthorityDialog from './GrantAuthorityDialog';

vi.mock('armada-ai-client', async (importOriginal) => ({ ...await importOriginal<typeof import('armada-ai-client')>(), grantAuthority: vi.fn(), listFleets: vi.fn(), listRegistries: vi.fn(), listVessels: vi.fn(), previewAuthority: vi.fn() }));
const localeValue = { t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params), locale: 'en' };
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const page = (objects: unknown[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;

describe('GrantAuthorityDialog', () => {
  it('offers vessels and registries for publishing, never a whole fleet', async () => {
    vi.mocked(listFleets).mockResolvedValue(page([{ id: 'flt_1', name: 'Core fleet' }]));
    vi.mocked(listVessels).mockResolvedValue(page([{ id: 'vsl_1', name: 'shared-lib' }]));
    vi.mocked(listRegistries).mockResolvedValue(page([{ id: 'reg_1', name: 'nuget.org' }]));
    vi.mocked(previewAuthority).mockRejectedValue(new Error('no'));
    render(<GrantAuthorityDialog employee={{ id: 'emp_1', name: 'Rhea' } as Employee} kind="Publish" registryId="reg_1" onClose={() => {}} onGranted={() => {}} />);
    fireEvent.click(screen.getByRole('radio', { name: 'Only the ones I choose' }));
    expect(screen.getByRole('button', { name: 'Give permission' })).toBeDisabled();
    fireEvent.click(await screen.findByRole('checkbox', { name: 'shared-lib' }));
    expect(screen.queryByText('Core fleet')).toBeNull();
    await waitFor(() => expect(previewAuthority).toHaveBeenLastCalledWith('emp_1', { drafts: [expect.objectContaining({ kind: 'Publish', scopes: [{ kind: 'Vessel', value: 'vsl_1' }, { kind: 'Registry', value: 'reg_1' }] })] }));
  });
});
