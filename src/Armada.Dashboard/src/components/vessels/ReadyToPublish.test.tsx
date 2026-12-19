import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getVesselReleaseSettings, getVesselRemoteProtection, listFleetDependencies, listOutwardPosts, listRegistries, listToolchains, previewAuthority, previewRelease, scanFleetDependencies, startRelease, updateVessel, updateVesselReleaseSettings } from 'armada-ai-client';
import type { PackageRegistry, ReleasePreview, Vessel } from 'armada-ai-client/types/models';
import { translateTemplate } from '../../i18n/runtime';
import OutwardPosts from '../activity/OutwardPosts';
import FleetDependencies from './FleetDependencies';
import ReadyToPublish from './ReadyToPublish';
import ReleaseSettingsCard from './ReleaseSettingsCard';

vi.mock('armada-ai-client', async (importOriginal) => {
  const none = vi.fn(async () => ({ success: true, totalRecords: 0, totalMs: 1, objects: [] }));
  return {
    ...await importOriginal<typeof import('armada-ai-client')>(), enumerateEmployees: none, listVessels: none, getVesselReleaseSettings: vi.fn(), getVesselRemoteProtection: vi.fn(), listFleetDependencies: vi.fn(), listOutwardPosts: vi.fn(), listRegistries: vi.fn(),
    listToolchains: vi.fn(), previewAuthority: vi.fn(), previewRelease: vi.fn(), scanFleetDependencies: vi.fn(), startRelease: vi.fn(), updateVessel: vi.fn(), updateVesselReleaseSettings: vi.fn(),
  };
});
const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params), locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '', formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../../lib/useEmployeeNames', () => ({ useEmployeeNames: () => () => 'Rhea', useEmployeeName: () => 'Rhea' }));
vi.mock('../../lib/useUserNames', () => ({ useUserNames: () => () => 'Ann' }));
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));

const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;
const vessel = { id: 'vsl_1', name: 'shared-lib', releasePublisher: 'Agent', releaseWorkflow: null, hasGitHubTokenOverride: true, gitHubTokenOverride: null, landingMode: 'MergeQueue' } as unknown as Vessel;
const registry = { id: 'reg_1', name: 'nuget.org', kind: 'NuGet', enabled: true, secretId: 'sec_1', packages: [{ registryId: 'reg_1', vesselId: 'vsl_1', package: 'Acme.Core', artifactPattern: '*.nupkg' }] } as unknown as PackageRegistry;
const preview = (over: Partial<ReleasePreview> = {}): ReleasePreview => ({
  vesselId: 'vsl_1', employeeId: 'emp_1', verifierEmployeeId: 'emp_2', tagName: 'v2.0.0', firstRelease: false, permanenceNote: 'x', containment: 'x', ready: false, commands: [{ stage: 'BuildAndTest', label: 'Package', command: 'dotnet pack' }],
  packages: [{ approvalId: '', ordinal: 0, kind: 'Package', label: 'Acme.Core', detail: null, reference: 'reg_1' }], files: [], secrets: [], dependents: [], conditions: [
    { condition: 'PublishAuthority', registryId: 'reg_1', holds: false, message: 'The employee emp_1 does not hold Publish.' }, { condition: 'RegistryGrant', registryId: 'reg_1', holds: false, message: 'The employee has no secret grant.' }, { condition: 'RegistryUsable', registryId: 'reg_1', holds: true, message: '' },
  ], proposal: { version: '2.0.0', currentVersion: '1.3.0', commitHash: '7df37a45c9bd', totalChanges: 1, changes: [], reason: '', alternatives: [] }, ...over,
} as unknown as ReleasePreview);
const settings = { vesselId: 'vsl_1', tenantId: 'default', tagPattern: 'v{version}', smokeCommand: null, changelogPath: null, guardVersions: true, lastUpdateUtc: '', locations: [] };

beforeEach(() => {
  vi.clearAllMocks();
  vi.mocked(listRegistries).mockResolvedValue(page([registry]));
  vi.mocked(listToolchains).mockResolvedValue(page([]));
  vi.mocked(getVesselReleaseSettings).mockResolvedValue(settings as never);
  vi.mocked(getVesselRemoteProtection).mockRejectedValue(new Error('no'));
  vi.mocked(previewAuthority).mockRejectedValue(new Error('no'));
  vi.mocked(previewRelease).mockResolvedValue(preview());
});

describe('ReadyToPublish', () => {
  it('links every missing line to the screen that fixes it', async () => {
    render(<MemoryRouter><ReadyToPublish vessel={vessel} /></MemoryRouter>);
    expect(await screen.findByRole('link', { name: 'Let it publish' })).toHaveAttribute('href', expect.stringContaining('/employees/emp_1?tab=authority&give=Publish&registry=reg_1'));
    expect(screen.getByRole('link', { name: 'Give it the key' })).toHaveAttribute('href', expect.stringContaining('secret=sec_1'));
    expect(screen.getByRole('link', { name: 'Open the release settings' })).toHaveAttribute('href', '/vessels/vsl_1#release-settings');
    expect(screen.getByText('nuget.org can be used.')).toBeInTheDocument();
  });

  it('does not lecture a vessel that publishes nothing', async () => {
    vi.mocked(listRegistries).mockResolvedValue(page([]));
    render(<MemoryRouter><ReadyToPublish vessel={vessel} /></MemoryRouter>);
    expect(await screen.findByText(/This vessel publishes to no registry yet/)).toBeInTheDocument();
    expect(previewRelease).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole('button', { name: 'Check what is missing' }));
    await waitFor(() => expect(previewRelease).toHaveBeenCalled());
  });

  it('starts a release only when everything holds, and a dry run before that', async () => {
    render(<MemoryRouter><ReadyToPublish vessel={vessel} /></MemoryRouter>);
    fireEvent.click(await screen.findByRole('button', { name: 'Start a release' }));
    const dry = await screen.findByRole('button', { name: 'Start a dry run' });
    await waitFor(() => expect(dry).toBeEnabled());
    expect(screen.getByRole('button', { name: 'Start the release' })).toBeDisabled();
    expect(screen.getAllByText('What cannot be undone').length).toBeGreaterThan(0);
    vi.mocked(startRelease).mockResolvedValue({ releaseId: 'rel_1' } as never);
    fireEvent.click(dry);
    await waitFor(() => expect(startRelease).toHaveBeenCalledWith(expect.objectContaining({ vesselId: 'vsl_1', dryRun: true })));
  });
});

describe('ReleaseSettingsCard', () => {
  it('saves the workflow on the vessel without sending its token back', async () => {
    const saved = vi.fn();
    render(<MemoryRouter><ReleaseSettingsCard vessel={vessel} canManage onSaved={saved} /></MemoryRouter>);
    fireEvent.click(await screen.findByRole('button', { name: 'Edit' }));
    fireEvent.click(screen.getByRole('radio', { name: /A workflow that Armada starts/ }));
    expect(screen.getByRole('button', { name: 'Save' })).toBeDisabled();
    fireEvent.change(screen.getByRole('textbox', { name: 'Workflow file' }), { target: { value: 'release.yml' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    await waitFor(() => expect(saved).toHaveBeenCalled());
    const sent = vi.mocked(updateVessel).mock.calls[0][1];
    expect(sent).toMatchObject({ releasePublisher: 'WorkflowDispatch', releaseWorkflow: 'release.yml', landingMode: 'MergeQueue' });
    expect(sent).not.toHaveProperty('gitHubTokenOverride');
    expect(updateVesselReleaseSettings).toHaveBeenCalledWith('vsl_1', expect.objectContaining({ tagPattern: 'v{version}', locations: [] }));
  });
});

describe('what a fleet and its employees do outside one repository', () => {
  it('lists who uses what, and names a repository that could not be read', async () => {
    vi.mocked(listFleetDependencies).mockResolvedValue(page([{ vesselId: 'vsl_2', vesselName: 'billing', ecosystem: 'NuGet', packageName: 'Acme.Core', versionSpec: '1.3.0', manifestPath: 'a.csproj', publisherVesselId: 'vsl_1', publisherVesselName: 'shared-lib', inCycle: true, scannedUtc: '' }]));
    vi.mocked(scanFleetDependencies).mockResolvedValue({ fleetId: 'flt_1', scanned: 1, packages: 1, dependencies: 1, unread: ['mobile: no repository'] });
    render(<MemoryRouter><FleetDependencies fleetId="flt_1" /></MemoryRouter>);
    const row = (await screen.findByRole('link', { name: 'billing' })).closest('tr')!;
    expect(row).toHaveTextContent('Acme.Core');
    expect(row).toHaveTextContent('Each needs the other, so a person updates it.');
    fireEvent.click(screen.getByRole('button', { name: 'Read them again' }));
    expect(await screen.findByText('mobile: no repository')).toBeInTheDocument();
  });

  it('shows each outward post with its text and who let it out', async () => {
    const post = { id: 'owp_1', kind: 'IssueComment', channel: 'github:acme/core/issues', target: '#4', text: 'Fixed in 2.0.0.', redacted: true, state: 'Posted', url: 'https://github.com/x', employeeId: 'emp_1', employeeName: 'Rhea', afterUntrusted: true, userId: null, createdUtc: '', message: null, releaseId: null };
    vi.mocked(listOutwardPosts).mockResolvedValue(page([post, { ...post, id: 'owp_2', userId: 'usr_1', text: 'Thank you.', redacted: false }]));
    render(<MemoryRouter><OutwardPosts /></MemoryRouter>);
    const own = (await screen.findByText('Fixed in 2.0.0.')).closest('tr')!;
    expect(own).toHaveTextContent('Its permission to post');
    expect(own).toHaveTextContent('taken out before it was sent');
    expect(screen.getByText('Thank you.').closest('tr')).toHaveTextContent('Approved by Ann');
  });
});
