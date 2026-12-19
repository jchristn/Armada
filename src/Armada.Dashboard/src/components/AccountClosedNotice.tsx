import type { AuthenticateResult } from 'armada-ai-client/types/models';
import { useLocale } from '../context/LocaleContext';

export interface ClosedAccount {
  deleting: boolean;
  reason: string | null;
  portalUrl: string | null;
}

/** Why a right password does not sign in: the account is suspended or waits to be deleted. Null for every other result. */
export function closedAccount(result: AuthenticateResult): ClosedAccount | null {
  if (result.accountState !== 'Suspended' && result.accountState !== 'PendingDeletion') return null;
  const portalUrl = result.portalUrl && /^https?:\/\//i.test(result.portalUrl) ? result.portalUrl.replace(/\/+$/, '') : null;
  return { deleting: result.accountState === 'PendingDeletion', reason: result.stateReason?.trim() || null, portalUrl };
}

/** Says in the sign-in form what is wrong with the account, and where its owner can put it right. */
export default function AccountClosedNotice({ account }: { account: ClosedAccount }) {
  const { t } = useLocale();
  const { deleting, reason, portalUrl } = account;
  return (
    <div className="login-error" role="alert">
      <strong>{deleting ? t('This account is scheduled for deletion') : t('This account is suspended')}</strong>
      <p>{deleting ? t('Signing in is turned off while the account waits to be deleted.') : t('Signing in is turned off for this account.')}</p>
      {reason && <p>{t('Reason: {{reason}}', { reason })}</p>}
      <p>
        {!portalUrl ? t('Contact the administrator of this server.')
          : deleting ? t('The account owner can cancel the deletion on the account portal.')
            : t('The account owner can resolve this on the account portal.')}
      </p>
      {portalUrl && <a href={`${portalUrl}/${deleting ? 'data' : 'subscription'}`}>{deleting ? t('Manage account data') : t('Review subscription')}</a>}
    </div>
  );
}
