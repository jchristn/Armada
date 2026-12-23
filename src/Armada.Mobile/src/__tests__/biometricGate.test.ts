import * as LocalAuthentication from 'expo-local-authentication';
import * as SecureStore from 'expo-secure-store';
import {
  readAdmiralCredentials,
  readElevationSecret,
  readProxyCredentials,
  SAVED_CREDENTIALS_SERVICE,
  SAVED_ITEM_FORMAT,
  saveAdmiralCredentials,
  saveElevationSecret,
  savedCredentialsKey,
} from '../auth/savedCredentials';

// An item that only biometrics may release is never read on the store's word alone: the iOS simulator released the
// elevation secret with Face ID enrollment turned off. These tests stand in for a store that does not enforce its access
// control, and check that the app itself refuses.

const secure = SecureStore as unknown as {
  __store: Map<string, string>;
  __writeOptions: Map<string, SecureStore.SecureStoreOptions>;
  getItemAsync: jest.Mock;
  setItemAsync: jest.Mock;
  deleteItemAsync: jest.Mock;
};
const localAuth = LocalAuthentication as unknown as {
  getEnrolledLevelAsync: jest.Mock;
  hasHardwareAsync: jest.Mock;
  isEnrolledAsync: jest.Mock;
  authenticateAsync: jest.Mock;
};

const PROFILE = 'prf_gate';
const ELEVATION_KEY = 'armada.elevation.prf_gate';
const SECRET = 'a'.repeat(72);
const ADMIRAL = { email: 'admin@armada', tenantId: 'ten_1', tenantName: 'Default', password: 'correct-horse-battery' };

function strictItem(value: object): string {
  return JSON.stringify({ ...value, format: SAVED_ITEM_FORMAT });
}

function noBiometricsEnrolled() {
  localAuth.getEnrolledLevelAsync.mockResolvedValue(1);
  localAuth.isEnrolledAsync.mockResolvedValue(false);
}

beforeEach(() => {
  secure.__store.clear();
  secure.__writeOptions.clear();
  jest.clearAllMocks();
  localAuth.getEnrolledLevelAsync.mockResolvedValue(3);
  localAuth.hasHardwareAsync.mockResolvedValue(true);
  localAuth.isEnrolledAsync.mockResolvedValue(true);
  localAuth.authenticateAsync.mockResolvedValue({ success: true });
});

describe('elevation secret behind biometrics', () => {
  test('enrollment removed: the secret is not read, it is deleted, and reads as absent', async () => {
    secure.__store.set(ELEVATION_KEY, strictItem({ secret: SECRET }));
    noBiometricsEnrolled();
    const read = await readElevationSecret(PROFILE, 'Confirm that it is you');
    expect(read).toEqual({ status: 'none' });
    expect(secure.getItemAsync).not.toHaveBeenCalled();
    expect(localAuth.authenticateAsync).not.toHaveBeenCalled();
    expect(secure.__store.has(ELEVATION_KEY)).toBe(false);
  });

  test('biometric check cancelled or failed: the secret is not read and stays', async () => {
    secure.__store.set(ELEVATION_KEY, strictItem({ secret: SECRET }));
    localAuth.authenticateAsync.mockResolvedValue({ success: false, error: 'user_cancel' });
    const read = await readElevationSecret(PROFILE, 'Confirm that it is you');
    expect(read).toEqual({ status: 'failed' });
    expect(secure.getItemAsync).not.toHaveBeenCalled();
    expect(secure.__store.has(ELEVATION_KEY)).toBe(true);
  });

  test('biometric check throws: treated as failed, nothing read', async () => {
    secure.__store.set(ELEVATION_KEY, strictItem({ secret: SECRET }));
    localAuth.authenticateAsync.mockRejectedValue(new Error('no activity'));
    expect(await readElevationSecret(PROFILE, 'Confirm')).toEqual({ status: 'failed' });
    expect(secure.getItemAsync).not.toHaveBeenCalled();
  });

  test('enrolled but locked out: failed, the item stays for later', async () => {
    secure.__store.set(ELEVATION_KEY, strictItem({ secret: SECRET }));
    localAuth.getEnrolledLevelAsync.mockResolvedValue(1);
    localAuth.isEnrolledAsync.mockResolvedValue(true);
    expect(await readElevationSecret(PROFILE, 'Confirm')).toEqual({ status: 'failed' });
    expect(secure.getItemAsync).not.toHaveBeenCalled();
    expect(localAuth.authenticateAsync).not.toHaveBeenCalled();
    expect(secure.__store.has(ELEVATION_KEY)).toBe(true);
  });

  test('the check allows biometrics only (no passcode fallback) and comes before the read', async () => {
    secure.__store.set(ELEVATION_KEY, strictItem({ secret: SECRET }));
    const order: string[] = [];
    localAuth.authenticateAsync.mockImplementation(async () => { order.push('check'); return { success: true }; });
    secure.getItemAsync.mockImplementationOnce(async (key: string) => { order.push('read'); return secure.__store.get(key) ?? null; });
    const read = await readElevationSecret(PROFILE, 'Confirm that it is you');
    expect(read).toEqual({ status: 'ok', credentials: { secret: SECRET } });
    expect(order).toEqual(['check', 'read']);
    expect(localAuth.authenticateAsync).toHaveBeenCalledWith(expect.objectContaining({
      promptMessage: 'Confirm that it is you',
      disableDeviceFallback: true,
      biometricsSecurityLevel: 'strong',
    }));
  });

  test('saved under the strict options with the format mark', async () => {
    expect(await saveElevationSecret(PROFILE, SECRET)).toBe(true);
    const options = secure.__writeOptions.get(ELEVATION_KEY);
    expect(options).toEqual(expect.objectContaining({
      keychainService: SAVED_CREDENTIALS_SERVICE,
      requireAuthentication: true,
      keychainAccessible: SecureStore.WHEN_PASSCODE_SET_THIS_DEVICE_ONLY,
    }));
    expect(JSON.parse(secure.__store.get(ELEVATION_KEY) ?? '{}')).toEqual({ secret: SECRET, format: SAVED_ITEM_FORMAT });
  });

  test('not saved when no biometrics are enrolled', async () => {
    noBiometricsEnrolled();
    expect(await saveElevationSecret(PROFILE, SECRET)).toBe(false);
    expect(secure.setItemAsync).not.toHaveBeenCalled();
    expect(secure.__store.has(ELEVATION_KEY)).toBe(false);
  });
});

describe('items from a build before the check', () => {
  test('after a successful check, an unmarked item is saved again under the strict options', async () => {
    secure.__store.set(ELEVATION_KEY, JSON.stringify({ secret: SECRET }));
    const read = await readElevationSecret(PROFILE, 'Confirm');
    expect(read).toEqual({ status: 'ok', credentials: { secret: SECRET } });
    expect(secure.deleteItemAsync).toHaveBeenCalledWith(ELEVATION_KEY, { keychainService: SAVED_CREDENTIALS_SERVICE });
    expect(secure.__writeOptions.get(ELEVATION_KEY)).toEqual(expect.objectContaining({ requireAuthentication: true }));
    expect(JSON.parse(secure.__store.get(ELEVATION_KEY) ?? '{}')).toEqual({ secret: SECRET, format: SAVED_ITEM_FORMAT });
  });

  test('a marked item is not written again', async () => {
    secure.__store.set(ELEVATION_KEY, strictItem({ secret: SECRET }));
    await readElevationSecret(PROFILE, 'Confirm');
    expect(secure.setItemAsync).not.toHaveBeenCalled();
  });

  test('an unmarked item that cannot be saved again is deleted and reads as absent', async () => {
    secure.__store.set(ELEVATION_KEY, JSON.stringify({ secret: SECRET }));
    secure.setItemAsync.mockRejectedValueOnce(new Error('cancelled'));
    expect(await readElevationSecret(PROFILE, 'Confirm')).toEqual({ status: 'none' });
    expect(secure.__store.has(ELEVATION_KEY)).toBe(false);
  });

  test('an unmarked item is never read when the check fails', async () => {
    secure.__store.set(ELEVATION_KEY, JSON.stringify({ secret: SECRET }));
    localAuth.authenticateAsync.mockResolvedValue({ success: false });
    expect(await readElevationSecret(PROFILE, 'Confirm')).toEqual({ status: 'failed' });
    expect(secure.getItemAsync).not.toHaveBeenCalled();
    expect(secure.setItemAsync).not.toHaveBeenCalled();
  });
});

describe('saved passwords behind biometrics', () => {
  const ADMIRAL_KEY = savedCredentialsKey(PROFILE, 'admiral');
  const PROXY_KEY = savedCredentialsKey(PROFILE, 'proxy');

  test('enrollment removed: neither saved password is read; both are deleted', async () => {
    secure.__store.set(ADMIRAL_KEY, strictItem(ADMIRAL));
    secure.__store.set(PROXY_KEY, strictItem({ password: 'proxy-pass' }));
    noBiometricsEnrolled();
    expect(await readAdmiralCredentials(PROFILE, 'Sign in')).toEqual({ status: 'none' });
    expect(await readProxyCredentials(PROFILE, 'Sign in')).toEqual({ status: 'none' });
    expect(secure.getItemAsync).not.toHaveBeenCalled();
    expect(secure.__store.size).toBe(0);
  });

  test('a failed check releases no password', async () => {
    secure.__store.set(ADMIRAL_KEY, strictItem(ADMIRAL));
    localAuth.authenticateAsync.mockResolvedValue({ success: false, error: 'authentication_failed' });
    expect(await readAdmiralCredentials(PROFILE, 'Sign in')).toEqual({ status: 'failed' });
    expect(secure.getItemAsync).not.toHaveBeenCalled();
  });

  test('a successful check returns the password without the format mark', async () => {
    expect(await saveAdmiralCredentials(PROFILE, ADMIRAL)).toBe(true);
    expect(await readAdmiralCredentials(PROFILE, 'Sign in')).toEqual({ status: 'ok', credentials: ADMIRAL });
  });
});
