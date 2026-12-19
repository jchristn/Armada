import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { Credential, Secret, SecretRevealScope } from 'armada-ai-client/types/models';
import { ApiError, createSecretReference, deleteSecret, enumerateSecrets, getRevealScope, getSecret, listReveals, revealSecret, setRevealScope, updateSecret } from 'armada-ai-client';
import RevealScopeDialog from '../components/vault/RevealScopeDialog';
import { translateTemplate } from '../i18n/runtime';
import Vault from './Vault';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  const none = { success: true, totalRecords: 0, totalMs: 1, objects: [] };
  return {
    ...actual, createSecretReference: vi.fn(), deleteSecret: vi.fn(), enumerateSecrets: vi.fn(), getRevealScope: vi.fn(), getSecret: vi.fn(), listReveals: vi.fn(), revealSecret: vi.fn(), setRevealScope: vi.fn(), updateSecret: vi.fn(),
    enumerateSecretGrants: vi.fn(async () => none), enumerateSecretUses: vi.fn(async () => none), listHarbors: vi.fn(async () => []), listRegistries: vi.fn(async () => none), listVessels: vi.fn(async () => none), enumerateEmployees: vi.fn(async () => none),
    listCredentials: vi.fn(async () => ({ ...none, totalRecords: 1, objects: [{ id: 'crd_1', name: 'release-script' }] })), listUsers: vi.fn(async () => none),
  };
});
const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params), locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '', formatDate: (v: string | null | undefined) => v ?? '', formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
const auth = { isTenantAdmin: true, isAdmin: false, user: { user: { id: 'usr_1', tenantId: 'default' } } };
vi.mock('../context/AuthContext', () => ({ useAuth: () => auth }));
vi.mock('../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));

const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;
const secret = (over: Partial<Secret> = {}): Secret => ({
  id: 'sec_1', tenantId: 'default', name: 'ci-registry', kind: 'Token', description: null, hasValue: true, valuePreview: '1234', location: 'Admiral', provider: 'Stored', harborId: null, referenceKey: null, referenceField: null, lease: null, expiresUtc: null, expiryStage: 'None', createdByUserId: 'usr_1', valueSetByUserId: 'usr_ann', valueSetUtc: '2026-12-01',
  lastRevealedUtc: null, createdUtc: '2026-12-01', lastUpdateUtc: '2026-12-01', ...over,
});
const scope = (over: Partial<SecretRevealScope> = {}): SecretRevealScope => ({ credentialId: 'crd_1', secretId: 'sec_1', tenantId: 'default', scopedByUserId: 'usr_1', scopedUtc: '', lastRevealedUtc: null, suspended: false, ...over });
const show = () => render(<MemoryRouter><Vault /></MemoryRouter>);

beforeEach(() => {
  localStorage.clear();
  vi.clearAllMocks();
  auth.isTenantAdmin = true;
  vi.mocked(enumerateSecrets).mockResolvedValue(page([secret(), secret({ id: 'sec_2', name: 'peer-key', kind: 'PeerCredential', hasValue: true })]));
  vi.mocked(getSecret).mockImplementation(async (id) => secret({ id, revealScopes: id === 'sec_1' ? [scope()] : [] }));
  vi.mocked(listReveals).mockResolvedValue(page([
    { id: 'rvl_1', subjectId: 'sec_1', revealedByUserId: 'usr_ann', reason: 'New build agent', createdUtc: '2026-12-02', tokenId: null },
    { id: 'rvl_2', subjectId: 'sec_1', revealedByUserId: 'usr_1', reason: '', createdUtc: '2026-12-03', tokenId: 'crd_1' },
    { id: 'rvl_3', subjectId: 'sec_other', revealedByUserId: 'usr_bob', reason: 'Not this one', createdUtc: '2026-12-04', tokenId: null },
  ]));
});

describe('Vault', () => {
  it('lists secrets by name and kind, who wrote each, and the tokens that can read each', async () => {
    show();
    const row = (await screen.findByText('ci-registry')).closest('tr')!;
    expect(row).toHaveTextContent('Token of another system');
    expect(row).toHaveTextContent('usr_ann');
    await waitFor(() => expect(row).toHaveTextContent('release-script'));
    expect(screen.getByText('peer-key').closest('tr')).toHaveTextContent('Credential of a peer');
  });

  it('asks for a reason, says who read it before, and shows the value for thirty seconds', async () => {
    vi.mocked(revealSecret).mockResolvedValue({ value: 'npm_secret' } as never);
    show();
    fireEvent.click(await screen.findByRole('button', { name: 'Show ci-registry' }));
    const ask = await screen.findByRole('dialog', { name: 'Show ci-registry' });
    expect(await within(ask).findByText('New build agent')).toBeInTheDocument();
    expect(within(ask).getByText('Token release-script')).toBeInTheDocument();
    expect(within(ask).queryByText('Not this one')).toBeNull();
    expect(within(ask).getByRole('button', { name: 'Show the value' })).toBeDisabled();
    fireEvent.change(within(ask).getByRole('textbox', { name: 'Reason' }), { target: { value: ' Moving the agent ' } });
    fireEvent.click(within(ask).getByRole('button', { name: 'Show the value' }));
    const shown = await screen.findByRole('dialog', { name: 'Secret: ci-registry' });
    expect(revealSecret).toHaveBeenCalledWith('sec_1', 'Moving the agent');
    expect(within(shown).getByDisplayValue('npm_secret')).toBeInTheDocument();
    expect(shown).toHaveTextContent('Hidden again in 30 seconds.');
    fireEvent.click(within(shown).getByRole('button', { name: 'Done' }));
    expect(screen.queryByDisplayValue('npm_secret')).toBeNull();
  });

  it('adds a secret and hides what is typed until asked', async () => {
    vi.mocked(createSecretReference).mockResolvedValue(secret({ name: 'smtp.password' }));
    show();
    fireEvent.click(await screen.findByRole('button', { name: '+ Secret' }));
    const form = await screen.findByRole('dialog', { name: 'Add a secret' });
    const name = within(form).getByRole('textbox', { name: /Name/ });
    fireEvent.change(name, { target: { value: 'two words' } });
    expect(name).toBeInvalid();
    fireEvent.change(name, { target: { value: 'smtp.password' } });
    const value = within(form).getByRole('textbox', { name: 'Value' });
    fireEvent.change(value, { target: { value: 'hunter2' } });
    expect(within(form).getByRole('button', { name: 'Save' })).toBeDisabled();
    fireEvent.change(value, { target: { value: 'hunter2-long' } });
    expect(value).toHaveClass('is-masked');
    fireEvent.click(within(form).getByRole('checkbox', { name: 'Show what I type' }));
    expect(value).not.toHaveClass('is-masked');
    fireEvent.change(within(form).getByRole('combobox', { name: 'Kind' }), { target: { value: 'Password' } });
    fireEvent.click(within(form).getByRole('button', { name: 'Save' }));
    await waitFor(() => expect(createSecretReference).toHaveBeenCalledWith(expect.objectContaining({ name: 'smtp.password', value: 'hunter2-long', kind: 'Password' })));
    // The value is gone with the form: not on the page, not in the address and not kept in the browser.
    await waitFor(() => expect(screen.queryByDisplayValue('hunter2-long')).toBeNull());
    expect(document.body.innerHTML + window.location.href + JSON.stringify({ ...localStorage, ...sessionStorage })).not.toContain('hunter2-long');
  });

  it('replaces a value with the day the new one expires, and says how the credential of a peer must begin', async () => {
    vi.mocked(updateSecret).mockResolvedValue(secret());
    show();
    const row = (await screen.findByText('peer-key')).closest('tr')!;
    fireEvent.click(within(row).getByRole('button', { name: 'Actions' }));
    fireEvent.click(await screen.findByText('Replace value'));
    const form = await screen.findByRole('dialog', { name: 'Replace the value of peer-key' });
    expect(form).toHaveTextContent('begins with armada_peer_.');
    fireEvent.change(within(form).getByRole('textbox', { name: /New value/ }), { target: { value: 'armada_peer_x' } });
    fireEvent.change(within(form).getByLabelText(/Expires on/), { target: { value: '2027-05-01' } });
    fireEvent.click(within(form).getByRole('button', { name: 'Replace value' }));
    await waitFor(() => expect(updateSecret).toHaveBeenCalledWith('sec_2', { value: 'armada_peer_x', expiresUtc: new Date('2027-05-01T23:59:59').toISOString() }));
  });

  it('shows names only to somebody who is no administrator', async () => {
    auth.isTenantAdmin = false;
    show();
    await screen.findByText('ci-registry');
    expect(screen.queryByRole('button', { name: /Show ci-registry|Secret/ })).toBeNull();
    expect(getSecret).not.toHaveBeenCalled();
    expect(deleteSecret).not.toHaveBeenCalled();
  });
});

describe('the secrets a token can read', () => {
  const token = { id: 'crd_1', name: 'release-script' } as Credential;

  it('starts from what it reads now and saves the ticks', async () => {
    vi.mocked(getRevealScope).mockResolvedValue({ credentialId: 'crd_1', secrets: [scope({ suspended: true })] });
    vi.mocked(setRevealScope).mockResolvedValue({ credentialId: 'crd_1', secrets: [] });
    const saved = vi.fn();
    render(<RevealScopeDialog credential={token} onClose={() => {}} onSaved={saved} />);
    const dialog = await screen.findByRole('dialog', { name: 'Secrets that release-script can read' });
    expect(await within(dialog).findByRole('checkbox', { name: 'ci-registry' })).toBeChecked();
    expect(dialog).toHaveTextContent('is no longer an administrator');
    fireEvent.click(within(dialog).getByRole('checkbox', { name: 'peer-key' }));
    fireEvent.click(within(dialog).getByRole('button', { name: 'Save: it reads 2 secrets' }));
    await waitFor(() => expect(setRevealScope).toHaveBeenCalledWith('crd_1', ['sec_1', 'sec_2']));
    await waitFor(() => expect(saved).toHaveBeenCalled());
  });

  it('says why it cannot load', async () => {
    vi.mocked(getRevealScope).mockRejectedValue(new ApiError('Only an administrator may do this.', 403, null));
    render(<RevealScopeDialog credential={token} onClose={() => {}} onSaved={() => {}} />);
    expect(await screen.findByText('Only an administrator may do this.')).toBeInTheDocument();
  });
});
