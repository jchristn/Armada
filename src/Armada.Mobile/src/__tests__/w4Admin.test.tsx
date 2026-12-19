import { act, fireEvent, screen, waitFor } from '@testing-library/react-native';
import * as client from 'armada-ai-client';
import type { Credential, TenantMetadata, UserMaster } from 'armada-ai-client/types/models';
import MoreLayout from '../app/(app)/(more)/_layout';
import ServerRoute from '../app/(app)/(more)/server';
import { userFormError, userFormValues, userPayload } from '../screens/system/UsersTab';
import { page, renderW4Routes, resetW4 } from '../test/w4';
import { rowActionTarget } from '../test/a11y';

jest.mock('armada-ai-client', () => require('../test/w4Client').autoMockClient());

const api = client as jest.Mocked<typeof client>;
const t = (text: string, params?: Record<string, string | number | null | undefined>) =>
  text.replace(/\{\{(\w+)\}\}/g, (_m, k: string) => String(params?.[k] ?? ''));

const TENANT: TenantMetadata = { id: 'ten_1', name: 'Default', active: true, isProtected: true, createdUtc: '2026-10-01T00:00:00Z', lastUpdateUtc: '2026-10-01T00:00:00Z' };
const TENANT2: TenantMetadata = { ...TENANT, id: 'ten_2', name: 'Acme', isProtected: false };
function user(over: Partial<UserMaster> = {}): UserMaster {
  return { id: 'usr_2', tenantId: 'ten_1', email: 'dev@armada', firstName: 'Dev', lastName: 'One', isAdmin: false, isTenantAdmin: false, isProtected: false, active: true, createdUtc: '2026-10-01T00:00:00Z', lastUpdateUtc: '2026-10-01T00:00:00Z', ...over };
}
const CRED: Credential = { id: 'crd_1', tenantId: 'ten_1', userId: 'usr_2', name: 'CI', bearerToken: null, kind: 'Personal', scope: null, expiresUtc: '2030-01-01T10:00:30Z', client: null, issuedBeforeUpgrade: false, lastUsedUtc: null, isProtected: false, active: true, createdUtc: '2026-10-01T00:00:00Z', lastUpdateUtc: '2026-10-01T00:00:00Z' };

const ROUTES = {
  '(more)/_layout': MoreLayout,
  '(more)/more': () => null,
  '(more)/server': ServerRoute,
};

beforeEach(async () => {
  await resetW4();
  jest.clearAllMocks();
  api.listTenants.mockResolvedValue(page([TENANT, TENANT2]) as never);
  api.listUsers.mockResolvedValue(page([user(), user({ id: 'usr_1', email: 'someone@armada', isAdmin: true })]) as never);
  api.listCredentials.mockResolvedValue(page([CRED]) as never);
  api.getProxySessionContext.mockResolvedValue(null);
});

describe('user form rules (as the dashboard)', () => {
  it('requires a password on create, matching confirmation, and the current password for your own', () => {
    const v = userFormValues(null, 'ten_1');
    expect(userFormError(t, v, true, false)).toBe('Password is required when creating a user.');
    expect(userFormError(t, { ...v, password: 'a', confirmPassword: 'b' }, true, false)).toBe('Passwords do not match.');
    expect(userFormError(t, { ...v, password: 'a', confirmPassword: 'a' }, false, true)).toBe('Enter your current password to change your own password.');
    expect(userFormError(t, { ...v }, false, true)).toBeNull();
  });

  it('sends the password only when given and the current password only for your own', () => {
    const v = { ...userFormValues(user(), 'ten_1'), password: 'pw', confirmPassword: 'pw', currentPassword: 'old', firstName: '' };
    expect(userPayload(v, true)).toMatchObject({ email: 'dev@armada', firstName: null, password: 'pw', currentPassword: 'old' });
    expect(userPayload(v, false)).not.toHaveProperty('currentPassword');
    expect(userPayload({ ...v, password: '' }, true)).not.toHaveProperty('password');
  });
});

describe('Settings hub admin tabs', () => {
  it('regular users see no Tenants or Users tabs, and their own tokens under Access', async () => {
    await renderW4Routes(ROUTES, '/server?tab=users', 'user');
    await waitFor(() => expect(screen.getByTestId('server-tab-server')).toBeTruthy());
    expect(screen.queryByTestId('server-tab-tenants')).toBeNull();
    expect(screen.queryByTestId('server-tab-users')).toBeNull();
    expect(screen.getByTestId('server-tab-access')).toBeTruthy();
  });

  it('lists the secrets of the vault by name, page by page, and offers no way to read one', async () => {
    const secret = { id: 'sec_1', tenantId: 'ten_1', name: 'npm-token', kind: 'Token', description: 'Publishes the package', hasValue: true, valuePreview: 'a1b2', location: 'Admiral', createdByUserId: null, valueSetByUserId: null, valueSetUtc: '2026-10-01T00:00:00Z', lastRevealedUtc: null, createdUtc: '2026-10-01T00:00:00Z', lastUpdateUtc: '2026-10-01T00:00:00Z' };
    api.enumerateSecrets.mockResolvedValue(page([secret, { ...secret, id: 'sec_2', name: 'old-hook', kind: 'WebhookSecret', description: null, hasValue: false, valueSetUtc: null }]) as never);
    await renderW4Routes(ROUTES, '/server?tab=vault');
    const row = await screen.findByTestId('secret-npm-token');
    expect(row).toHaveTextContent(/npm-tokenToken . Publishes the package . Value set/);
    expect(screen.getByTestId('secret-old-hook')).toHaveTextContent(/Webhook secret.*No value/);
    expect(screen.queryByText(/a1b2/)).toBeNull();
    expect(screen.getByText(/Values are never shown on a phone/)).toBeTruthy();
    expect(api.revealSecret).not.toHaveBeenCalled();
  });

  it('says when the vault is empty or could not be read', async () => {
    api.enumerateSecrets.mockRejectedValueOnce(new client.ApiError('', 500, null)).mockResolvedValue(page([]) as never);
    await renderW4Routes(ROUTES, '/server?tab=vault');
    await fireEvent.press(await screen.findByText('Retry'));
    expect(await screen.findByText('The vault holds no secrets.')).toBeTruthy();
  });

  it('tenant admins get Users and Access but not Tenants', async () => {
    await renderW4Routes(ROUTES, '/server?tab=users', 'tenantAdmin');
    await waitFor(() => expect(screen.getByTestId('user-row-usr_2')).toBeTruthy());
    expect(screen.getByTestId('server-tab-access')).toBeTruthy();
    expect(screen.queryByTestId('server-tab-tenants')).toBeNull();
  });

  it('creates a tenant and shows the generated admin password once', async () => {
    api.createTenant.mockResolvedValue({ ...TENANT2, id: 'ten_3', name: 'New', adminEmail: 'admin@armada', adminPassword: 'Gen3rated!' });
    await renderW4Routes(ROUTES, '/server?tab=tenants');
    await waitFor(() => expect(screen.getByTestId('tenant-row-ten_2')).toBeTruthy());
    await fireEvent.press(screen.getByTestId('tenants-create'));
    await waitFor(() => expect(screen.getByTestId('tenant-form-name')).toBeTruthy());
    await fireEvent.changeText(screen.getByTestId('tenant-form-name'), 'New');
    await fireEvent.changeText(screen.getByTestId('tenant-form-adminPassword'), 'short');
    await act(async () => { await fireEvent.press(screen.getByTestId('tenant-form-submit')); });
    expect(screen.getByText('Admin password must be at least 8 characters.')).toBeTruthy();
    expect(api.createTenant).not.toHaveBeenCalled();
    await fireEvent.changeText(screen.getByTestId('tenant-form-adminPassword'), '');
    await act(async () => { await fireEvent.press(screen.getByTestId('tenant-form-submit')); });
    expect(api.createTenant).toHaveBeenCalledWith({ name: 'New', active: true });
    await waitFor(() => expect(screen.getByTestId('tenant-password-once-secret')).toHaveTextContent('Gen3rated!'));
    await fireEvent.press(screen.getByTestId('tenant-password-once-done'));
    await waitFor(() => expect(screen.queryByTestId('tenant-password-once-secret')).toBeNull());
  });

  it('deletes a tenant only after typing delete', async () => {
    api.deleteTenant.mockResolvedValue(undefined as never);
    await renderW4Routes(ROUTES, '/server?tab=tenants');
    await waitFor(() => expect(screen.getByTestId('tenant-row-ten_2')).toBeTruthy());
    await fireEvent(rowActionTarget(screen.getByTestId('tenant-row-ten_2-swipe'), 'delete'), 'accessibilityAction', { nativeEvent: { actionName: 'delete' } });
    await waitFor(() => expect(screen.getByTestId('tenant-confirm-typed')).toBeTruthy());
    expect(screen.getByText(/Are you sure you wish to delete: Acme/)).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('tenant-confirm-confirm')); });
    expect(api.deleteTenant).not.toHaveBeenCalled();
    await fireEvent.changeText(screen.getByTestId('tenant-confirm-typed'), 'delete');
    await act(async () => { await fireEvent.press(screen.getByTestId('tenant-confirm-confirm')); });
    await waitFor(() => expect(api.deleteTenant).toHaveBeenCalledWith('ten_2'));
  });

  it('creates a user with the dashboard payload', async () => {
    api.createUser.mockResolvedValue(user({ id: 'usr_9', email: 'new@armada' }));
    await renderW4Routes(ROUTES, '/server?tab=users');
    await waitFor(() => expect(screen.getByTestId('user-row-usr_2')).toBeTruthy());
    await fireEvent.press(screen.getByTestId('users-create'));
    await waitFor(() => expect(screen.getByTestId('user-form-email')).toBeTruthy());
    await fireEvent.changeText(screen.getByTestId('user-form-email'), 'new@armada');
    await fireEvent.changeText(screen.getByTestId('user-form-password'), 'pw1');
    await fireEvent.changeText(screen.getByTestId('user-form-confirmPassword'), 'pw2');
    await act(async () => { await fireEvent.press(screen.getByTestId('user-form-submit')); });
    expect(screen.getByText('Passwords do not match.')).toBeTruthy();
    await fireEvent.changeText(screen.getByTestId('user-form-confirmPassword'), 'pw1');
    await act(async () => { await fireEvent.press(screen.getByTestId('user-form-submit')); });
    expect(api.createUser).toHaveBeenCalledWith(expect.objectContaining({ email: 'new@armada', password: 'pw1', tenantId: 'ten_1', isAdmin: false, active: true }));
  });

  it('shows what a token may do and never shows or creates a token', async () => {
    api.getCredentialApprovals.mockResolvedValue({ credentialId: 'crd_2', approvals: [{ kind: 'Proposal', vesselId: null, expiresUtc: null, lentByUserId: 'usr_1', lentUtc: null, lastUsedUtc: null }] } as never);
    api.listCredentials.mockResolvedValue(page([CRED, { ...CRED, id: 'crd_2', name: 'Claude Code', kind: 'Harness', userId: 'usr_1' }]) as never);
    await renderW4Routes(ROUTES, '/server?tab=access');
    await waitFor(() => expect(screen.getByTestId('credential-row-crd_2')).toBeTruthy());
    expect(screen.queryByTestId('credentials-create')).toBeNull();
    expect(screen.getAllByText('A phone never shows the token itself. Create, replace or reveal a token in the dashboard on a computer.').length).toBeGreaterThan(0);
    await fireEvent.press(screen.getByTestId('credential-row-crd_2'));
    await waitFor(() => expect(screen.getByTestId('credential-permissions')).toBeTruthy());
    expect(screen.getByText('For an agent such as Claude Code or Codex. It may do less than you: approvals stay with you unless you lend them.')).toBeTruthy();
    await waitFor(() => expect(screen.getByText('Approve proposals')).toBeTruthy());
    api.updateCredentialApprovals.mockResolvedValue({ credentialId: 'crd_2', approvals: [] } as never);
    await act(async () => { await fireEvent.press(screen.getByTestId('credential-take-back-Proposal')); });
    expect(api.updateCredentialApprovals).toHaveBeenCalledWith('crd_2', []);
    expect(api.createCredential).not.toHaveBeenCalled();
    expect(api.revealCredential).not.toHaveBeenCalled();
  });

  it('changes your own password with the checks of the dashboard', async () => {
    await renderW4Routes(ROUTES, '/server?tab=access');
    await waitFor(() => expect(screen.getByTestId('credentials-change-password')).toBeTruthy());
    await fireEvent.press(screen.getByTestId('credentials-change-password'));
    const fill = async (current: string, next: string, again: string) => {
      await fireEvent.changeText(screen.getByTestId('change-password-current'), current);
      await fireEvent.changeText(screen.getByTestId('change-password-next'), next);
      await fireEvent.changeText(screen.getByTestId('change-password-again'), again);
      await act(async () => { await fireEvent.press(screen.getByTestId('change-password-submit')); });
    };
    await fill('old-password', 'short', 'short');
    expect(screen.getByText('The new password must be at least 8 characters.')).toBeTruthy();
    await fill('old-password', 'new-password-1', 'new-password-2');
    expect(screen.getByText('The new passwords do not match.')).toBeTruthy();
    expect(api.changePassword).not.toHaveBeenCalled();
    await fill('old-password', 'new-password-1', 'new-password-1');
    expect(api.changePassword).toHaveBeenCalledWith({ CurrentPassword: 'old-password', NewPassword: 'new-password-1' });
  });

  it('a remote proxy shows the warning, and the old Credentials address opens Access', async () => {
    api.getProxySessionContext.mockResolvedValue({ selectedInstanceId: 'armada-e2e' } as never);
    const h = await renderW4Routes(ROUTES, '/server?tab=credentials');
    await waitFor(() => expect(h.getSearchParams().tab).toBe('access'));
    await waitFor(() => expect(screen.getByTestId('admin-remote-banner')).toBeTruthy());
  });
});
