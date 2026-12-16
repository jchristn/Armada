/**
 * The hosted Armada platform (1.8.0): the sign-up link and the account portal links come from the Admiral's health
 * (PortalUrl), a build can offer the hosted Admiral as a one-tap server, and a sign-in refused for a suspended or
 * pending-deletion account shows why instead of a generic error.
 */
import AsyncStorage from '@react-native-async-storage/async-storage';
import Constants from 'expo-constants';
import * as SecureStore from 'expo-secure-store';
import { screen, userEvent, waitFor } from '@testing-library/react-native';
import { Linking } from 'react-native';
import * as client from '@dashboard/api/client';
import type { WhoAmIResult } from '@dashboard/types/models';
import { useAuth } from '../auth/AuthContext';
import { accountBlockFrom, hostedAdmiralUrl, portalInfoFromHealth, portalPageUrl } from '../auth/portal';
import type { ServerProfile } from '../profiles/types';
import { Sidebar } from '../components/app/Sidebar';
import { ApprovalsProvider } from '../notifications/ApprovalsContext';
import { NotificationProvider } from '../notifications/NotificationContext';
import { NavMenuScreen } from '../screens/NavMenuScreen';
import { SocketProvider } from '../socket/SocketContext';
import { SignInScreen } from '../screens/SignInScreen';
import { PREF_KEYS } from '../storage/prefs';
import { renderWithProviders } from '../test/render';

jest.mock('@dashboard/api/client', () => require('../test/mockClient').clientMockFactory());
jest.mock('expo-router', () => ({ ...require('../test/routerMock').routerMockFactory(), usePathname: () => '/ask' }));
jest.mock('expo-constants', () => {
  const actual = jest.requireActual('expo-constants');
  const real = actual.default;
  const constants = Object.create(real);
  Object.defineProperty(constants, 'expoConfig', { value: { ...(real.expoConfig ?? {}) }, writable: true });
  return { ...actual, __esModule: true, default: constants };
});

const api = client as jest.Mocked<typeof client>;
const secureStore = (SecureStore as unknown as { __store: Map<string, string> }).__store;

const PORTAL = 'https://account.example.com';
const ME = { tenant: { id: 'ten_1', name: 'Default' }, user: { id: 'usr_1', email: 'owner@example.com', isAdmin: false }, passwordChangeRequired: false } as unknown as WhoAmIResult;
const PROFILE: ServerProfile = {
  id: 'prf_test', name: 'Hosted Admiral', kind: 'Direct', url: 'https://admiral.example.com', signInMethod: 'password',
  biometricUnlock: false, lastEmail: null, lastTenantId: null, lastTenantName: null, lastUserEmail: null, createdUtc: '2026-12-15T00:00:00Z',
};

let open: jest.SpyInstance;
let statusProbe = '';
function Probe() {
  statusProbe = useAuth().status;
  return null;
}

function health(portalUrl: string | null, hostedMode = portalUrl !== null) {
  api.getHealth.mockResolvedValue({ status: 'healthy', hostedMode, portalUrl });
}

async function storeProfile() {
  await AsyncStorage.setItem(PREF_KEYS.profiles, JSON.stringify([PROFILE]));
  await AsyncStorage.setItem(PREF_KEYS.activeProfile, JSON.stringify(PROFILE.id));
}

async function renderSignIn() {
  await storeProfile();
  await renderWithProviders(<><SignInScreen /><Probe /></>);
  await screen.findByText('Hosted Admiral');
  await waitFor(() => expect(api.getHealth).toHaveBeenCalled());
}

beforeEach(async () => {
  await AsyncStorage.clear();
  secureStore.clear();
  jest.clearAllMocks();
  statusProbe = '';
  api.whoami.mockResolvedValue(ME);
  health(null);
  open = jest.spyOn(Linking, 'openURL').mockResolvedValue(true);
});

afterEach(() => {
  open.mockRestore();
});

describe('portal helpers', () => {
  it('reads HostedMode and PortalUrl from health in either casing and refuses unsafe portal URLs', () => {
    expect(portalInfoFromHealth({ hostedMode: true, portalUrl: `${PORTAL}/` })).toEqual({ hostedMode: true, portalUrl: PORTAL });
    expect(portalInfoFromHealth({ HostedMode: true, PortalUrl: PORTAL })).toEqual({ hostedMode: true, portalUrl: PORTAL });
    expect(portalInfoFromHealth({ status: 'healthy' })).toEqual({ hostedMode: false, portalUrl: null });
    expect(portalInfoFromHealth(undefined)).toEqual({ hostedMode: false, portalUrl: null });
    expect(portalInfoFromHealth({ portalUrl: 'javascript:alert(1)' }).portalUrl).toBeNull();
    expect(portalInfoFromHealth({ portalUrl: 'https://user@evil.example' }).portalUrl).toBeNull();
    expect(portalPageUrl(PORTAL, 'data')).toBe(`${PORTAL}/data`);
    expect(portalPageUrl(null, 'signup')).toBeNull();
  });

  it('turns a 403 sign-in result into an account block only for the two states', () => {
    expect(accountBlockFrom({ accountState: 'Suspended', stateReason: '  Payment overdue ', portalUrl: PORTAL }))
      .toEqual({ state: 'Suspended', reason: 'Payment overdue', portalUrl: PORTAL });
    expect(accountBlockFrom({ accountState: 'PendingDeletion', stateReason: null, portalUrl: null }))
      .toEqual({ state: 'PendingDeletion', reason: null, portalUrl: null });
    expect(accountBlockFrom({ accountState: 'Active' })).toBeNull();
    expect(accountBlockFrom({})).toBeNull();
    expect(accountBlockFrom(null)).toBeNull();
  });

  it('the hosted Admiral comes from the build config, normalized, or not at all', () => {
    expect(hostedAdmiralUrl({ hostedAdmiralUrl: 'https://Admiral.Example.com/' })).toBe('https://admiral.example.com');
    expect(hostedAdmiralUrl({ hostedAdmiralUrl: '' })).toBeNull();
    expect(hostedAdmiralUrl({})).toBeNull();
    expect(hostedAdmiralUrl(undefined)).toBeNull();
  });
});

describe('Create an account', () => {
  it('is shown when the Admiral reports a portal and opens its sign-up page in the browser', async () => {
    const user = userEvent.setup();
    health(PORTAL);
    await renderSignIn();
    const link = await screen.findByTestId('sign-in-create-account');
    expect(link).toHaveAccessibleName('Create an account');
    // A hosted Admiral has no default admin account to hint at.
    expect(screen.queryByText(/Default credentials/)).toBeNull();
    await user.press(link);
    expect(open).toHaveBeenCalledWith(`${PORTAL}/signup`);
  });

  it('is hidden when the Admiral has no portal', async () => {
    await renderSignIn();
    expect(screen.queryByTestId('sign-in-create-account')).toBeNull();
    expect(screen.getByText(/Default credentials/)).toBeTruthy();
  });
});

describe('hosted Admiral default', () => {
  // expo-constants exposes expoConfig through a getter that is not configurable; the test mocks it as a plain value
  // (see the jest.mock above) and sets what the build's extra holds.
  const mutable = Constants as unknown as { expoConfig: { extra?: Record<string, unknown> } };
  function buildExtra(extra: Record<string, unknown>) {
    mutable.expoConfig = { ...mutable.expoConfig, extra: { ...(mutable.expoConfig?.extra ?? {}), ...extra } };
  }

  it('a build with a hosted Admiral offers it in one tap', async () => {
    const user = userEvent.setup();
    buildExtra({ hostedAdmiralUrl: 'https://admiral.example.com' });
    await renderWithProviders(<SignInScreen />);
    await screen.findByTestId('sign-in-add-server');
    expect(screen.getByText('https://admiral.example.com')).toBeTruthy();
    await user.press(screen.getByTestId('profile-use-hosted'));
    expect(screen.getByTestId('profile-url').props.value).toBe('https://admiral.example.com');
    await user.press(screen.getByTestId('profile-save'));
    await screen.findByTestId('sign-in');
    const saved0 = JSON.parse((await AsyncStorage.getItem(PREF_KEYS.profiles)) ?? '[]')[0];
    expect(saved0).toMatchObject({ url: 'https://admiral.example.com', name: 'Armada', kind: 'Direct' });
  });

  it('a build without one shows nothing new', async () => {
    buildExtra({ hostedAdmiralUrl: undefined });
    await renderWithProviders(<SignInScreen />);
    await screen.findByTestId('sign-in-add-server');
    expect(screen.queryByTestId('profile-use-hosted')).toBeNull();
  });
});

describe('More: account portal links', () => {
  async function renderMore() {
    secureStore.set('armada.token.prf_test', 'tok_1');
    await storeProfile();
    await renderWithProviders(<><NavMenuScreen tab="more" /><Probe /></>);
    await waitFor(() => expect(statusProbe).toBe('signedIn'));
    await waitFor(() => expect(api.getHealth).toHaveBeenCalled());
  }

  it('shows Delete account, Manage account and Subscription for a hosted Admiral; each opens its portal page', async () => {
    const user = userEvent.setup();
    health(PORTAL);
    await renderMore();
    const remove = await screen.findByTestId('account-delete');
    expect(remove).toHaveAccessibleName(/^Delete account, Account deletion happens on the account portal/);
    await user.press(remove);
    expect(open).toHaveBeenLastCalledWith(`${PORTAL}/data`);
    await user.press(screen.getByTestId('account-manage'));
    expect(open).toHaveBeenLastCalledWith(`${PORTAL}/account`);
    await user.press(screen.getByTestId('account-subscription'));
    expect(open).toHaveBeenLastCalledWith(`${PORTAL}/subscription`);
  });

  it('the tablet sidebar lists the same links, Delete account opening the Data page', async () => {
    const user = userEvent.setup();
    health(PORTAL);
    secureStore.set('armada.token.prf_test', 'tok_1');
    await storeProfile();
    await renderWithProviders(
      <SocketProvider serverUrl={null} token={null}>
        <NotificationProvider schedule={() => 0}>
          <ApprovalsProvider enabled={false}><Sidebar /><Probe /></ApprovalsProvider>
        </NotificationProvider>
      </SocketProvider>,
    );
    const remove = await screen.findByTestId('sidebar-account-delete');
    expect(remove).toHaveAccessibleName('Delete account');
    expect(screen.getByTestId('sidebar-account-manage')).toBeTruthy();
    await user.press(remove);
    expect(open).toHaveBeenCalledWith(`${PORTAL}/data`);
  });

  it('shows no account links for an Admiral without a portal', async () => {
    await renderMore();
    expect(screen.getByTestId('sign-out')).toBeTruthy();
    expect(screen.queryByTestId('account-delete')).toBeNull();
    expect(screen.queryByTestId('account-manage')).toBeNull();
  });
});

describe('suspended or pending-deletion account', () => {
  async function signInRefused(result: Record<string, unknown>) {
    const user = userEvent.setup();
    api.lookupTenants.mockResolvedValue({ tenants: [{ id: 'ten_1', name: 'Default' }], pageNumber: 1, pageSize: 100, totalPages: 1, totalRecords: 1 });
    api.authenticate.mockResolvedValue({ success: false, token: null, expiresUtc: null, ...result } as never);
    await renderSignIn();
    await user.type(screen.getByTestId('sign-in-email'), 'owner@example.com');
    await user.press(screen.getByTestId('sign-in-continue'));
    await user.type(await screen.findByTestId('sign-in-password'), 'right-password');
    await user.press(screen.getByTestId('sign-in-submit'));
    await screen.findByTestId('sign-in-account-blocked');
    return user;
  }

  it('Suspended: says so with the reason and links to the Subscription page', async () => {
    const user = await signInRefused({ accountState: 'Suspended', stateReason: 'Payment overdue', portalUrl: PORTAL });
    expect(screen.getByTestId('sign-in-account-blocked-title')).toHaveTextContent('This account is suspended');
    expect(screen.getByTestId('sign-in-account-blocked-reason')).toHaveTextContent('Reason: Payment overdue');
    expect(screen.queryByTestId('sign-in-error')).toBeNull();
    expect(screen.queryByTestId('sign-in-password')).toBeNull();
    expect(statusProbe).toBe('signedOut');
    await user.press(screen.getByTestId('sign-in-account-blocked-portal'));
    expect(open).toHaveBeenCalledWith(`${PORTAL}/subscription`);
    await user.press(screen.getByTestId('sign-in-account-blocked-back'));
    expect(await screen.findByTestId('sign-in-email')).toBeTruthy();
    expect(screen.queryByTestId('sign-in-account-blocked')).toBeNull();
  });

  it('PendingDeletion: says it is scheduled for deletion and links to the Data page', async () => {
    const user = await signInRefused({ accountState: 'PendingDeletion', stateReason: null, portalUrl: PORTAL });
    expect(screen.getByTestId('sign-in-account-blocked-title')).toHaveTextContent('This account is scheduled for deletion');
    expect(screen.queryByTestId('sign-in-account-blocked-reason')).toBeNull();
    await user.press(screen.getByTestId('sign-in-account-blocked-portal'));
    expect(open).toHaveBeenCalledWith(`${PORTAL}/data`);
  });

  it.each(['Suspended', 'PendingDeletion'])('%s without a portal shows the text and no portal button', async (state) => {
    await signInRefused({ accountState: state, stateReason: 'Closed by the operator', portalUrl: null });
    expect(screen.getByTestId('sign-in-account-blocked-reason')).toHaveTextContent('Reason: Closed by the operator');
    expect(screen.getByText('Contact the administrator of this server.')).toBeTruthy();
    expect(screen.queryByTestId('sign-in-account-blocked-portal')).toBeNull();
    expect(screen.getByTestId('sign-in-account-blocked-back')).toBeTruthy();
  });
});
