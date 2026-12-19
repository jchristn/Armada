import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { enumerateChatConnections, enumerateChatLinks, listFleets, listRegistries, listVessels, previewAuthority } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { translateTemplate } from '../../i18n/runtime';
import GrantAuthorityDialog from './GrantAuthorityDialog';

vi.mock('armada-ai-client', async (importOriginal) => ({ ...await importOriginal<typeof import('armada-ai-client')>(), enumerateChatConnections: vi.fn(), enumerateChatLinks: vi.fn(), grantAuthority: vi.fn(), listFleets: vi.fn(), listRegistries: vi.fn(), listVessels: vi.fn(), previewAuthority: vi.fn() }));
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

  it('gives writing first in a chat channel by name and pace, and never offers a channel that outsiders read', async () => {
    for (const list of [listFleets, listVessels, listRegistries]) vi.mocked(list).mockResolvedValue(page([]));
    vi.mocked(enumerateChatConnections).mockResolvedValue(page([{ id: 'chc_1', name: 'acme' }]));
    vi.mocked(enumerateChatLinks).mockResolvedValue(page([{ id: 'chl_1', connectionId: 'chc_1', channelId: 'C1', channelName: 'builds' }, { id: 'chl_2', connectionId: 'chc_1', channelId: 'C2', channelName: 'partners', hasOutsidePeople: true }]));
    vi.mocked(previewAuthority).mockRejectedValue(new Error('no'));
    render(<GrantAuthorityDialog employee={{ id: 'emp_1', name: 'Rhea' } as Employee} kind="UseChat" onClose={() => {}} onGranted={() => {}} />);
    fireEvent.click(await screen.findByRole('checkbox', { name: '#builds (acme)' }));
    expect(screen.queryByText('#partners (acme)')).toBeNull();
    expect(screen.getByText('Every linked channel of acme')).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText('Most posts an hour in each channel (optional)'), { target: { value: '3' } });
    await waitFor(() => expect(previewAuthority).toHaveBeenLastCalledWith('emp_1', { drafts: [expect.objectContaining({ kind: 'UseChat', ratePerHour: 3, scopes: [{ kind: 'Channel', value: 'chl_1' }] })] }));
  });
});
