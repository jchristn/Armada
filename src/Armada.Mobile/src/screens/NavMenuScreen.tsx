import { useRouter, type Href } from 'expo-router';
import { Fragment } from 'react';
import { useAuth } from '../auth/AuthContext';
import { AccountPortalSection } from '../components/app/AccountPortalSection';
import { DefaultCredentialsBanner } from '../components/app/DefaultCredentialsBanner';
import { useSignOut } from '../components/app/useSignOut';
import { ListRow, Screen, Section } from '../components/ui';
import { useLocale } from '../i18n/LocaleContext';
import { PROFILES_ITEM, navGroups, type MobileNavItem } from '../navigation/navItems';

function NavRow({ item }: { item: MobileNavItem }) {
  const router = useRouter();
  const { t } = useLocale();
  return (
    <ListRow
      testID={`menu-${item.to}`}
      icon={item.icon}
      title={t(item.label)}
      subtitle={item.tooltip ? t(item.tooltip) : null}
      onPress={() => router.navigate(item.to as Href)}
    />
  );
}

/**
 * The first screen of the Menu tab's stack (/more): the drawer's list as a page, with each place's description,
 * the account portal links (hosted Admirals only), then the app's own settings and sign-out. The Menu tab itself
 * opens the drawer; this page is what Back returns to from a screen of that stack (Settings, Configuration, ...).
 */
export function NavMenuScreen() {
  const router = useRouter();
  const { t } = useLocale();
  const { activeProfile, user } = useAuth();
  const { signOut, signOutSheet } = useSignOut();

  return (
    <Screen testID="more-menu">
      <DefaultCredentialsBanner />
      {navGroups().map((group) => (group.key === 'app' ? (
        <Fragment key={group.key}>
          <AccountPortalSection />
          <Section title={t('App')}>
            {group.items.filter((item) => item.key !== PROFILES_ITEM.key).map((item) => <NavRow key={item.key} item={item} />)}
            <ListRow
              testID="menu-/profiles"
              icon={PROFILES_ITEM.icon}
              title={t(PROFILES_ITEM.label)}
              subtitle={activeProfile ? `${activeProfile.name} - ${user?.user?.email ?? ''}` : null}
              onPress={() => router.navigate('/profiles')}
            />
            <ListRow testID="menu-sign-out" icon="log-out-outline" title={t('Sign out')} destructive onPress={signOut} />
          </Section>
        </Fragment>
      ) : (
        <Section key={group.key} title={group.label ? t(group.label) : undefined}>
          {group.items.map((item) => <NavRow key={item.key} item={item} />)}
        </Section>
      )))}
      {signOutSheet}
    </Screen>
  );
}
