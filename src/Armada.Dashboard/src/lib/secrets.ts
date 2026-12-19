import type { SecretKind } from 'armada-ai-client/types/models';

/** Secrets of the vault as the clients show them. No React and no DOM. */

/** The kinds a person stores. Armada stores a peer's credential itself, when the peer is registered. */
export const SECRET_KINDS: readonly SecretKind[] = ['Token', 'Password', 'RegistryKey', 'File', 'KeyPair', 'SigningKey', 'WebhookSecret', 'Other'];

/** The name of each kind (English, translate with t()). */
export const SECRET_KIND_TEXT: Record<SecretKind, string> = {
  Token: 'Token of another system',
  Password: 'Password',
  SigningKey: 'Signing key',
  WebhookSecret: 'Webhook secret',
  PeerCredential: 'Credential of a peer',
  RegistryKey: 'Registry key',
  File: 'File',
  KeyPair: 'Key pair',
  Other: 'Other',
};

/** Why a name cannot be used (English, translate with t()), or null when it can. */
export function secretNameError(name: string): string | null {
  return /^[A-Za-z0-9._-]{1,128}$/.test(name.trim()) ? null : 'Use letters, digits, dots, dashes and underscores, at most 128 characters.';
}

/** Why an entry is no address or range (English, translate with t()), or null when it looks like one. The server decides. */
export function networkError(value: string): string | null {
  const [address, bits, more] = value.trim().split('/');
  const v4 = /^\d{1,3}(\.\d{1,3}){3}$/.test(address) && address.split('.').every((part) => Number(part) <= 255);
  const v6 = !v4 && address.includes(':') && /^[0-9a-f:.]+$/i.test(address);
  const range = bits === undefined || (/^\d{1,3}$/.test(bits) && Number(bits) <= (v4 ? 32 : 128));
  return (v4 || v6) && range && more === undefined ? null : 'Enter an address such as 10.20.0.5, or a range such as 10.20.0.0/16. Names are not accepted.';
}
