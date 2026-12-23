import { act, screen, userEvent } from '@testing-library/react-native';
import AsyncStorage from '@react-native-async-storage/async-storage';
import * as LocalAuthentication from 'expo-local-authentication';
import * as SecureStore from 'expo-secure-store';
import { Platform } from 'react-native';
import * as client from 'armada-ai-client';
import { ElevationPrompt } from '../components/app/ElevationPrompt';
import { PREF_KEYS } from '../storage/prefs';
import { renderWithProviders } from '../test/render';

jest.mock('armada-ai-client', () => require('../test/mockClient').clientMockFactory());

type Config = Parameters<typeof client.configureClient>[0];

/** What the prompt gave the shared client. */
function configured(): Config {
  const calls = (client.configureClient as jest.Mock).mock.calls.map(([config]) => config as Config);
  return calls.filter((config) => config.askPassword).at(-1)!;
}

describe.each(['ios', 'android'] as const)('password prompt on %s', (os) => {
  beforeEach(() => { jest.replaceProperty(Platform, 'OS', os); });
  afterEach(() => { jest.restoreAllMocks(); });

  it('hands over the password once and says why it asks again', async () => {
    const user = userEvent.setup();
    const view = await renderWithProviders(<ElevationPrompt />);
    let first!: Promise<client.ElevationAnswer | null>;
    await act(async () => { first = configured().askPassword!(null); });
    await user.type(screen.getByTestId('elevation-password'), 'secret');
    await user.press(screen.getByTestId('elevation-continue'));
    await expect(first).resolves.toBe('secret');
    expect(screen.queryByTestId('elevation')).toBeNull();

    let second!: Promise<client.ElevationAnswer | null>;
    await act(async () => { second = configured().askPassword!('wrong'); });
    expect(screen.getByTestId('elevation-error')).toHaveTextContent('The password is not right.');
    expect(screen.getByTestId('elevation-password').props.value).toBe('');
    await user.press(screen.getByTestId('elevation-cancel'));
    await expect(second).resolves.toBeNull();

    let third!: Promise<client.ElevationAnswer | null>;
    await act(async () => { third = configured().askPassword!(null); });
    await view.unmount();
    await expect(third).resolves.toBeNull();
  });
});

describe('biometric check', () => {
  const secure = SecureStore as unknown as { __store: Map<string, string>; getItemAsync: jest.Mock };
  const KEY = 'armada.elevation.prf_1';
  const SECRET = 's'.repeat(40);
  beforeEach(async () => {
    await AsyncStorage.setItem(PREF_KEYS.profiles, JSON.stringify([{ id: 'prf_1', name: 'Local', kind: 'Direct', url: 'http://10.0.2.2:1', signInMethod: 'password', biometricUnlock: false, createdUtc: '' }]));
    await AsyncStorage.setItem(PREF_KEYS.activeProfile, JSON.stringify('prf_1'));
    secure.__store.set(KEY, JSON.stringify({ secret: SECRET }));
  });
  afterEach(async () => { secure.__store.clear(); await AsyncStorage.clear(); });

  it('releases the registered secret without asking for the password', async () => {
    await renderWithProviders(<ElevationPrompt />);
    let answer: client.ElevationAnswer | null = null;
    await act(async () => { answer = await configured().askPassword!(null); });
    expect(answer).toEqual({ elevationSecret: SECRET });
    expect(screen.queryByTestId('elevation')).toBeNull();
  });

  it('asks for the password when the Admiral does not know the secret, without calling the password wrong', async () => {
    await renderWithProviders(<ElevationPrompt />);
    await act(async () => { await configured().askPassword!(null); });
    await act(async () => { void configured().askPassword!('wrong'); });
    expect(screen.getByTestId('elevation')).toBeOnTheScreen();
    expect(screen.queryByTestId('elevation-error')).toBeNull();
    expect(secure.__store.has(KEY)).toBe(false);
  });

  it('offers the password when the check is cancelled', async () => {
    const user = userEvent.setup();
    await renderWithProviders(<ElevationPrompt />);
    secure.getItemAsync.mockRejectedValueOnce(new Error('cancelled'));
    let answer!: Promise<client.ElevationAnswer | null>;
    await act(async () => { answer = configured().askPassword!(null); });
    await user.press(screen.getByTestId('elevation-cancel'));
    await expect(answer).resolves.toBeNull();
    expect(secure.__store.has(KEY)).toBe(true);
  });

  it('never sends the secret when Face ID / fingerprint enrollment was removed: it asks for the password instead', async () => {
    const localAuth = LocalAuthentication as unknown as { getEnrolledLevelAsync: jest.Mock; isEnrolledAsync: jest.Mock };
    localAuth.getEnrolledLevelAsync.mockResolvedValue(1);
    localAuth.isEnrolledAsync.mockResolvedValue(false);
    try {
      await renderWithProviders(<ElevationPrompt />);
      secure.getItemAsync.mockClear();
      let answer!: Promise<client.ElevationAnswer | null>;
      await act(async () => { answer = configured().askPassword!(null); });
      expect(screen.getByTestId('elevation')).toBeOnTheScreen();
      expect(secure.getItemAsync).not.toHaveBeenCalledWith(KEY, expect.anything());
      expect(secure.__store.has(KEY)).toBe(false);
      await userEvent.setup().press(screen.getByTestId('elevation-cancel'));
      await expect(answer).resolves.toBeNull();
    } finally {
      localAuth.getEnrolledLevelAsync.mockResolvedValue(3);
      localAuth.isEnrolledAsync.mockResolvedValue(true);
    }
  });

  it('never sends the secret when the app\'s own biometric check fails', async () => {
    const localAuth = LocalAuthentication as unknown as { authenticateAsync: jest.Mock };
    await renderWithProviders(<ElevationPrompt />);
    localAuth.authenticateAsync.mockResolvedValueOnce({ success: false, error: 'authentication_failed' });
    let answer!: Promise<client.ElevationAnswer | null>;
    await act(async () => { answer = configured().askPassword!(null); });
    expect(screen.getByTestId('elevation')).toBeOnTheScreen();
    await userEvent.setup().press(screen.getByTestId('elevation-cancel'));
    await expect(answer).resolves.toBeNull();
    expect(secure.__store.has(KEY)).toBe(true);
  });
});
