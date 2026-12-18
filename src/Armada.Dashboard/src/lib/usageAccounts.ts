/**
 * Names for usage accounts (1.6.0). An account is a pseudonymous key per provider, host and runtime; people know it by
 * the runtime login it was captured under ("work@example.net") or, without one, as the host's default login.
 */
import type { Harbor, RuntimeLogin } from 'armada-ai-client/types/models';
import { loginHostLabel, loginIdentity, runtimeLabel } from './runtimeLogins';
import { accountAlias } from './usage';

type Translate = (message: string, params?: Record<string, string | number | null | undefined>) => string;

/** The fields of a usage row or series that identify its account. */
export interface UsageAccountIdentity {
  accountKey: string | null;
  loginId?: string | null;
  loginName?: string | null;
  accountEmail?: string | null;
  runtime?: string | null;
  hostId?: string | null;
  harborId?: string | null;
  provider?: string | null;
}

/**
 * A readable name for an account: its login's email or name, else "Host default login (Claude Code) on <host>", else a
 * shortened key. `logins` and `harbors` fill in names the row itself does not carry.
 */
export function usageAccountLabel(account: UsageAccountIdentity, logins: Pick<RuntimeLogin, 'id' | 'name' | 'accountEmail'>[], harbors: Pick<Harbor, 'id' | 'name'>[], t: Translate): string {
  if (account.accountEmail || account.loginName) return account.accountEmail || account.loginName || '';
  if (account.loginId) {
    const login = logins.find((l) => l.id === account.loginId);
    if (login) return loginIdentity(login);
  }
  if (account.runtime) {
    const host = loginHostLabel(account.harborId ?? (account.hostId && account.hostId.startsWith('hbr_') ? account.hostId : null), harbors, t);
    return t('Host default login ({{runtime}}) on {{host}}', { runtime: runtimeLabel(account.runtime), host });
  }
  return account.provider ? `${account.provider} ${accountAlias(account.accountKey)}` : accountAlias(account.accountKey);
}
