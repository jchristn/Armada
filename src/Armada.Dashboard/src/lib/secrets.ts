import type { Secret, SecretExpiryStage, SecretKind, SecretProvider, SecretWriteRequest } from 'armada-ai-client/types/models';
import type { BadgeIcon, BadgeTone } from './badgeTypes';
import type { Translate } from './deploymentApprovalLabel';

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

/** Where the vault is, and one secret in it. */
export const VAULT_PATH = '/server?tab=security&part=vault';

export function secretHref(id: string): string {
  return `${VAULT_PATH}&secret=${encodeURIComponent(id)}`;
}

/** The fewest characters of a value: a shorter one cannot be taken out of logs safely. */
export const MIN_SECRET_LENGTH = 8;

/** Where a value lives. With a Harbor, `{{harbor}}` is its name. */
export const SECRET_LOCATION_TEXT: Record<string, string> = {
  Admiral: 'The Admiral, encrypted',
  Harbor: 'Only on {{harbor}}',
  Host: 'A variable or file on the host',
  Provider: 'Another secret store',
  Lease: 'Made new for each run',
};

/** Where a secret's value lives, with the computer that reads it. */
export function secretPlaceText(t: Translate, secret: Pick<Secret, 'location' | 'harborId' | 'provider'>, harborName: (id: string) => string): string {
  const harbor = secret.harborId ? harborName(secret.harborId) : t('the Admiral\'s computer');
  if (secret.location === 'Harbor') return t(SECRET_LOCATION_TEXT.Harbor, { harbor });
  if (secret.location === 'Admiral') return t(SECRET_LOCATION_TEXT.Admiral);
  return t('{{source}}, read on {{host}}', { source: t(SECRET_PROVIDER_TEXT[secret.provider] ?? secret.provider), host: harbor });
}

/** The sources a person can choose. `Stored` keeps the value with Armada; every other one stores only a reference. */
export const SECRET_PROVIDERS: readonly SecretProvider[] = ['Stored', 'EnvironmentVariable', 'FilePath', 'AwsSecretsManager', 'AzureKeyVaultSecret', 'HashiCorpVault', 'OnePassword', 'LeaseCommand', 'LeaseTokenExchange'];

export const SECRET_PROVIDER_TEXT: Record<SecretProvider, string> = {
  Stored: 'I enter the value',
  EnvironmentVariable: 'An environment variable',
  FilePath: 'A file',
  AwsSecretsManager: 'AWS Secrets Manager',
  AzureKeyVaultSecret: 'Azure Key Vault',
  HashiCorpVault: 'HashiCorp Vault',
  OnePassword: '1Password',
  LeaseCommand: 'A program that makes a short-lived key',
  LeaseTokenExchange: 'A token exchange that makes a short-lived key',
};

/** What a person types to say which secret of the source it is, and an example. */
export const SECRET_REFERENCE_TEXT: Record<Exclude<SecretProvider, 'Stored'>, { label: string; example: string; field?: string }> = {
  EnvironmentVariable: { label: 'Name of the variable', example: 'NPM_TOKEN' },
  FilePath: { label: 'Full path of the file', example: '/etc/armada/npm-token' },
  AwsSecretsManager: { label: 'Name or ARN of the secret', example: 'publishing/npm', field: 'Key in its JSON (optional)' },
  AzureKeyVaultSecret: { label: 'Identifier of the secret', example: 'https://my-vault.vault.azure.net/secrets/npm-token' },
  HashiCorpVault: { label: 'Path of the secret', example: 'secret/publishing/npm', field: 'Field (optional)' },
  OnePassword: { label: '1Password reference', example: 'op://Publishing/npm/token' },
  LeaseCommand: { label: 'Full path of the program', example: '/usr/local/bin/mint-npm-token' },
  LeaseTokenExchange: { label: 'Address of the token endpoint', example: 'https://id.example.com/token' },
};

/** How close an expiry is. */
export const SECRET_EXPIRY_BADGE: Record<Exclude<SecretExpiryStage, 'None'>, { text: string; tone: BadgeTone; icon: BadgeIcon }> = {
  Notice: { text: 'Expires soon', tone: 'warning', icon: 'clock' },
  Urgent: { text: 'Expires in days', tone: 'failed', icon: 'clock' },
  Expired: { text: 'Expired', tone: 'failed', icon: 'x' },
};

/** What a person types for a secret, except its value: the value stays in its own field and goes from there to the request. */
export interface SecretDraft {
  name: string;
  kind: SecretKind;
  description: string;
  provider: SecretProvider;
  /** The Harbor that keeps or reads it; empty for the Admiral. */
  harborId: string;
  referenceKey: string;
  referenceField: string;
  /** For a token exchange: the variable or file on the host that is traded in. */
  subjectKey: string;
  /** A date such as 2027-01-31, or empty. */
  expires: string;
}

/** The local date of a moment, as a date field has it. */
export function dateField(utc: string | null | undefined): string {
  if (!utc) return '';
  const at = new Date(utc);
  return `${at.getFullYear()}-${String(at.getMonth() + 1).padStart(2, '0')}-${String(at.getDate()).padStart(2, '0')}`;
}

/** The end of a local day, or undefined for an empty field. */
export function endOfDay(date: string): string | undefined {
  return date ? new Date(`${date}T23:59:59`).toISOString() : undefined;
}

export function secretDraft(secret?: Secret | null, start: Partial<SecretDraft> = {}): SecretDraft {
  return {
    name: secret?.name ?? '', kind: secret?.kind ?? 'Token', description: secret?.description ?? '', provider: secret?.provider ?? 'Stored', harborId: secret?.harborId ?? '',
    referenceKey: secret?.referenceKey ?? '', referenceField: secret?.referenceField ?? '', subjectKey: secret?.lease?.subjectKey ?? '', expires: dateField(secret?.expiresUtc), ...start,
  };
}

/** Whether Armada itself is given the value. Otherwise it is entered on the Harbor, or read from its source. */
export function takesValue(draft: Pick<SecretDraft, 'provider' | 'harborId'>): boolean {
  return draft.provider === 'Stored' && !draft.harborId;
}

/** The first problem of a draft (English, translate with t()), or null. `valueLength` is the length of what is typed in the value field. */
export function secretDraftError(draft: SecretDraft, valueLength: number): string | null {
  if (!draft.name.trim()) return 'Give it a name.';
  const name = secretNameError(draft.name);
  if (name) return name;
  if (takesValue(draft) && valueLength < MIN_SECRET_LENGTH) return 'Enter at least 8 characters. A shorter value cannot be removed from logs safely.';
  if (draft.provider !== 'Stored' && !draft.referenceKey.trim()) return 'Say which secret of that source it is.';
  if (draft.provider === 'LeaseTokenExchange' && !draft.subjectKey.trim()) return 'Say which variable on that computer is traded in.';
  return null;
}

/** What saving a new secret sends. The caller adds the value at that moment, so no draft ever holds it. */
export function secretRequest(draft: SecretDraft): SecretWriteRequest {
  const reference = draft.provider !== 'Stored';
  return {
    name: draft.name.trim(), kind: draft.kind, provider: draft.provider,
    ...(draft.description.trim() ? { description: draft.description.trim() } : {}),
    ...(draft.harborId ? { harborId: draft.harborId } : {}),
    ...(reference ? { referenceKey: draft.referenceKey.trim() } : {}),
    ...(reference && draft.referenceField.trim() ? { referenceField: draft.referenceField.trim() } : {}),
    ...(draft.provider === 'LeaseTokenExchange' ? { lease: { subjectProvider: 'EnvironmentVariable' as const, subjectKey: draft.subjectKey.trim() } } : {}),
    ...(draft.expires ? { expiresUtc: endOfDay(draft.expires) } : {}),
  };
}

/** What saving the name, description and expiry of a stored secret sends. */
export function secretChange(draft: SecretDraft, stored: Secret): SecretWriteRequest {
  return {
    name: draft.name.trim(), description: draft.description.trim(),
    ...(draft.expires === dateField(stored.expiresUtc) ? {} : draft.expires ? { expiresUtc: endOfDay(draft.expires) } : { removeExpiry: true }),
  };
}

/** Why Show is not offered, or null when the value can be read back (English, translate with t()). */
export function cannotShowReason(secret: Pick<Secret, 'location' | 'hasValue'>): string | null {
  if (secret.location === 'Harbor') return 'The value is only on that Harbor. Show it on that computer.';
  if (secret.location !== 'Admiral') return 'Armada keeps only where to find this value.';
  return secret.hasValue ? null : 'It has no value yet.';
}
