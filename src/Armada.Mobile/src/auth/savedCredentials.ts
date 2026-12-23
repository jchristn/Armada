import * as LocalAuthentication from 'expo-local-authentication';
import * as SecureStore from 'expo-secure-store';

/**
 * Passwords saved for Face ID / Touch ID / fingerprint sign-in, one item per profile (plus one for a Proxy profile's
 * Armada.Proxy password). Each item is stored with `requireAuthentication`: on iOS a Keychain item whose access
 * control is bound to the current biometric set (`biometryCurrentSet`, this device only, deleted if the passcode is
 * removed); on Android a value encrypted with a Keystore key that requires user authentication for every use. Reading
 * makes the OS show its biometric prompt. Enrolling a new face or fingerprint invalidates the item, which then reads as
 * absent.
 *
 * The app does not rely on the store alone to ask for the face or fingerprint (the iOS simulator released such an item
 * with Face ID enrollment turned off). Before every read it checks that strong biometrics are enrolled (none: the item
 * is deleted and reads as absent) and runs its own biometric check with no passcode fallback (cancelled or failed: the
 * item is not read at all). Only then does it read the item. An item without the current format mark (written by a
 * build before this check) is saved again under the strict options after that check, or deleted when it cannot be.
 *
 * The password never goes anywhere else: not into AsyncStorage, the profile list, logs, or a plain secure-store item.
 * Profiles only remember, in non-secret form, which account is saved (ServerProfile.savedSignIn).
 *
 * The elevation secret of a session is kept the same way: a random value this device registered when the person signed
 * in, which proves their presence to the Admiral in place of the password. It lives as long as the session.
 */

/** The account and password saved for an Admiral sign-in. */
export interface SavedAdmiralCredentials {
  email: string;
  tenantId: string;
  tenantName: string | null;
  password: string;
}

/** The Armada.Proxy password saved for a Proxy profile. */
export interface SavedProxyCredentials {
  password: string;
}

/**
 * The outcome of reading a saved password: `ok` with the credentials; `none` when nothing is saved or the item was
 * invalidated (biometrics changed); `failed` when the biometric prompt was cancelled or did not succeed.
 */
export type SavedCredentialRead<T> =
  | { status: 'ok'; credentials: T }
  | { status: 'none' }
  | { status: 'failed' };

/** Which saved password: the Admiral account, or a Proxy profile's Armada.Proxy password. */
export type SavedCredentialKind = 'admiral' | 'proxy';

/** Kept apart from the session tokens' service, as expo-secure-store requires for authenticated items. */
export const SAVED_CREDENTIALS_SERVICE = 'armada.signin';

function safeId(profileId: string): string {
  return profileId.replace(/[^A-Za-z0-9._-]/g, '_');
}

/** Secure-store key of a profile's saved password (keys allow only letters, digits, '.', '-', '_'). */
export function savedCredentialsKey(profileId: string, kind: SavedCredentialKind): string {
  return kind === 'proxy' ? `armada.signin.proxy.${safeId(profileId)}` : `armada.signin.admiral.${safeId(profileId)}`;
}

/** Format mark of an item written under the strict options by a build that checks biometrics before reading. */
export const SAVED_ITEM_FORMAT = 2;

/** What the device allows for an item only biometrics may release: read it, it can never be read again, or not now. */
type BiometricGate = 'ready' | 'gone' | 'unavailable';

/**
 * Strong biometrics enrolled right now (iOS reports Face ID / Touch ID as strong; Android Class 3). Not enrolled at all
 * means the store's item is invalidated (iOS biometryCurrentSet, Android invalidated by enrollment): 'gone'. Enrolled
 * but unusable now (locked out, only weak biometrics, an error): 'unavailable', and the item stays.
 */
async function biometricGate(): Promise<BiometricGate> {
  try {
    const level = await LocalAuthentication.getEnrolledLevelAsync();
    if (level === LocalAuthentication.SecurityLevel.BIOMETRIC_STRONG) return 'ready';
    const [hardware, enrolled] = await Promise.all([
      LocalAuthentication.hasHardwareAsync(),
      LocalAuthentication.isEnrolledAsync(),
    ]);
    return hardware && enrolled ? 'unavailable' : 'gone';
  } catch {
    return 'unavailable';
  }
}

/** The app's own biometric check before a read: biometrics only, no device passcode. True only on success. */
async function biometricCheck(prompt: string): Promise<boolean> {
  try {
    const result = await LocalAuthentication.authenticateAsync({
      promptMessage: prompt,
      disableDeviceFallback: true,
      fallbackLabel: '',
      biometricsSecurityLevel: 'strong',
    });
    return result.success === true;
  } catch {
    return false;
  }
}

function options(prompt?: string): SecureStore.SecureStoreOptions {
  return {
    keychainService: SAVED_CREDENTIALS_SERVICE,
    requireAuthentication: true,
    keychainAccessible: SecureStore.WHEN_PASSCODE_SET_THIS_DEVICE_ONLY,
    authenticationPrompt: prompt,
  };
}

/** Whether this device can store an item that only biometrics can read. */
export function canSaveCredentials(): boolean {
  try {
    return SecureStore.canUseBiometricAuthentication();
  } catch {
    return false;
  }
}

function isAdmiralCredentials(value: unknown): value is SavedAdmiralCredentials {
  if (!value || typeof value !== 'object') return false;
  const v = value as Record<string, unknown>;
  return typeof v.email === 'string' && v.email.length > 0
    && typeof v.tenantId === 'string' && v.tenantId.length > 0
    && (v.tenantName === null || typeof v.tenantName === 'string')
    && typeof v.password === 'string' && v.password.length > 0;
}

function isProxyCredentials(value: unknown): value is SavedProxyCredentials {
  if (!value || typeof value !== 'object') return false;
  const v = value as Record<string, unknown>;
  return typeof v.password === 'string' && v.password.length > 0;
}

async function deleteItem(key: string): Promise<void> {
  try {
    await SecureStore.deleteItemAsync(key, { keychainService: SAVED_CREDENTIALS_SERVICE });
  } catch {
    // Already absent.
  }
}

/**
 * Store a password behind biometrics, replacing any previous one. The old item is deleted first, so iOS adds a new
 * item (no prompt) instead of updating the protected one (which would prompt); Android prompts to encrypt.
 * Resolves false when the item could not be stored (no biometrics, or the Android prompt was cancelled).
 */
async function writeItem(key: string, value: SavedAdmiralCredentials | SavedProxyCredentials | { secret: string }, prompt?: string): Promise<boolean> {
  await deleteItem(key);
  // No strong biometrics enrolled: an item meant for them would be unreadable (device) or unprotected (simulator).
  if (await biometricGate() !== 'ready') return false;
  try {
    await SecureStore.setItemAsync(key, JSON.stringify({ ...value, format: SAVED_ITEM_FORMAT }), options(prompt));
    return true;
  } catch {
    await deleteItem(key);
    return false;
  }
}

async function readItem<T extends object>(key: string, prompt: string, valid: (value: unknown) => value is T): Promise<SavedCredentialRead<T>> {
  const gate = await biometricGate();
  if (gate === 'gone') {
    // No face or fingerprint enrolled: the item is invalid on a device, and must not be read without a check anywhere.
    await deleteItem(key);
    return { status: 'none' };
  }
  if (gate !== 'ready') return { status: 'failed' };
  if (!await biometricCheck(prompt)) return { status: 'failed' };
  let raw: string | null;
  try {
    raw = await SecureStore.getItemAsync(key, options(prompt));
  } catch {
    // Cancelled, failed, or locked out: the item stays for the next attempt.
    return { status: 'failed' };
  }
  if (raw === null) return { status: 'none' };
  let parsed: unknown = null;
  try {
    parsed = JSON.parse(raw);
  } catch {
    parsed = null;
  }
  if (!valid(parsed)) {
    await deleteItem(key);
    return { status: 'none' };
  }
  const { format, ...credentials } = parsed as T & { format?: unknown };
  if (format !== SAVED_ITEM_FORMAT) {
    // Written before the check above existed: keep it only under the strict options, now that the person was checked.
    const value = credentials as unknown as SavedAdmiralCredentials | SavedProxyCredentials | { secret: string };
    if (!await writeItem(key, value, prompt)) return { status: 'none' };
  }
  return { status: 'ok', credentials: credentials as unknown as T };
}

export function saveAdmiralCredentials(profileId: string, credentials: SavedAdmiralCredentials, prompt?: string): Promise<boolean> {
  const value: SavedAdmiralCredentials = {
    email: credentials.email,
    tenantId: credentials.tenantId,
    tenantName: credentials.tenantName,
    password: credentials.password,
  };
  return writeItem(savedCredentialsKey(profileId, 'admiral'), value, prompt);
}

export function saveProxyCredentials(profileId: string, credentials: SavedProxyCredentials, prompt?: string): Promise<boolean> {
  return writeItem(savedCredentialsKey(profileId, 'proxy'), { password: credentials.password }, prompt);
}

/** Read the saved Admiral password after the app's biometric check; the OS shows the biometric prompt with `prompt`. */
export function readAdmiralCredentials(profileId: string, prompt: string): Promise<SavedCredentialRead<SavedAdmiralCredentials>> {
  return readItem(savedCredentialsKey(profileId, 'admiral'), prompt, isAdmiralCredentials);
}

/** Read the saved Armada.Proxy password after the app's biometric check; the OS shows the biometric prompt with `prompt`. */
export function readProxyCredentials(profileId: string, prompt: string): Promise<SavedCredentialRead<SavedProxyCredentials>> {
  return readItem(savedCredentialsKey(profileId, 'proxy'), prompt, isProxyCredentials);
}

/** Delete one saved password of a profile (no prompt). */
export function deleteSavedCredential(profileId: string, kind: SavedCredentialKind): Promise<void> {
  return deleteItem(savedCredentialsKey(profileId, kind));
}

/** Delete every saved password of a profile (no prompt). */
export async function deleteSavedCredentials(profileId: string): Promise<void> {
  await deleteItem(savedCredentialsKey(profileId, 'admiral'));
  await deleteItem(savedCredentialsKey(profileId, 'proxy'));
}

function elevationKey(profileId: string): string {
  return `armada.elevation.${safeId(profileId)}`;
}

function isElevation(value: unknown): value is { secret: string } {
  const secret = (value as { secret?: unknown } | null)?.secret;
  return typeof secret === 'string' && secret.length >= 32;
}

/** A new elevation secret: two random UUIDs from the operating system's generator (244 random bits). Null without one. */
export function newElevationSecret(): string | null {
  const uuid = globalThis.expo?.uuidv4;
  return uuid ? `${uuid()}${uuid()}` : null;
}

/** Keep the secret that was registered with the session just opened. Resolves false when it could not be stored. */
export function saveElevationSecret(profileId: string, secret: string, prompt?: string): Promise<boolean> {
  return writeItem(elevationKey(profileId), { secret }, prompt);
}

/**
 * Read the elevation secret, only after strong biometrics are found enrolled and the app's own biometric check succeeds;
 * the OS then shows its biometric prompt with `prompt`. Never released on the store's word alone.
 */
export function readElevationSecret(profileId: string, prompt: string): Promise<SavedCredentialRead<{ secret: string }>> {
  return readItem(elevationKey(profileId), prompt, isElevation);
}

/** Forget the elevation secret (no prompt). */
export function deleteElevationSecret(profileId: string): Promise<void> {
  return deleteItem(elevationKey(profileId));
}
