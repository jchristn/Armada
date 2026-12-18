/**
 * Defaults, ranges, validation and the save payload of the Server settings Runtime logins section
 * (Armada.Core.Settings.RuntimeLoginSettings and RuntimeLoginLaunchSettings). Ranges mirror the backend clamps.
 */
import type { RuntimeLoginIdentityDisplay, RuntimeLoginSettings } from 'armada-ai-client/types/models';

export type RuntimeLoginNumberField =
  | 'verifyIntervalMinutes' | 'probeTimeoutSeconds' | 'expiryWarningDays' | 'renewalLeadMinutes' | 'usageRefreshMinutes'
  | 'antigravityProbeTimeoutSeconds' | 'maxApiKeyFileBytes';

export const RUNTIME_LOGIN_RANGES: Record<RuntimeLoginNumberField, { min: number; max: number; defaultValue: number }> = {
  verifyIntervalMinutes: { min: 5, max: 1440, defaultValue: 60 },
  probeTimeoutSeconds: { min: 5, max: 120, defaultValue: 20 },
  expiryWarningDays: { min: 1, max: 90, defaultValue: 7 },
  renewalLeadMinutes: { min: 5, max: 240, defaultValue: 30 },
  usageRefreshMinutes: { min: 5, max: 120, defaultValue: 15 },
  antigravityProbeTimeoutSeconds: { min: 1, max: 120, defaultValue: 5 },
  maxApiKeyFileBytes: { min: 64, max: 1048576, defaultValue: 65536 },
};

/** At most this many known-good Antigravity versions (the backend collection bound). */
export const MAX_KNOWN_GOOD_VERSIONS = 64;

/** The editable form of the section; numbers are strings while typed. */
export interface RuntimeLoginSettingsDraft {
  managedRoot: string;
  identityDisplay: RuntimeLoginIdentityDisplay;
  antigravityMinimumVersion: string;
  antigravityKnownGoodVersions: string[];
  inheritedCredentialVariables: string[];
  apiKeyFileName: string;
  geminiForceFileStorage: boolean;
  /** Periodic verification, automatic renewal, and the Admiral desktop sign-in terminal (1.6.0 switches). */
  verificationEnabled: boolean;
  renewalEnabled: boolean;
  admiralOpensSignInTerminal: boolean;
  /** Environment variable each harness reads its API key from, keyed by runtime (AgentRuntimeEnum names). */
  apiKeyVariables: Record<string, string>;
  numbers: Record<RuntimeLoginNumberField, string>;
}

/** Restores AgentRuntimeEnum names that the client's key camelizing lowered ("claudeCode" back to "ClaudeCode"). */
export function runtimeKey(key: string): string {
  return key ? key.charAt(0).toUpperCase() + key.slice(1) : key;
}

export function runtimeLoginDraft(settings: Partial<RuntimeLoginSettings> | null | undefined): RuntimeLoginSettingsDraft {
  const s = settings ?? {};
  const launch = s.launch ?? {};
  const num = (field: RuntimeLoginNumberField, value: number | undefined) => String(value ?? RUNTIME_LOGIN_RANGES[field].defaultValue);
  const variables: Record<string, string> = {};
  for (const [key, value] of Object.entries(launch.apiKeyVariables ?? {})) variables[runtimeKey(key)] = value;
  return {
    managedRoot: s.managedRoot ?? '~/.armada/logins',
    identityDisplay: s.identityDisplay ?? 'Full',
    antigravityMinimumVersion: s.antigravityMinimumVersion ?? '1.5.7',
    antigravityKnownGoodVersions: [...(s.antigravityKnownGoodVersions ?? ['1.5.7', '1.5.18'])],
    inheritedCredentialVariables: [...(launch.inheritedCredentialVariables ?? [])],
    apiKeyFileName: launch.apiKeyFileName ?? 'armada-api-key',
    geminiForceFileStorage: launch.geminiForceFileStorage ?? true,
    verificationEnabled: s.verificationEnabled ?? true,
    renewalEnabled: s.renewalEnabled ?? true,
    admiralOpensSignInTerminal: s.admiralOpensSignInTerminal ?? false,
    apiKeyVariables: variables,
    numbers: {
      verifyIntervalMinutes: num('verifyIntervalMinutes', s.verifyIntervalMinutes),
      probeTimeoutSeconds: num('probeTimeoutSeconds', s.probeTimeoutSeconds),
      expiryWarningDays: num('expiryWarningDays', s.expiryWarningDays),
      renewalLeadMinutes: num('renewalLeadMinutes', s.renewalLeadMinutes),
      usageRefreshMinutes: num('usageRefreshMinutes', s.usageRefreshMinutes),
      antigravityProbeTimeoutSeconds: num('antigravityProbeTimeoutSeconds', s.antigravityProbeTimeoutSeconds),
      maxApiKeyFileBytes: num('maxApiKeyFileBytes', launch.maxApiKeyFileBytes),
    },
  };
}

/** A numeric version such as 1.5.7: two to four dot-separated whole numbers (the backend rule). */
export function isNumericVersion(value: string): boolean {
  return /^\d+(\.\d+){1,3}$/.test(value.trim());
}

/** English error keys per field ('numbers.<field>' for numbers); empty when the draft can be saved. */
export function validateRuntimeLoginDraft(draft: RuntimeLoginSettingsDraft): Record<string, string> {
  const errors: Record<string, string> = {};
  for (const [field, range] of Object.entries(RUNTIME_LOGIN_RANGES) as [RuntimeLoginNumberField, { min: number; max: number }][]) {
    const raw = draft.numbers[field].trim();
    const n = Number(raw);
    if (!/^\d+$/.test(raw) || n < range.min || n > range.max) errors[`numbers.${field}`] = 'Must be a whole number from {{min}} to {{max}}.';
  }
  if (!draft.managedRoot.trim()) errors.managedRoot = 'Enter a directory, for example ~/.armada/logins.';
  if (!isNumericVersion(draft.antigravityMinimumVersion)) errors.antigravityMinimumVersion = 'Enter a numeric version such as 1.5.7.';
  if (draft.antigravityKnownGoodVersions.some((v) => !isNumericVersion(v))) errors.antigravityKnownGoodVersions = 'Every version must be numeric, such as 1.5.18.';
  else if (draft.antigravityKnownGoodVersions.length > MAX_KNOWN_GOOD_VERSIONS) errors.antigravityKnownGoodVersions = 'List at most 64 versions.';
  const fileName = draft.apiKeyFileName.trim();
  if (!fileName || /[\\/]/.test(fileName) || fileName === '.' || fileName === '..') errors.apiKeyFileName = 'Enter a plain file name with no folder separators.';
  for (const [runtime, variable] of Object.entries(draft.apiKeyVariables)) {
    if (!/^[A-Za-z_][A-Za-z0-9_]*$/.test(variable.trim())) errors[`apiKeyVariables.${runtime}`] = 'Enter an environment variable name such as ANTHROPIC_API_KEY.';
  }
  return errors;
}

/** The whole RuntimeLogins group, every field set. */
export function buildRuntimeLoginSettings(draft: RuntimeLoginSettingsDraft): RuntimeLoginSettings {
  const n = (field: RuntimeLoginNumberField) => Number(draft.numbers[field]);
  const variables: Record<string, string> = {};
  for (const [runtime, variable] of Object.entries(draft.apiKeyVariables)) variables[runtimeKey(runtime)] = variable.trim();
  return {
    managedRoot: draft.managedRoot.trim(),
    verifyIntervalMinutes: n('verifyIntervalMinutes'),
    probeTimeoutSeconds: n('probeTimeoutSeconds'),
    expiryWarningDays: n('expiryWarningDays'),
    identityDisplay: draft.identityDisplay,
    renewalLeadMinutes: n('renewalLeadMinutes'),
    usageRefreshMinutes: n('usageRefreshMinutes'),
    antigravityMinimumVersion: draft.antigravityMinimumVersion.trim(),
    antigravityKnownGoodVersions: draft.antigravityKnownGoodVersions.map((v) => v.trim()),
    antigravityProbeTimeoutSeconds: n('antigravityProbeTimeoutSeconds'),
    verificationEnabled: draft.verificationEnabled,
    renewalEnabled: draft.renewalEnabled,
    admiralOpensSignInTerminal: draft.admiralOpensSignInTerminal,
    launch: {
      inheritedCredentialVariables: draft.inheritedCredentialVariables.map((v) => v.trim()).filter(Boolean),
      apiKeyFileName: draft.apiKeyFileName.trim(),
      maxApiKeyFileBytes: n('maxApiKeyFileBytes'),
      apiKeyVariables: variables,
      geminiForceFileStorage: draft.geminiForceFileStorage,
    },
  };
}

/**
 * Only the RuntimeLogins members that differ from `saved` (the settings route changes only the members sent, so a
 * save never overwrites a member someone else changed meanwhile). Launch is sent with only its changed members.
 */
export function buildRuntimeLoginSettingsPatch(draft: RuntimeLoginSettingsDraft, saved: RuntimeLoginSettingsDraft): Partial<RuntimeLoginSettings> {
  const next = buildRuntimeLoginSettings(draft);
  const before = buildRuntimeLoginSettings(saved);
  const same = (a: unknown, b: unknown) => JSON.stringify(a) === JSON.stringify(b);
  const patch: Record<string, unknown> = {};
  for (const key of Object.keys(next) as (keyof RuntimeLoginSettings)[]) {
    if (key === 'launch') continue;
    if (!same(next[key], before[key])) patch[key] = next[key];
  }
  const launch: Record<string, unknown> = {};
  const nextLaunch = (next.launch ?? {}) as Record<string, unknown>;
  const beforeLaunch = (before.launch ?? {}) as Record<string, unknown>;
  for (const key of Object.keys(nextLaunch)) if (!same(nextLaunch[key], beforeLaunch[key])) launch[key] = nextLaunch[key];
  if (Object.keys(launch).length > 0) patch.launch = launch;
  return patch as Partial<RuntimeLoginSettings>;
}
