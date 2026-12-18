import Constants from 'expo-constants';
import { getHealth } from 'armada-ai-client';
import type { AccountState } from 'armada-ai-client/types/models';
import { useQuery } from '../data/useQuery';
import { externalUrl, openExternalUrl } from '../lib/externalLinks';
import { normalizeServerUrl } from '../profiles/serverUrl';

/**
 * The hosted Armada platform (2.0.0): an Admiral whose health reports a PortalUrl has a web account portal for
 * sign-up, account management, subscription, data export and account deletion. The app never sells anything; it
 * only opens those portal pages in the system browser.
 */

/** Portal pages the app links to. */
export type PortalPage = 'signup' | 'account' | 'subscription' | 'data';

/** What GET /api/v1/status/health says about the hosted platform. */
export interface PortalInfo {
  hostedMode: boolean;
  /** The portal's absolute http(s) URL without a trailing slash, or null when the Admiral has none. */
  portalUrl: string | null;
}

/** Sign-in refused because the account's tenant is suspended or pending deletion (a 403 from authenticate). */
export interface AccountBlock {
  state: AccountState;
  reason: string | null;
  portalUrl: string | null;
}

const NO_PORTAL: PortalInfo = { hostedMode: false, portalUrl: null };

/** A portal URL that is safe to open: http(s), no credentials, without trailing slashes. Null otherwise. */
export function portalBase(value: unknown): string | null {
  const url = externalUrl(value);
  if (!url || /[?#]/.test(url)) return null;
  return url.replace(/\/+$/, '');
}

/** The hosted-platform fields of a health response (either property casing); missing or invalid fields are off. */
export function portalInfoFromHealth(health: unknown): PortalInfo {
  if (!health || typeof health !== 'object') return NO_PORTAL;
  const data = health as Record<string, unknown>;
  const hosted = data.hostedMode ?? data.HostedMode;
  return { hostedMode: hosted === true, portalUrl: portalBase(data.portalUrl ?? data.PortalUrl) };
}

/** The URL of one portal page, or null when there is no usable portal. */
export function portalPageUrl(portalUrl: string | null | undefined, page: PortalPage): string | null {
  const base = portalBase(portalUrl);
  return base ? `${base}/${page}` : null;
}

/** Open a portal page in the system browser. Resolves false (and opens nothing) without a usable portal. */
export function openPortalPage(portalUrl: string | null | undefined, page: PortalPage): Promise<boolean> {
  const url = portalPageUrl(portalUrl, page);
  return url ? openExternalUrl(url) : Promise.resolve(false);
}

/** The account state a sign-in result reports, or null when sign-in was not refused for the account's state. */
export function accountBlockFrom(result: { accountState?: string | null; stateReason?: string | null; portalUrl?: string | null } | null | undefined): AccountBlock | null {
  const state = result?.accountState;
  if (state !== 'Suspended' && state !== 'PendingDeletion') return null;
  const reason = typeof result?.stateReason === 'string' && result.stateReason.trim() ? result.stateReason.trim() : null;
  return { state, reason, portalUrl: portalBase(result?.portalUrl) };
}

/**
 * The hosted Admiral this build offers as a one-tap server (app.config.ts extra.hostedAdmiralUrl, set at build time
 * with ARMADA_MOBILE_HOSTED_ADMIRAL_URL), or null when the build has none.
 */
export function hostedAdmiralUrl(extra: unknown = Constants.expoConfig?.extra): string | null {
  const value = (extra as { hostedAdmiralUrl?: unknown } | null | undefined)?.hostedAdmiralUrl;
  if (typeof value !== 'string' || !value.trim()) return null;
  return normalizeServerUrl(value).url;
}

/**
 * The portal info of the Admiral the shared client is configured for, loaded once per `key` (pass the profile and
 * session state that should trigger a reload, or null to load nothing). Failures read as no portal.
 */
export function usePortalInfo(key: string | null): PortalInfo {
  const query = useQuery<PortalInfo>(async () => {
    if (!key) return NO_PORTAL;
    try {
      return portalInfoFromHealth(await getHealth());
    } catch {
      return NO_PORTAL;
    }
  }, [key]);
  return query.data ?? NO_PORTAL;
}
