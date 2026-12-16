import { useAuth } from '../../auth/AuthContext';
import { openPortalPage, usePortalInfo, type PortalInfo, type PortalPage } from '../../auth/portal';
import { useLocale } from '../../i18n/LocaleContext';
import { ListRow, Section, type IconName } from '../ui';

/** One account portal page the app links to from More (phones) and the sidebar (tablets). */
export interface PortalAccountLink {
  page: PortalPage;
  label: string;
  subtitle: string;
  icon: IconName;
  destructive?: boolean;
  testID: string;
}

/**
 * Account management lives on the hosted account portal: the app only opens it in the browser and never shows
 * plans, prices or purchases. Delete account is required in-app for an app that supports account creation (Apple
 * 5.1.1(v)); it opens the portal's Data page, where deletion and data export happen.
 */
export const PORTAL_ACCOUNT_LINKS: readonly PortalAccountLink[] = [
  { page: 'account', label: 'Manage account', subtitle: 'Your account details, on the account portal.', icon: 'person-circle-outline', testID: 'account-manage' },
  { page: 'subscription', label: 'Subscription', subtitle: 'Your plan, on the account portal.', icon: 'ribbon-outline', testID: 'account-subscription' },
  {
    page: 'data',
    label: 'Delete account',
    subtitle: 'Account deletion happens on the account portal, which opens in your browser. You can export your data there first.',
    icon: 'trash-outline',
    destructive: true,
    testID: 'account-delete',
  },
];

/** The portal info of the signed-in Admiral (no portal while signed out). */
export function useSessionPortal(): PortalInfo {
  const { status, activeProfile } = useAuth();
  return usePortalInfo(status === 'signedIn' && activeProfile ? `${activeProfile.id}|${activeProfile.url}` : null);
}

/** The Account section of More: shown only when the signed-in Admiral reports an account portal. */
export function AccountPortalSection() {
  const { t } = useLocale();
  const { portalUrl } = useSessionPortal();
  if (!portalUrl) return null;
  return (
    <Section title={t('Account')}>
      {PORTAL_ACCOUNT_LINKS.map((link) => (
        <ListRow
          key={link.page}
          testID={link.testID}
          icon={link.icon}
          title={t(link.label)}
          subtitle={t(link.subtitle)}
          destructive={link.destructive}
          accessibilityHint={t('Opens the account portal in your browser')}
          onPress={() => { void openPortalPage(portalUrl, link.page); }}
        />
      ))}
    </Section>
  );
}
