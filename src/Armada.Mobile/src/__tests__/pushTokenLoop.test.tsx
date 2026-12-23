import AsyncStorage from '@react-native-async-storage/async-storage';
import * as SecureStore from 'expo-secure-store';
import * as Notifications from 'expo-notifications';
import { act, render, waitFor } from '@testing-library/react-native';
import { useEffect, type ReactNode } from 'react';
import * as client from 'armada-ai-client';
import type { I18nCatalog } from '@dashboard/i18n/catalog';
import type { WhoAmIResult } from 'armada-ai-client/types/models';
import type { ServerSession } from '../api/serverSession';
import { AuthProvider, useAuth, type AuthState } from '../auth/AuthContext';
import { LocaleProvider } from '../i18n/LocaleContext';
import { ApprovalsProvider } from '../notifications/ApprovalsContext';
import { NotificationProvider } from '../notifications/NotificationContext';
import { PushProvider, createPushAuthHooks, defaultPushDeps, usePush, type PushDeps, type PushState } from '../push/PushContext';
import type { PushApi } from '../push/pushApi';
import { PUSH_CATEGORIES, type PushDevice } from '../push/types';
import { SocketProvider } from '../socket/SocketContext';
import { ThemeProvider } from '../theme/ThemeContext';

/**
 * The real push adapter (src/push/native.ts, nativeAdapter.ts) against an expo-notifications that behaves like the iOS
 * module: every native device-token request (getDevicePushTokenAsync, which getExpoPushTokenAsync makes unless it is
 * given the device token) emits the push-token event to every listener, and each Expo token request reads and writes
 * the library's own Keychain items. A token listener that asks for the Expo token again feeds itself: an endless chain
 * of Keychain calls that starves every other native call (sign-in, sign-out).
 */

jest.mock('armada-ai-client', () => require('../test/askFixtures').askClientMockFactory());
jest.mock('expo-router', () => ({ useRouter: () => ({ push: jest.fn() }) }));
jest.mock('expo-constants', () => ({ __esModule: true, default: { expoConfig: { version: '1.0.0', extra: { eas: { projectId: 'prj-test' } } } } }));

type MockTokenListener = (mockToken: { type: string; data: string }) => void;

jest.mock('expo-notifications', () => {
  const listeners = new Set<MockTokenListener>();
  const counts = { deviceToken: 0, expoToken: 0, libraryKeychain: 0 };
  const DEVICE_TOKEN = 'apns-device-token';
  async function getDevicePushTokenAsync() {
    counts.deviceToken += 1;
    // didRegisterForRemoteNotifications: the promise resolves, then the event goes to every listener.
    setTimeout(() => { for (const l of [...listeners]) l({ type: 'ios', data: DEVICE_TOKEN }); }, 0);
    return { type: 'ios', data: DEVICE_TOKEN };
  }
  return {
    IosAuthorizationStatus: { NOT_DETERMINED: 0, DENIED: 1, AUTHORIZED: 2, PROVISIONAL: 3, EPHEMERAL: 4 },
    AndroidImportance: { HIGH: 4, DEFAULT: 3 },
    getPermissionsAsync: jest.fn(async () => ({ granted: true, status: 'granted', canAskAgain: true })),
    requestPermissionsAsync: jest.fn(async () => ({ granted: true, status: 'granted', canAskAgain: true })),
    getDevicePushTokenAsync: jest.fn(getDevicePushTokenAsync),
    getExpoPushTokenAsync: jest.fn(async (options: { devicePushToken?: { data: string } } = {}) => {
      counts.expoToken += 1;
      if (!options.devicePushToken) await getDevicePushTokenAsync();
      // Installation id read, registration info read, delete and add (setAutoServerRegistrationEnabledAsync).
      counts.libraryKeychain += 4;
      return { type: 'expo', data: 'ExponentPushToken[one]' };
    }),
    addPushTokenListener: jest.fn((listener: MockTokenListener) => {
      listeners.add(listener);
      return { remove: () => { listeners.delete(listener); } };
    }),
    setNotificationHandler: jest.fn(),
    setNotificationCategoryAsync: jest.fn(async () => undefined),
    setNotificationChannelAsync: jest.fn(async () => undefined),
    setBadgeCountAsync: jest.fn(async () => true),
    addNotificationResponseReceivedListener: jest.fn(() => ({ remove: jest.fn() })),
    addNotificationReceivedListener: jest.fn(() => ({ remove: jest.fn() })),
    getPresentedNotificationsAsync: jest.fn(async () => []),
    dismissNotificationAsync: jest.fn(async () => undefined),
    getLastNotificationResponse: jest.fn(() => null),
    clearLastNotificationResponse: jest.fn(),
    __counts: counts,
    __emit: (data: string) => { for (const l of [...listeners]) l({ type: 'ios', data }); },
  };
});

const api = client as jest.Mocked<typeof client>;
const secure = SecureStore as jest.Mocked<typeof SecureStore> & { __store: Map<string, string> };
const notifications = Notifications as unknown as { __counts: { deviceToken: number; expoToken: number; libraryKeychain: number }; __emit: (data: string) => void };

const EMPTY_CATALOG: I18nCatalog = { defaultLocale: 'en', supportedLocales: [], locales: {} };
const ME = { tenant: { id: 'ten_1', name: 'Default' }, user: { id: 'usr_1', email: 'admin@armada', isAdmin: true, isTenantAdmin: true }, passwordChangeRequired: false } as unknown as WhoAmIResult;
const DRAFT = { name: 'Local', url: 'http://10.0.2.2:44010', kind: 'Direct' as const, biometricUnlock: false };

let deps: PushDeps;
const probe: { auth: AuthState | null; push: PushState | null } = { auth: null, push: null };

function Probe() {
  const auth = useAuth();
  const push = usePush();
  useEffect(() => { probe.auth = auth; probe.push = push; });
  return null;
}

function Session({ children }: { children: ReactNode }) {
  const { status } = useAuth();
  return <ApprovalsProvider enabled={status === 'signedIn'}>{children}</ApprovalsProvider>;
}

function App() {
  return (
    <ThemeProvider>
      <AuthProvider hooks={createPushAuthHooks(() => deps)}>
        <LocaleProvider serverUrl={null} bundledCatalog={() => EMPTY_CATALOG}>
          <SocketProvider serverUrl={null} token={null}>
            <NotificationProvider schedule={() => 0}>
              <Session>
                <PushProvider deps={deps}>
                  <Probe />
                </PushProvider>
              </Session>
            </NotificationProvider>
          </SocketProvider>
        </LocaleProvider>
      </AuthProvider>
    </ThemeProvider>
  );
}

function fakeApi(): jest.Mocked<PushApi> {
  return {
    register: jest.fn(async (_s, _body) => ({ id: 'pdv_loop1', platform: 'Ios', expoPushToken: 'masked', categories: [...PUSH_CATEGORIES], active: true } as PushDevice)),
    updateCategories: jest.fn(async (_s, id, categories) => ({ id, platform: 'Ios', expoPushToken: 'm', categories, active: true } as PushDevice)),
    remove: jest.fn(async (_s: ServerSession, _id: string): Promise<void> => undefined),
    sendTest: jest.fn(async (_s, id) => ({ deviceId: id, status: 'Sent' as const })),
  };
}

/** Every Keychain call made so far: the app's own secure-store calls and the push library's. */
function keychainCalls(): number {
  return secure.getItemAsync.mock.calls.length + secure.setItemAsync.mock.calls.length + secure.deleteItemAsync.mock.calls.length
    + notifications.__counts.libraryKeychain;
}

/** Let timers and promises run for a while (real time), as the app would between two taps. */
async function settle(ms = 150): Promise<void> {
  await act(async () => { await new Promise((resolve) => setTimeout(resolve, ms)); });
}

beforeEach(async () => {
  await AsyncStorage.clear();
  secure.__store.clear();
  jest.clearAllMocks();
  notifications.__counts.deviceToken = 0;
  notifications.__counts.expoToken = 0;
  notifications.__counts.libraryKeychain = 0;
  deps = { ...defaultPushDeps(), api: fakeApi() };
  api.whoami.mockResolvedValue(ME);
  api.getInbox.mockResolvedValue([]);
});

describe('push token events with the real push adapter', () => {
  it('a sign-in asks for the push token once, and the token event it causes does not ask again', async () => {
    const view = await render(<App />);
    await waitFor(() => expect(probe.auth?.status).not.toBe('loading'));
    await act(async () => { await probe.auth!.saveProfile(DRAFT); });
    await act(async () => { await probe.auth!.login('A1', { method: 'token' }); });
    await waitFor(() => expect(probe.push!.registration?.state).toBe('registered'));
    await settle();
    expect(notifications.__counts.deviceToken).toBe(1);
    expect(notifications.__counts.expoToken).toBeLessThanOrEqual(2);
    expect(deps.api.register).toHaveBeenCalledTimes(1);
    const afterSignIn = keychainCalls();
    expect(afterSignIn).toBeLessThan(40);

    // Idle: nothing touches the Keychain.
    await settle(300);
    expect(keychainCalls()).toBe(afterSignIn);
    expect(notifications.__counts.deviceToken).toBe(1);

    // Sign-out: a handful of deletes, then quiet again.
    await act(async () => { await probe.auth!.logout(); });
    await settle();
    const afterSignOut = keychainCalls();
    expect(afterSignOut - afterSignIn).toBeLessThan(20);
    await settle(300);
    expect(keychainCalls()).toBe(afterSignOut);
    await view.unmount();
  });

  it('a token event from the platform re-registers with that token without asking the platform again', async () => {
    const view = await render(<App />);
    await waitFor(() => expect(probe.auth?.status).not.toBe('loading'));
    await act(async () => { await probe.auth!.saveProfile(DRAFT); });
    await act(async () => { await probe.auth!.login('A1', { method: 'token' }); });
    await waitFor(() => expect(probe.push!.registration?.state).toBe('registered'));
    await settle();
    const deviceRequests = notifications.__counts.deviceToken;
    const expoRequests = notifications.__counts.expoToken;

    await act(async () => { notifications.__emit('apns-rotated'); });
    await settle(300);
    expect(notifications.__counts.deviceToken).toBe(deviceRequests);
    expect(notifications.__counts.expoToken).toBe(expoRequests + 1);
    expect(Notifications.getExpoPushTokenAsync).toHaveBeenLastCalledWith(expect.objectContaining({ devicePushToken: { type: 'ios', data: 'apns-rotated' } }));
    await view.unmount();
  });
});
