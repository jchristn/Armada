import AsyncStorage from '@react-native-async-storage/async-storage';
import * as SecureStore from 'expo-secure-store';
import { act, render, renderHook, screen, userEvent, waitFor } from '@testing-library/react-native';
import type { ReactNode } from 'react';
import * as client from 'armada-ai-client';
import type { WhoAmIResult } from 'armada-ai-client/types/models';
import { AuthProvider, useAuth } from '../auth/AuthContext';
import { SignInStalledError } from '../auth/deadline';
import { savedCredentialsKey } from '../auth/savedCredentials';
import { SignInScreen } from '../screens/SignInScreen';
import { PREF_KEYS } from '../storage/prefs';
import { tokenKey } from '../storage/secure';
import type { ServerProfile } from '../profiles/types';
import { LocaleProvider } from '../i18n/LocaleContext';
import { ThemeProvider } from '../theme/ThemeContext';

jest.mock('armada-ai-client', () => require('../test/mockClient').clientMockFactory());

/**
 * A sign-in never waits forever. The device's secure storage answers each call on one queue that a biometric read can hold
 * (and that never answers when the read waits for a prompt that is not shown), so every local step of a sign-in has a
 * deadline: the steps a session needs fail with a clear error, the optional ones (saving the password, the elevation
 * secret, the old session's cleanup) are given up and the sign-in goes on.
 */

const api = client as jest.Mocked<typeof client>;
const store = SecureStore as unknown as { __store: Map<string, string>; setItemAsync: jest.Mock; getItemAsync: jest.Mock; deleteItemAsync: jest.Mock };

const ME = { tenant: { id: 'ten_1', name: 'Default' }, user: { id: 'usr_1', email: 'admin@armada', isAdmin: true }, passwordChangeRequired: false } as unknown as WhoAmIResult;
const DRAFT = { name: 'Local', url: 'http://10.0.2.2:44010', kind: 'Direct' as const, biometricUnlock: false };
const STEP_MS = 50;
const never = () => new Promise<never>(() => undefined);

function wrapper({ children }: { children: ReactNode }) {
  return <AuthProvider signInStepTimeoutMs={STEP_MS} biometricReadTimeoutMs={STEP_MS}>{children}</AuthProvider>;
}

async function mountWithProfile() {
  const hook = await renderHook(() => useAuth(), { wrapper });
  await waitFor(() => expect(hook.result.current.status).not.toBe('loading'));
  await act(async () => { await hook.result.current.saveProfile(DRAFT); });
  return hook;
}

/** Make the secure-store calls on `key` never settle (the storage queue is held). */
function hold(method: 'setItemAsync' | 'getItemAsync' | 'deleteItemAsync', key: (k: string) => boolean) {
  const real = store[method].getMockImplementation()!;
  store[method].mockImplementation((k: string, ...rest: unknown[]) => (key(k) ? never() : real(k, ...rest)));
  return () => store[method].mockImplementation(real);
}

const realFetch = globalThis.fetch;
const fetchMock = jest.fn();
let releases: (() => void)[] = [];

beforeEach(async () => {
  await AsyncStorage.clear();
  store.__store.clear();
  jest.clearAllMocks();
  api.whoami.mockResolvedValue(ME);
  fetchMock.mockReset();
  fetchMock.mockResolvedValue({ ok: true, status: 204, text: async () => '' });
  globalThis.fetch = fetchMock as unknown as typeof fetch;
});

afterEach(() => {
  releases.forEach((release) => release());
  releases = [];
  globalThis.fetch = realFetch;
});

describe('every local step of a sign-in settles', () => {
  it('a token that cannot be stored fails the sign-in with a clear error, and its session is ended on the server', async () => {
    const { result } = await mountWithProfile();
    const id = result.current.activeProfile!.id;
    releases.push(hold('setItemAsync', (k) => k === tokenKey(id)));
    await act(async () => {
      await expect(result.current.login('tok_new', { method: 'password', email: 'admin@armada', tenantId: 'ten_1' })).rejects.toBeInstanceOf(SignInStalledError);
    });
    expect(result.current.status).toBe('signedOut');
    expect(result.current.sessionToken).toBeNull();
    expect(api.setAuthToken).toHaveBeenLastCalledWith(null);
    // The session the server opened is not left behind for a token this device could not keep.
    await waitFor(() => expect(fetchMock).toHaveBeenCalledWith('http://10.0.2.2:44010/api/v1/account/session', expect.objectContaining({ method: 'DELETE', headers: expect.objectContaining({ 'X-Token': 'tok_new' }) })));
  });

  it('a session that a sign-in replaces, which cannot be read, does not hold the sign-in up', async () => {
    const { result } = await mountWithProfile();
    const id = result.current.activeProfile!.id;
    releases.push(hold('getItemAsync', (k) => k === tokenKey(id)));
    await act(async () => { await result.current.login('tok_new', { method: 'token' }); });
    expect(result.current.status).toBe('signedIn');
    expect(store.__store.get(tokenKey(id))).toBe('tok_new');
  });

  it('a removal of the old session that does not answer does not hold the sign-in up', async () => {
    const { result } = await mountWithProfile();
    releases.push(hold('deleteItemAsync', () => true));
    await act(async () => { await result.current.login('tok_new', { method: 'token' }); });
    expect(result.current.status).toBe('signedIn');
  });

  it('an elevation secret that cannot be stored is given up; the sign-in goes on', async () => {
    const { result } = await mountWithProfile();
    releases.push(hold('setItemAsync', (k) => k.startsWith('armada.elevation.')));
    await act(async () => {
      await result.current.login('tok_new', { method: 'password', email: 'admin@armada', tenantId: 'ten_1', elevation: { secret: 's'.repeat(64), prompt: 'Confirm' } });
    });
    expect(result.current.status).toBe('signedIn');
  });

  it('a password that cannot be saved is given up; the sign-in goes on without a saved password', async () => {
    const { result } = await mountWithProfile();
    const id = result.current.activeProfile!.id;
    releases.push(hold('setItemAsync', (k) => k === savedCredentialsKey(id, 'admiral')));
    await act(async () => {
      await result.current.login(
        'tok_new',
        { method: 'password', email: 'admin@armada', tenantId: 'ten_1', tenantName: 'Default' },
        { password: 'pw', save: true, canSave: true, prompt: 'Save' },
      );
    });
    expect(result.current.status).toBe('signedIn');
    expect(result.current.activeProfile?.savedSignIn ?? null).toBeNull();
  });

  it('a profile list that cannot be written does not hold the sign-in up', async () => {
    const { result } = await mountWithProfile();
    const realSetItem = AsyncStorage.setItem;
    AsyncStorage.setItem = () => never();
    releases.push(() => { AsyncStorage.setItem = realSetItem; });
    await act(async () => { await result.current.login('tok_new', { method: 'token' }); });
    expect(result.current.status).toBe('signedIn');
  });
});

describe('a saved password whose biometric prompt never answers', () => {
  it('counts as a failed check instead of holding the sign-in, and the password stays saved', async () => {
    const { result } = await mountWithProfile();
    const id = result.current.activeProfile!.id;
    await act(async () => {
      await result.current.login('tok_1', { method: 'password', email: 'admin@armada', tenantId: 'ten_1', tenantName: 'Default' }, { password: 'pw', save: true, canSave: true, prompt: 'Save' });
    });
    expect(result.current.activeProfile?.savedSignIn).toBeTruthy();
    releases.push(hold('getItemAsync', (k) => k === savedCredentialsKey(id, 'admiral')));
    let read: unknown = null;
    await act(async () => { read = await result.current.readSavedPassword('Sign in'); });
    expect(read).toEqual({ status: 'failed' });
    expect(result.current.activeProfile?.savedSignIn).toBeTruthy();
  });
});

describe('the sign-in screen', () => {
  const PROFILE: ServerProfile = {
    id: 'prf_test', name: 'Local Admiral', kind: 'Direct', url: 'http://10.0.2.2:44010', signInMethod: 'password',
    biometricUnlock: false, lastEmail: null, lastTenantId: null, lastTenantName: null, lastUserEmail: null, createdUtc: '2026-10-07T00:00:00Z',
  };

  function Providers({ children }: { children: ReactNode }) {
    return (
      <ThemeProvider>
        <AuthProvider signInStepTimeoutMs={STEP_MS}>
          <LocaleProvider serverUrl={null} bundledCatalog={() => ({ defaultLocale: 'en', supportedLocales: [], locales: {} })}>{children}</LocaleProvider>
        </AuthProvider>
      </ThemeProvider>
    );
  }

  it('stops spinning and says what happened when the device cannot keep the session', async () => {
    const user = userEvent.setup();
    await AsyncStorage.setItem(PREF_KEYS.profiles, JSON.stringify([PROFILE]));
    await AsyncStorage.setItem(PREF_KEYS.activeProfile, JSON.stringify(PROFILE.id));
    api.lookupTenants.mockResolvedValue({ tenants: [{ id: 'ten_1', name: 'Default' }], totalRecords: 1 });
    api.authenticate.mockResolvedValue({ success: true, token: 'tok_pw' } as never);
    releases.push(hold('setItemAsync', (k) => k === tokenKey(PROFILE.id)));
    await render(<SignInScreen />, { wrapper: Providers });
    await screen.findByText('Local Admiral');
    await user.type(screen.getByTestId('sign-in-email'), 'admin@armada');
    await user.press(screen.getByTestId('sign-in-continue'));
    await screen.findByTestId('sign-in-password');
    await user.type(screen.getByTestId('sign-in-password'), 'password');
    await user.press(screen.getByTestId('sign-in-submit'));
    expect(await screen.findByText('This device did not finish signing in. Try again. If it keeps happening, restart the app.')).toBeTruthy();
    expect(screen.getByTestId('sign-in-submit')).toHaveTextContent('Sign In');
  });
});
