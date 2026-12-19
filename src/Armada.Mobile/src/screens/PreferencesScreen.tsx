import { StyleSheet, View } from 'react-native';
import Constants from 'expo-constants';
import { AccountLanguagePicker } from '../components/app/AccountLanguagePicker';
import { LocalePicker } from '../components/app/LocalePicker';
import { SignInSecuritySection } from '../components/app/SignInSecurity';
import { ThemePicker } from '../components/app/ThemePicker';
import { ListRow, Screen, Section } from '../components/ui';
import { contractMode } from '../contract/serverContract';
import { useAuth } from '../auth/AuthContext';
import { DeliveryPreferencesSection } from '../push/DeliveryPreferencesSection';
import { NotificationSettingsSection } from '../push/NotificationSettingsSection';
import { useLocale } from '../i18n/LocaleContext';
import { spacing } from '../theme/typography';

/**
 * Device preferences: theme, language, sign-in and security (Face ID app lock and saved password for the connected
 * server), what the connected server sends to the person and what this phone shows of it, and app information. Server settings live under Settings (W4.4).
 */
export function PreferencesScreen() {
  const { t, catalogSource } = useLocale();
  const { status, contract } = useAuth();
  // extra.releaseVersion carries any pre-release label; version is the numeric store version.
  const releaseVersion = Constants.expoConfig?.extra?.releaseVersion;
  const version = typeof releaseVersion === 'string' && releaseVersion ? releaseVersion : Constants.expoConfig?.version ?? '';
  return (
    <Screen testID="preferences">
      <Section title={t('Theme')}>
        <View style={styles.pad}>
          <ThemePicker />
        </View>
      </Section>
      <Section title={t('Language')} footer={catalogSource === 'server' ? t('Translations come from the connected server.') : undefined}>
        <LocalePicker />
      </Section>
      <AccountLanguagePicker />
      <SignInSecuritySection />
      {status === 'signedIn' && contractMode(contract) !== 'legacy' ? <DeliveryPreferencesSection /> : null}
      <NotificationSettingsSection />
      <Section title={t('About')}>
        <ListRow title={t('Version')} accessory={null} subtitle={version} />
      </Section>
    </Screen>
  );
}

const styles = StyleSheet.create({
  pad: { padding: spacing.md, paddingBottom: 0 },
});
