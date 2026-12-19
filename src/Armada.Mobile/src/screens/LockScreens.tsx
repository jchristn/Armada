import { getHealth } from 'armada-ai-client';
import { useEffect, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { useAuth } from '../auth/AuthContext';
import { useSignOut } from '../components/app/useSignOut';
import { AppText, Button, Icon, Screen } from '../components/ui';
import { useLocale } from '../i18n/LocaleContext';
import { spacing } from '../theme/typography';

/** Biometric unlock of the stored session (profiles with "Unlock with Face ID", the app lock). */
export function UnlockScreen() {
  const { unlock, activeProfile } = useAuth();
  const { signOut, signOutSheet } = useSignOut();
  const { t } = useLocale();
  const [failed, setFailed] = useState(false);
  const [busy, setBusy] = useState(false);

  async function attempt() {
    setBusy(true);
    const ok = await unlock(t('Unlock Armada'), t('Cancel'));
    setBusy(false);
    setFailed(!ok);
  }

  // Prompt once on arrival; the button retries.
  useEffect(() => {
    let cancelled = false;
    void unlock(t('Unlock Armada'), t('Cancel')).then((ok) => { if (!cancelled) setFailed(!ok); });
    return () => { cancelled = true; };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  return (
    <Screen edges={['top', 'bottom', 'left', 'right']} testID="unlock">
      <View style={styles.center}>
        <Icon name="lock-closed-outline" size={48} color="primary" />
        <AppText variant="heading" accessibilityRole="header">{t('Armada is locked')}</AppText>
        <AppText muted style={styles.text}>{activeProfile?.name ?? ''}</AppText>
        {failed ? <AppText color="danger" accessibilityRole="alert">{t('Unlock failed or was cancelled.')}</AppText> : null}
        <Button testID="unlock-button" label={t('Unlock')} icon="finger-print-outline" onPress={() => void attempt()} busy={busy} />
        <Button label={t('Sign out')} variant="ghost" onPress={signOut} />
      </View>
      {signOutSheet}
    </Screen>
  );
}

const RETRY_MS = 5_000;

/** The stored session could not be checked because the server did not answer. */
export function UnreachableScreen() {
  const { retry, activeProfile } = useAuth();
  const { signOut, signOutSheet } = useSignOut();
  const { t } = useLocale();
  const [busy, setBusy] = useState(false);

  // Asked quietly, so the screen does not flicker while the server stays away; once it answers the session goes on.
  useEffect(() => {
    let cancelled = false;
    const timer = setInterval(() => {
      Promise.resolve().then(getHealth).then(() => {
        if (cancelled) return;
        cancelled = true;
        void retry();
      }).catch(() => undefined);
    }, RETRY_MS);
    return () => { cancelled = true; clearInterval(timer); };
  }, [retry]);

  return (
    <Screen edges={['top', 'bottom', 'left', 'right']} testID="unreachable">
      <View style={styles.center}>
        <Icon name="cloud-offline-outline" size={48} color="warning" />
        <AppText variant="heading" accessibilityRole="header">{t('Cannot reach the server')}</AppText>
        <AppText muted style={styles.text}>{activeProfile?.url ?? ''}</AppText>
        <Button testID="unreachable-retry" label={t('Retry')} onPress={async () => { setBusy(true); await retry(); setBusy(false); }} busy={busy} />
        <Button label={t('Sign out')} variant="ghost" onPress={signOut} />
      </View>
      {signOutSheet}
    </Screen>
  );
}

const styles = StyleSheet.create({
  center: { flex: 1, alignItems: 'center', justifyContent: 'center', gap: spacing.md, padding: spacing.xl },
  text: { textAlign: 'center' },
});
