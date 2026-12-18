import type { RuntimeLogin, RuntimeLoginStatus } from 'armada-ai-client/types/models';
import { LOGIN_STATUS_TEXT, loginStatusTone, runtimeLoginErrorDetail, runtimeLoginErrorText } from '@dashboard/lib/runtimeLogins';
import { errorMessage } from '../../../data/errors';
import type { StatusTone } from '../../../components/ui/StatusBadge';
import type { Translate } from '../../../i18n/LocaleContext';

/**
 * Mobile-only logic of the Logins tab and the login detail (1.6.0). Everything a dashboard page also needs lives in
 * the shared @dashboard/lib/runtimeLogins and @dashboard/lib/loginsTab; this file only maps it onto the app's badges,
 * routes, and spoken text.
 */

/** The app route of one login (the same path as the dashboard). */
export function loginRoute(id: string): string {
  return `/captains/logins/${encodeURIComponent(id)}`;
}

/** The Logins tab of the Captains hub. */
export const LOGINS_TAB_ROUTE = '/captains?tab=logins';

/** The app's badge tone for a login status (the badge always carries the status text too). */
export function loginBadgeTone(status: RuntimeLoginStatus | null | undefined): StatusTone {
  switch (loginStatusTone(status)) {
    case 'ok': return 'success';
    case 'danger': return 'error';
    case 'warning': return 'warning';
    default: return 'skipped';
  }
}

/** The status text of a login, translated. */
export function loginStatusText(status: RuntimeLoginStatus, t: Translate): string {
  return t(LOGIN_STATUS_TEXT[status] ?? status);
}

/** "62%" with no decimals (the dashboard's bar text). */
export function percentText(value: number): string {
  return `${Math.round(Math.max(0, Math.min(100, value)))}%`;
}

/** "1 captain" or "N captains" for the row, "No captains" for none, null while unknown. */
export function captainCountText(count: number | null | undefined, t: Translate): string | null {
  if (count === null || count === undefined) return null;
  if (count === 0) return t('No captains');
  return t('{count, plural, one {# captain} other {# captains}}', { count });
}

/** The operator text of a login API error: the known login error sentence, else the server's message. */
export function loginErrorText(err: unknown, fallback: string, t: (k: string) => string): string {
  const detail = runtimeLoginErrorDetail(err);
  const known = detail ? runtimeLoginErrorText(detail.code) : null;
  return known ? t(known) : errorMessage(err, fallback);
}

/** True when the login needs its sign-in command on screen (a directory login that is not signed in). */
export function loginNeedsSignIn(login: Pick<RuntimeLogin, 'mode' | 'status'>): boolean {
  return login.mode === 'ConfigDirectory' && (login.status === 'SignedOut' || login.status === 'Expired' || login.status === 'Unverified');
}
