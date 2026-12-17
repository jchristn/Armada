import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { useAuth } from '../auth/AuthContext';
import { Button } from '../components/ui/Button';
import { EmptyState } from '../components/ui/States';
import { Screen } from '../components/ui';
import { useLocale } from '../i18n/LocaleContext';
import { ProfilesScreen } from '../screens/ProfilesScreen';
import { spacing } from '../theme/typography';

/** Shown in place of the app when the active server is newer than this app can talk to. Other servers stay in reach. */
export function UpdateAppScreen() {
  const { contract, retry } = useAuth();
  const { t } = useLocale();
  const [servers, setServers] = useState(false);
  if (servers) {
    return (
      <Screen scroll={false} testID="update-app-servers">
        <ProfilesScreen />
        <View style={styles.actions}><Button label={t('Back')} variant="secondary" onPress={() => setServers(false)} testID="update-app-back" /></View>
      </Screen>
    );
  }
  return (
    <Screen testID="update-app">
      <EmptyState
        icon="cloud-download-outline"
        title={t('Update this app')}
        message={t('This server runs Armada {{version}}, which needs a newer version of this app. Install the update from the app store.', { version: contract?.serverVersion ?? contract?.serverContract ?? '' })}
      />
      <View style={styles.actions}>
        <Button label={t('Try again')} onPress={() => void retry()} testID="update-app-retry" />
        <Button label={t('Other servers')} variant="secondary" onPress={() => setServers(true)} testID="update-app-other" />
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({ actions: { gap: spacing.md, padding: spacing.lg } });
