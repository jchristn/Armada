import type { WhoAmIResult } from 'armada-ai-client/types/models';
import { useAuth } from '../../auth/AuthContext';
import { useLegacyServer } from '../../contract/legacy/server';
import { useLocale } from '../../i18n/LocaleContext';
import { Banner } from '../ui';

/**
 * A 1.x Admiral only: while it reports the well-known default credentials (shown to admins), or the user skipped
 * changing the default password, keep the risk visible. 2.0 has no default password.
 */
export function DefaultCredentialsBanner() {
  const { user: me, passwordChangeSkipped } = useAuth();
  const legacy = useLegacyServer();
  const user = me as (WhoAmIResult & { defaultCredentialsInUse?: boolean }) | null;
  const { t } = useLocale();
  if (!legacy) return null;
  if (!user?.defaultCredentialsInUse && !(passwordChangeSkipped && user?.passwordChangeRequired)) return null;
  return (
    <Banner
      testID="default-credentials-banner"
      tone="warning"
      title={t('Default credentials are in use')}
      message={t('Change the admin@armada password in Settings > Access > Users. Anyone who can reach this server can sign in with the default password.')}
    />
  );
}
